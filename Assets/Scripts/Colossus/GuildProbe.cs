using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace CyberVeil.Colossus
{
    // Opt-in smoke test of the real scene entry points, input handlers and disk handoff.
    // Run once per fresh -cvGuildSlot with -cvGuildTest -cvGuildTravel.
    internal sealed partial class GuildProbe : MonoBehaviour
    {
        Mouse mouse;
        Keyboard keyboard;
        Gamepad pad;
        readonly System.Collections.Generic.Stack<IEnumerator> actions = new();
        string step, error;
        float deadline;
        bool background;

        static string Route()
        {
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetString("CyberVeil.GuildLoop","");
#else
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args,"-cvGuildLoop");
            return i>=0 && i+1<args.Length ? args[i+1] : "";
#endif
        }

        internal static void Attach()
        {
            if (!ExpeditionStore.GuildTesting || FindAnyObjectByType<GuildProbe>()) return;
#if UNITY_EDITOR
            if (Route()=="" && !UnityEditor.SessionState.GetBool("CyberVeil.GuildTravel", false)) return;
#else
            if (Route()=="" && Array.IndexOf(Environment.GetCommandLineArgs(), "-cvGuildTravel") < 0) return;
#endif
            var owner = new GameObject("Guild travel QA");
            DontDestroyOnLoad(owner);
            owner.AddComponent<GuildProbe>();
        }

        void Awake()
        {
            background = Application.runInBackground;
            Application.runInBackground = true;
            Application.logMessageReceived += Observe;
            string route=Route();
            actions.Push(route=="Kits" ? ExerciseKits() :
                route.StartsWith("Field") ? CampaignField(route) : route=="" ? Travel() : RunLoop(route));
#if UNITY_EDITOR
            UnityEditor.SessionState.EraseString("CyberVeil.GuildLoop");
            UnityEditor.SessionState.EraseBool("CyberVeil.GuildTravel");
#endif
            Step("initialize");
        }

        void OnDestroy()
        {
            Driving = Idle = false;
            FallAt = 0;
            Application.logMessageReceived -= Observe;
            if (Application.isEditor) Application.runInBackground = background;
            GuildTravel.FailNext = false;
            if (pad?.added == true) InputSystem.RemoveDevice(pad);
            if (keyboard?.added == true) InputSystem.RemoveDevice(keyboard);
            if (mouse?.added == true) InputSystem.RemoveDevice(mouse);
        }

        void Observe(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert ||
                (type == LogType.Warning && message.IndexOf("audio listeners", StringComparison.OrdinalIgnoreCase) >= 0))
                error ??= message;
        }

        void Step(string label)
        {
            step = label;
            deadline = Time.realtimeSinceStartup + (Driving ? 185 : 65);
            Debug.Log("CV TRAVEL " + label);
        }

        static void Check(bool valid, string reason)
        {
            if (!valid) throw new InvalidOperationException(reason);
        }

        // Advance after scene input and movement, queuing edges for the next input update.
        void LateUpdate()
        {
            try
            {
                Check(error == null, error);
                Check(Time.realtimeSinceStartup < deadline, "timeout");
                while (actions.Count>0)
                {
                    var current=actions.Peek();
                    if (!current.MoveNext()) { actions.Pop(); continue; }
                    if (current.Current is IEnumerator nested) actions.Push(nested);
                    else return;
                }
                Debug.Log("CV TRAVEL PASS");
            }
            catch (Exception ex)
            {
                var home = FindAnyObjectByType<HollowNave>();
                var heart = FindAnyObjectByType<Pilgrimage>();
                Debug.LogError($"CV TRAVEL FAIL at {step} in {SceneManager.GetActiveScene().name}, " +
                    $"panel={home?.Panel}, loading={home?.Loading}, page={heart?.GuildPage}, " +
                    $"travel={heart?.Transferring}, focus={Application.isFocused}, cursor={Cursor.lockState}, " +
                    $"devices={Mouse.current}/{Keyboard.current}/{Gamepad.current}: {ex}");
                error = ex.Message;
            }
            enabled = false;
            Destroy(gameObject);
            if (!Application.isEditor) Application.Quit(error == null ? 0 : 7);
        }

        static void Owners(bool combat)
        {
            var camera = Camera.main;
            int listeners = 0;
            foreach (var listener in FindObjectsByType<AudioListener>())
                if (listener.isActiveAndEnabled) listeners++;
            Check(Camera.allCamerasCount == 1 && camera && camera.isActiveAndEnabled && listeners == 1 &&
                camera.TryGetComponent<AudioListener>(out var owner) && owner.enabled &&
                camera.gameObject.scene == SceneManager.GetActiveScene(), $"cameras={Camera.allCamerasCount}, listeners={listeners}");
            Check(Time.timeScale == 1, "time scale " + Time.timeScale);
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            Debug.Log($"CV TRAVEL owners {camera.name}, cursor={Cursor.lockState}, visible={Cursor.visible}, focus={Application.isFocused}");
            // Unity batch players have no OS cursor to lock. Require the real lock
            // in the focused Editor and require correct visibility in both runtimes.
            Check(Cursor.visible != combat, "wrong cursor visibility");
            if (!combat || !Application.isBatchMode && Application.isFocused)
                Check(locked == combat, "wrong cursor lock");
        }

        void Button(GamepadButton button) => InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
        void Release() => InputSystem.QueueStateEvent(pad, new GamepadState());

        static void Capture(string label)
        {
            var path = System.IO.Path.Combine(Application.temporaryCachePath, "GuildQA");
            System.IO.Directory.CreateDirectory(path);
            string target = System.IO.Path.Combine(path, label + "-" + Screen.width + "x" + Screen.height + ".png");
            Debug.Log("CV TRAVEL capture " + target);
            if (Application.isEditor) { ScreenCapture.CaptureScreenshot(target); return; }
            // Hidden players have no desktop buffer. Render the live game camera instead.
            var eye = Camera.main;
            var before = RenderTexture.active;
            var prior = eye.targetTexture;
            var rt = RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            var image = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                eye.targetTexture = rt;
                eye.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(target,image.EncodeToPNG());
            }
            finally
            {
                eye.targetTexture = prior;
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(rt);
                Destroy(image);
            }
        }

        IEnumerator Travel()
        {
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            pad = InputSystem.AddDevice<Gamepad>();
            var hq = FindAnyObjectByType<HollowNave>();
            Check(hq && CampaignRead().run == null, "a fresh guild QA slot is required");
            float ready = Time.realtimeSinceStartup + .7f;
            while (hq.Loading || Time.realtimeSinceStartup < ready) yield return null;
            Owners(false);
            Capture("Court");
            Check(hq.Panel == "None", "unexpected starting panel");
            Vector3 point = Camera.main.WorldToScreenPoint(hq.Anchor(0)-Vector3.up*1.6f);
            Check(point.z > 0 && Camera.main.pixelRect.Contains(point), "portal out of frame");
            Step("portal click " + point);
            var pointer = new MouseState { position = point };
            InputSystem.QueueStateEvent(mouse, pointer);
            yield return null;
            InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, pointer.WithButton(MouseButton.Left, false));
            while (hq.Panel != "Portal") yield return null;
            yield return null;

            Capture("Deploy");
            yield return null;
            Step("failed load");
            GuildTravel.FailNext = true;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            while (GuildTravel.FailNext || hq.Loading) yield return null;
            Check(hq.Panel == "Portal" && hq.GetComponent<GuildTravel>().Error.Length > 0, "retry unavailable");
            Owners(false);
            var run = CampaignRead().run;
            Check(run != null && run.knightId == CampaignRead().campaign.knights[0].id && run.depth == 1, "missing deployment");
            yield return null;

            Step("retry with Enter held, id=" + run.id);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            while (hq) yield return null;
            Pilgrimage heart;
            while (!(heart = FindAnyObjectByType<Pilgrimage>())) yield return null;
            yield return null;
            Check(Keyboard.current == keyboard && keyboard.enterKey.isPressed, "lost held confirm");
            Check(heart.GuildPage == "Arrival" && CampaignRead().run?.id == run.id, "wrong arrival");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            Step("skip arrival");
            Button(GamepadButton.South);
            yield return null;
            Release();
            while (heart.GuildPage != "Run" || heart.Transferring) yield return null;
            yield return null;
            Owners(true);
            Check(!heart.FirstStrike, "skip leaked into combat");

            Capture("InHeart");
            yield return null;
            Step("focus loss and resume");
            heart.SendMessage("OnApplicationFocus", false);
            yield return null;
            Check(heart.GuildPage == "Pause", "focus loss did not pause");
            Owners(false);
            heart.SendMessage("OnApplicationFocus", true);
            Button(GamepadButton.South);
            yield return null;
            Release();
            yield return null;
            Check(heart.GuildPage == "Run" && !heart.FirstStrike, "resume leaked into combat");
            Owners(true);

            Step("move with gamepad");
            var knight = FindAnyObjectByType<CyberKnightRig>().transform;
            var start = knight.position;
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.up });
            while (Vector3.Distance(start, knight.position) < .45f) yield return null;
            Release();
            yield return null;
            Check(!heart.FirstStrike && CampaignRead().run?.id == run.id, "unexpected action or replaced run");

            Step("pause and suspend");
            Button(GamepadButton.Start);
            yield return null;
            Release();
            yield return null;
            Check(heart.GuildPage == "Pause", "pause ignored");
            Button(GamepadButton.North);
            yield return null;
            Release();
            while (heart) yield return null;
            Step("return to HQ");
            while (!(hq = FindAnyObjectByType<HollowNave>()) || hq.Loading) yield return null;
            yield return null;
            Owners(false);
            var saved = CampaignRead();
            Check(saved.run?.id == run.id && saved.run.knightId == run.knightId &&
                saved.run.depth == 1 && saved.campaign.cash == 0 && saved.campaign.Living==2, "suspension changed attempt");
            // Suspended opening runs may inspect the unlit forge but cannot buy or reroll.
            home=hq;
            yield return Delay(.7f);
            yield return Facility(3,"Armory");
            yield return Press(Extra);
            yield return Press();
            var stillLocked=CampaignRead();
            Check(hq.Panel=="Armory" && stillLocked.run?.id==run.id && stillLocked.run.support==run.support &&
                stillLocked.campaign.shop.visit==0 && stillLocked.revision==saved.revision,"locked Armory changed the expedition");
            yield return Press(Back);
            Check(hq.Panel=="None","locked Armory did not close");
            Debug.Log("CV M6 PASS Travel");
        }
    }
}
