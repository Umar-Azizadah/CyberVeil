using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CyberVeil.Colossus
{
    // Owned by the outgoing scene. The saved expedition is the only handoff payload.
    internal sealed class GuildTravel : MonoBehaviour
    {
        internal const string Home = "CyberVeil_HollowNave", Heart = "CyberVeil_Heart";
        internal static bool FailNext;
        internal static bool InGuild => SceneUtility.GetScenePathByBuildIndex(0).EndsWith("/"+Home+".unity");
        internal bool Busy { get; private set; }
        internal string Error { get; private set; } = "";
        float fade;
        internal static bool Held => Mouse.current?.leftButton.isPressed == true ||
            Keyboard.current?.enterKey.isPressed == true || Gamepad.current?.buttonSouth.isPressed == true ||
            Gamepad.current?.buttonWest.isPressed == true || Gamepad.current?.buttonNorth.isPressed == true ||
            Input.GetMouseButton(0) || Input.GetMouseButton(1);

        internal void Go(string scene)
        {
            if (Busy) return;
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Busy = true;
            Error = "";
            StartCoroutine(Change(scene));
        }

        IEnumerator Change(string scene)
        {
            while (fade < 1)
            {
                fade = Mathf.Min(1, fade + Time.unscaledDeltaTime * 4);
                yield return null;
            }
            AsyncOperation load = null;
            try
            {
                if (!(ExpeditionStore.GuildTesting && FailNext) && Application.CanStreamedLevelBeLoaded(scene))
                    load = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
            }
            catch (System.Exception ex) { Debug.LogWarning("Portal unavailable. " + ex.Message); }
            FailNext = false;
            if (load == null)
            {
                Error = "Portal interrupted. Your progress is saved. Confirm to retry.";
                fade = 0;
                Busy = false;
                yield break;
            }
            // Single mode unloads this scene before the new owner's Start.
            var camera = Camera.main;
            if (camera && camera.TryGetComponent<AudioListener>(out var listener)) listener.enabled = false;
            yield return load;
        }

        void OnGUI()
        {
            if (fade <= 0) return;
            int depth = GUI.depth;
            GUI.depth = -100;
            GUI.color = new Color(.035f,.012f,.065f,fade);
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.depth = depth;
        }
    }
}
