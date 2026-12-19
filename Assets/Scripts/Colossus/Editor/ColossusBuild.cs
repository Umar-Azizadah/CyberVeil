using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CyberVeil.Colossus.Editor
{
    /// <summary>Build the isolated Heart campaign without changing the legacy build scene list.</summary>
    public static class ColossusBuild
    {
        private const string ScenePath = "Assets/Scenes/CyberVeil_Heart.unity";
        private const string Output = "Build/Heart-Restored";

        private static Shader RequireShader(string name)
        {
            var shader = Shader.Find(name);
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new BuildFailedException($"Missing or invalid shader: {name}");
            return shader;
        }

        [MenuItem("CyberVeil/Heart/Create scene")]
        public static void MakeScene()
        {
            if (File.Exists(ScenePath)) return;
            if (File.Exists(ScenePath + ".meta"))
                throw new BuildFailedException("Heart scene is missing but its metadata remains. Check the original before recreating it.");

            var lit = RequireShader("Universal Render Pipeline/Lit");
            var unlit = RequireShader("Universal Render Pipeline/Unlit");
            var sky = RequireShader("CyberVeil/Firmament");
            var surface = RequireShader("CyberVeil/Veymar");

            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene))
                    throw new BuildFailedException("Cannot activate Heart scene.");
                var game = new GameObject("CyberVeil").AddComponent<Pilgrimage>();
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogDensity = .023f;
                game.lit = lit;
                game.unlit = unlit;
                game.sky = sky;
                game.surface = surface;
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new BuildFailedException("Could not save " + ScenePath);
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [MenuItem("CyberVeil/Heart/Build Windows x64")]
        public static void Windows()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                BuildPipeline.isBuildingPlayer)
                throw new BuildFailedException("Wait for Edit Mode and compilation to finish before building.");
            MakeScene();
            RequireShader("CyberVeil/Firmament");
            RequireShader("CyberVeil/Veymar");
            if (!Resources.Load<UnityEngine.Rendering.VolumeProfile>("HeartAtmosphere"))
                throw new BuildFailedException("The HeartAtmosphere volume profile is missing.");
            Directory.CreateDirectory(Output);
            var target = NamedBuildTarget.Standalone;
            var original = PlayerSettings.GetScriptingBackend(target);
            try
            {
                if (original != ScriptingImplementation.Mono2x)
                    PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.Mono2x);
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.StandaloneWindows64,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    locationPathName = Output + "/CyberVeil.exe",
                    options = BuildOptions.None
                });
                if (report == null || report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Heart build failed. See the Editor log for details.");
                const string fonts = "Assets/Colossus/Resources/Type";
                if (Directory.Exists(fonts))
                    foreach (var source in Directory.GetFiles(fonts, "*_OFL.txt"))
                        File.Copy(source, Path.Combine(Output, Path.GetFileName(source)), true);
                if (File.Exists("docs/Colossus.md"))
                    File.Copy("docs/Colossus.md", Output + "/Colossus.md", true);
                Debug.Log($"CyberVeil Windows player built at {report.summary.outputPath} ({report.summary.totalSize:N0} bytes)");
            }
            finally
            {
                if (original != ScriptingImplementation.Mono2x)
                {
                    PlayerSettings.SetScriptingBackend(target, original);
                    AssetDatabase.SaveAssets();
                }
            }
        }
    }
}
