// Run in a clean Heart scene with unity command script run --file Tools/Colossus/CheckHeart.cs --entry CheckHeart.Verify
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using CyberVeil.Colossus;

public static class CheckHeart
{
    public static string Verify()
    {
        void Require(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException("Heart preflight failed: " + issue);
        }
        var scene = SceneManager.GetActiveScene();
        Require(!Application.isPlaying && !scene.isDirty && scene.path == "Assets/Scenes/CyberVeil_Heart.unity"
                && SceneManager.sceneCount == 1, "open the single saved Heart scene in Edit Mode");
        var nodes = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                         .Select(t => t.gameObject).ToArray();
        Require(nodes.Count(n => n.GetComponent<Pilgrimage>()) == 1, "campaign controller");
        var layout = nodes.SelectMany(n => n.GetComponents<HeartLayout>()).Single();
        Require(layout.heart && layout.face && layout.sun && layout.sky && layout.paths.Length > 0 &&
                layout.seals.Length == 4 && layout.seals.All(o => o) &&
                layout.shrines.Length == 5 && layout.shrines.All(o => o) &&
                layout.occluders.Length > 0 && layout.occluders.All(o => o) &&
                layout.relief.Length == 513 * 513 * sizeof(short), "layout bindings");
        foreach (var node in nodes)
        {
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node) == 0 &&
                    !PrefabUtility.IsPrefabAssetMissing(node), "script or prefab at " + node.name);
            if (node.TryGetComponent<MeshFilter>(out var filter)) Require(filter.sharedMesh, node.name);
            if (node.TryGetComponent<Renderer>(out var renderer))
                Require(renderer.sharedMaterials.All(m => m && m.shader && !ShaderUtil.ShaderHasError(m.shader)),
                        "material at " + node.name);
        }
        var art = Archive.Load();
        Require(art && typeof(Archive).GetFields().All(field => field.GetValue(art) as UnityEngine.Object),
                "Archive bindings");
        var resources = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/Colossus/Resources/") &&
                        !AssetDatabase.IsValidFolder(p)).ToArray();
        foreach (var path in resources)
        {
            Require(AssetDatabase.GetMainAssetTypeAtPath(path) != null, path);
            if (path.EndsWith(".shader")) Require(!ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(path)), path);
        }
        foreach (var id in new[] { "Golem", "Mushroom" })
        {
            var clips = Resources.Load<RuntimeAnimatorController>("Bestiary/" + id + ".motion").animationClips;
            Require(clips.Length > 0 && clips.All(c => c && c.length > 0), id + " clips");
        }
        foreach (var id in new[] { "Knight/CyberKnight", "Knight/ArcaneAxe", "Bestiary/Brood", "Anatomy" })
            Require(Resources.Load<TextAsset>(id).bytes.Length > 100, id);
        foreach (var id in new[] { "Bat", "Golem", "Mushroom" })
            Require(Resources.Load<GameObject>("Bestiary/" + id).GetComponentInChildren<SkinnedMeshRenderer>(), id);
        Require(Resources.LoadAll<AudioClip>("OriginalAudio").Length == 16, "original audio");
        Require(Resources.Load<GameObject>("Effects/Combat") && Resources.Load<UnityEngine.Rendering.VolumeProfile>("HeartAtmosphere"),
                "combat effects or atmosphere");
        return $"{nodes.Length} objects, {layout.occluders.Length} occluders, {resources.Length} resources. " +
               string.Join(", ", EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
    }
}
