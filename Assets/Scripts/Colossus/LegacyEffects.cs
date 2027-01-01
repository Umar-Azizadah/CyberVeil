using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif

namespace CyberVeil.Colossus
{
    /// <summary>Replay the authored CyberVeil particle systems without loading the old player or scene.</summary>
    public sealed class LegacyEffects : MonoBehaviour
    {
        private const string BankPath = "Effects/Combat";
        private const int Teleport = 0, First = 1, SurgeSlash = 4, Spark = 5, Impact = 6, Circle = 7, Aura = 8;
        private static readonly string[] Names = {
            "Teleport", "1stSlash", "2ndSlash", "3rdSlash", "surgeSlash",
            "Hit", "Impact", "VeilSurgeActivationParticle", "VeilSurgeActiveParticle"
        };

        // These references live on the generated resource, never on a scene instance.
        [SerializeField, HideInInspector] private ParticleSystem[] templates = null;
        [SerializeField, HideInInspector] private Material dashMaterial = null, surgeMaterial = null;

        private sealed class Instance
        {
            public ParticleSystem particles;
            public int kind;
            public float remaining;
        }

        private sealed class Skin
        {
            public Renderer renderer;
            public Material[] original, blink, surge;
            public bool weapon, hidden;
        }

        private readonly List<Instance> pool = new List<Instance>(24);
        private readonly List<Skin> skins = new List<Skin>();
        private readonly Dictionary<Material, Material> adapted = new Dictionary<Material, Material>();
        private LegacyEffects bank;
        private Shader particleShader;
        private Transform player;
        private Material dissolve;
        private ParticleSystem mantle;
        private bool surge;
        private float blinkTime = -1;
        private Mesh flashShape;
        private Material flashLight;
        private Transform flash, lens;
        private SkinnedMeshRenderer trace;
        private Material traceMaterial;
        private Vector3 takeoff;
        private static readonly int Tint = Shader.PropertyToID("_LightTint");
        private static readonly int DissolveAmount = Shader.PropertyToID("_Dissolve");
        private const float BlinkDuration = .53f, FadeDuration = .19f, AxesReturn = .425f;
        private bool Vanished => blinkTime >= FadeDuration && blinkTime < BlinkDuration - FadeDuration;
        private bool HideAxes => blinkTime >= 0 && blinkTime < AxesReturn;

        public void Init(Shader unlit, Transform player, Camera camera)
        {
            if (bank) return;
            this.player = player;
            var asset = Resources.Load<GameObject>(BankPath);
            bank = asset ? asset.GetComponent<LegacyEffects>() : null;
            if (!bank)
            {
                Debug.LogError("Combat effects missing. Run LegacyEffects.Capture in the Editor.");
                return;
            }
            particleShader = Resources.Load<Shader>("Effects/VeilParticle");
            if (!particleShader || !particleShader.isSupported) particleShader = unlit;
            dissolve = new Material(bank.dashMaterial);
            // Keep the recovered directional dissolve, with a luminous cobalt surface
            // and a narrower, hotter cut through the armour in dark encounters.
            dissolve.SetColor("_BaseColor", new Color(.015f, .78f, 1.95f));
            dissolve.SetFloat("_EdgeWidth", .05f);
            dissolve.SetFloat("_EdgeColorIntensity", 3.5f);
            mantle = Copy(Aura, player);
            lens = camera.transform;
            flashShape = new Mesh {
                name = "Blink corona",
                vertices = new[] { new Vector3(-1,-1), new Vector3(1,-1), new Vector3(1,1), new Vector3(-1,1) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                colors = new[] { Color.white, Color.white, Color.white, Color.white },
                triangles = new[] { 0,1,2,0,2,3 }
            };
            flashLight = new Material(Resources.Load<Shader>("Corona"));
            // Treat just the momentary camera flare as light in the lens.
            // World-space particles still depth-test against the floor.
            flashLight.SetFloat("_DepthTest",(float)UnityEngine.Rendering.CompareFunction.Always);
            flash = new GameObject("Blink radiance").transform;
            flash.SetParent(transform,false);
            flash.gameObject.AddComponent<MeshFilter>().sharedMesh = flashShape;
            var lightRenderer = flash.gameObject.AddComponent<MeshRenderer>();
            lightRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lightRenderer.sharedMaterial = flashLight;
            flash.gameObject.SetActive(false);
            // Share the knight's bone palette. The trace lives outside the player
            // hierarchy so Blink and Surge never swap its depth-only comparison.
            var source=player.GetComponentInChildren<SkinnedMeshRenderer>();
            if(source){
                trace=new GameObject("Veil trace").AddComponent<SkinnedMeshRenderer>();
                trace.transform.SetParent(transform,false);
                trace.enabled=false;
                trace.sharedMesh=source.sharedMesh;
                trace.bones=source.bones;
                trace.rootBone=source.rootBone;
                trace.localBounds=source.localBounds;
                trace.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                trace.sharedMaterial=traceMaterial=new Material(Resources.Load<Shader>("Effects/VeilTrace"));
            }
        }

        public void TrackKnight(bool fighting,Vector3 threat)
        {
            if(!trace)return;
            var towards=lens.position-player.position;
            towards.y=0;
            var delta=threat-player.position;
            delta.y=0;
            float along=Vector3.Dot(delta,towards.normalized);
            trace.enabled=fighting&&blinkTime<0&&along>-.55f&&along<towards.magnitude+1.8f
                &&delta.sqrMagnitude-along*along<8.5f;
        }

        // Keep the exact textures, HDR tints and blend state of the built-in pipeline particles.
        // The original Impact shader graphs are already compatible with URP.
        private ParticleSystem Copy(int index, Transform parent)
        {
            var ps = Instantiate(bank.templates[index], parent, false);
            foreach (var renderer in ps.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                var original = renderer.sharedMaterial;
                if (!original || !original.shader || !original.shader.name.StartsWith("Particles/")) continue;
                if (!adapted.TryGetValue(original, out var replacement))
                {
                    replacement = new Material(particleShader);
                    replacement.mainTexture = original.mainTexture;
                    replacement.mainTextureScale = original.mainTextureScale;
                    replacement.mainTextureOffset = original.mainTextureOffset;
                    replacement.color = original.color;
                    if (original.HasProperty("_SrcBlend")) replacement.SetFloat("_SrcBlend", original.GetFloat("_SrcBlend"));
                    if (original.HasProperty("_DstBlend")) replacement.SetFloat("_DstBlend", original.GetFloat("_DstBlend"));
                    adapted.Add(original, replacement);
                }
                renderer.sharedMaterial = replacement;
            }
            return ps;
        }

        private void Play(int kind, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            if (!bank) return;
            Instance slot = null;
            int count = 0;
            foreach (var item in pool)
            {
                if (item.kind != kind) continue;
                count++;
                if (slot == null || item.remaining < slot.remaining) slot = item;
                if (item.remaining <= 0) break;
            }
            if (slot == null || (slot.remaining > 0 && count < (kind == Spark || kind == Impact ? 8 : 4)))
            {
                slot = new Instance { kind = kind, particles = Copy(kind, transform) };
                pool.Add(slot);
            }
            var ps = slot.particles;
            slot.remaining = kind == Circle ? 1.8f : kind == Teleport ? 1.2f : .8f;
            ps.transform.SetPositionAndRotation(position, rotation);
            ps.transform.localScale = bank.templates[kind].transform.localScale * scale;
            ps.gameObject.SetActive(true);
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }

        private void ApplySkin()
        {
            if (skins.Count == 0 && player)
            {
                foreach (var renderer in player.GetComponentsInChildren<Renderer>(true))
                {
                    if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
                    var original = renderer.sharedMaterials;
                    var skin = new Skin {
                        renderer = renderer, original = original, hidden = renderer.forceRenderingOff,
                        weapon = renderer.name == "Relic" || renderer.name.ToLowerInvariant().Contains("axe"),
                        blink = new Material[original.Length], surge = (Material[])original.Clone()
                    };
                    for (int i = 0; i < original.Length; i++) skin.blink[i] = dissolve;
                    if (!skin.weapon && original.Length > 0) skin.surge[0] = bank.surgeMaterial;
                    skins.Add(skin);
                }
            }
            foreach (var skin in skins)
            {
                if (!skin.renderer) continue;
                skin.renderer.forceRenderingOff = skin.hidden || Vanished || (skin.weapon && HideAxes);
                skin.renderer.sharedMaterials = blinkTime >= 0 && !skin.weapon ? skin.blink : surge ? skin.surge : skin.original;
            }
        }

        public void Blink(Vector3 start)
        {
            if (!bank) return;
            // The original rings stay at takeoff. The dissolving mesh itself follows the
            // moving character through to the landing, including any collision correction.
            Play(Teleport, start, Quaternion.identity);
            takeoff = start;
            blinkTime = 0;
            UpdateBlinkLight();
            ApplySkin();
        }

        // A buffered riposte can land before the normal Blink reappearance.
        // Advance to the landing flare so the blades are visible at contact.
        public void RevealAxes()
        {
            if (!bank || !HideAxes) return;
            blinkTime = AxesReturn;
            UpdateBlinkLight();
            ApplySkin();
        }

        public void Cut(Vector3 p, Vector3 direction, int move, float charge)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < .001f) direction = player ? player.forward : Vector3.forward;
            direction.Normalize();
            var facing = Quaternion.LookRotation(direction);
            int kind = surge ? SurgeSlash : First + Mathf.Clamp(move, 0, 2);
            // Keep the recorded apertures distinct. Reserve the crossed cut
            // for a committed release and let the Surge prefab carry its glow.
            float size = (move==2 ? 1f : .88f) + .22f * Mathf.Clamp01(charge);
            // Legacy SlashAttack offsets, expressed in the attack frame instead of world Z.
            if (move == 0)
                Play(kind, p + direction + Vector3.up * .8f, facing * Quaternion.Euler(0, -60, 0), size);
            else if (move == 1)
                Play(kind, p + direction * 1.2f + Vector3.up, facing * Quaternion.Euler(0, 0, -75), size);
            else
            {
                Play(kind, p + Vector3.up, facing * Quaternion.Euler(20, -60, 0), size);
                if (charge > .5f)
                    Play(kind, p + direction + Vector3.up, facing * Quaternion.Euler(0, 0, 55), size*.81f);
            }
        }

        public void Surge(bool on)
        {
            if (!bank || surge == on || !player) return;
            surge = on;
            if (on)
            {
                Play(Circle, player.position + Vector3.up * .035f, player.rotation);
                mantle.gameObject.SetActive(true);
                mantle.Play(true);
            }
            else
            {
                mantle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                mantle.gameObject.SetActive(false);
            }
            ApplySkin();
        }

        public void Hit(Vector3 p, bool lethal, bool heavy)
        {
            Play(Spark, p, Quaternion.identity, lethal ? 1.09f : heavy ? .89f : .65f);
            Play(Impact, p, Quaternion.identity, lethal ? 1.12f : heavy ? .95f : .73f);
        }

        public void Tick(float dt)
        {
            foreach (var item in pool)
            {
                if (item.remaining <= 0) continue;
                item.remaining -= dt;
                if (item.remaining <= 0) item.particles.gameObject.SetActive(false);
            }
            if (blinkTime < 0) return;
            bool hidden = Vanished, axesHidden = HideAxes;
            blinkTime += dt;
            if (blinkTime >= BlinkDuration)
            {
                flash.gameObject.SetActive(false);
                blinkTime = -1;
                ApplySkin();
                return;
            }
            if (hidden != Vanished || axesHidden != HideAxes) ApplySkin();
            UpdateBlinkLight();
        }

        private void UpdateBlinkLight()
        {
            // Mirror the same sweep on return. On this mesh the helmet cuts at
            // ~.14 and the last fragments disappear at ~.45, well before 1.
            float t = Mathf.Min(blinkTime, BlinkDuration - blinkTime);
            float amount = .45f * t / FadeDuration;
            dissolve.SetFloat(DissolveAmount, amount);
            bool launch = blinkTime < FadeDuration;
            float pink = Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(amount - .155f) / .086f);
            float blue = launch ? Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(t - .115f) / .078f) : 0;
            if (!launch) pink += .13f * Mathf.SmoothStep(0, 1, 1 - Mathf.Abs(amount - .315f) / .12f);
            flash.gameObject.SetActive(blue + pink > 0);
            if (!flash.gameObject.activeSelf) return;

            // The pink flare travels with the helmet. The blue pulse stays with
            // the expanding rings, even when the dash ends against a wall.
            float height = Mathf.Lerp(.94f, .4f, Mathf.InverseLerp(.18f, .335f, amount));
            var center = Vector3.Lerp(player.position + Vector3.up * height, takeoff + Vector3.up * .43f, blue / (blue + pink));
            flash.SetPositionAndRotation(center, lens.rotation);
            flash.localScale = Vector3.one * (1.8f + 1.1f * blue + .55f * pink);
            flashLight.SetColor(Tint, new Color(2.65f, 0, 4.8f) * pink + new Color(.035f, .095f, 9.6f) * blue);
        }

        private void OnDestroy()
        {
            if (!bank) return;
            if (blinkTime >= 0 || surge)
            {
                surge = false;
                blinkTime = -1;
                ApplySkin();
            }
            if (mantle) Destroy(mantle.gameObject);
            foreach (var item in pool)
                if (item.particles) Destroy(item.particles.gameObject);
            foreach (var material in adapted.Values) Destroy(material);
            if (dissolve) Destroy(dissolve);
            if(traceMaterial)Destroy(traceMaterial);
            if(trace)Destroy(trace.gameObject);
            if (flashShape) Destroy(flashShape);
            if (flashLight) Destroy(flashLight);
            if (flash) Destroy(flash.gameObject);
        }

#if UNITY_EDITOR
        private static Material RequireMaterial(string guid)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (!material || !material.shader || ShaderUtil.ShaderHasError(material.shader))
                throw new System.InvalidOperationException("Invalid CyberVeil material " + guid);
            return material;
        }

        [MenuItem("CyberVeil/Heart/Capture original effects")]
        public static void Capture()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Capture effects in Edit Mode.");
            const string target = "Assets/Colossus/Resources/" + BankPath + ".prefab";
            const string source = "Assets/Scenes/CyberVeil_Level2.unity";
            var scene = EditorSceneManager.OpenPreviewScene(source);
            GameObject root = null;
            try
            {
                var originals = new ParticleSystem[Names.Length];
                foreach (var obj in scene.GetRootGameObjects())
                foreach (var ps in obj.GetComponentsInChildren<ParticleSystem>(true))
                {
                    int index = System.Array.IndexOf(Names, ps.name);
                    if (index >= 0) originals[index] = ps;
                }
                root = EditorUtility.CreateGameObjectWithHideFlags("Combat", HideFlags.HideAndDontSave);
                SceneManager.MoveGameObjectToScene(root, scene);
                root.hideFlags = HideFlags.None;
                var data = root.AddComponent<LegacyEffects>();
                data.dashMaterial = RequireMaterial("1c704441cd8c746448c34a220fc69f0d");
                data.surgeMaterial = RequireMaterial("27b22f54700e61c4dac8043f72c9fb01");
                data.templates = new ParticleSystem[Names.Length];
                for (int i = 0; i < originals.Length; i++)
                {
                    if (!originals[i]) throw new System.InvalidOperationException("Effect missing from scene: " + Names[i]);
                    var ps = data.templates[i] = Instantiate(originals[i], root.transform, false);
                    ps.name = Names[i];
                    ps.gameObject.SetActive(false);
                    // Particle playback is owned here. Discard gameplay and light scripts.
                    foreach (var script in ps.GetComponentsInChildren<MonoBehaviour>(true))
                        if (script) DestroyImmediate(script);
                    foreach (var part in ps.GetComponentsInChildren<ParticleSystem>(true))
                    {
                        var main = part.main;
                        main.playOnAwake = false;
                        main.stopAction = ParticleSystemStopAction.None;
                        if (i != Aura) main.loop = false;
                        var renderer = part.GetComponent<ParticleSystemRenderer>();
                        if (!renderer || !renderer.enabled) continue;
                        if (!renderer.sharedMaterial)
                            throw new System.InvalidOperationException("Missing material on " + part.name);
                        if (renderer.renderMode != ParticleSystemRenderMode.Mesh || renderer.mesh) continue;
                        // The recovered FBXs retain their original GUIDs. A Unity importer
                        // may remap the local mesh ID when crossing major editor versions.
                        var mesh = i == Teleport ? "Torus1" : "Cylinder";
                        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath("Assets/Colossus/Resources/Effects/" + mesh + ".fbx"))
                            if (asset is Mesh m) { renderer.mesh = m; break; }
                        if (!renderer.mesh) throw new System.InvalidOperationException("Missing effect mesh " + mesh);
                    }
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, target, out bool saved);
                if (!saved || !prefab) throw new System.InvalidOperationException("Cannot write " + target);
                Debug.Log("Captured " + Names.Length + " original effects at " + target);
            }
            finally
            {
                if (root) DestroyImmediate(root);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
#endif
    }
}
