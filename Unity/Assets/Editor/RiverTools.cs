using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RapidFreeze.Editor
{
    public static class RiverTools
    {
        const string ScenePath = "Assets/River.unity";

        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            // A fresh import may open an empty Untitled scene. Keep edits in any
            // existing scene intact while making the first Play button work.
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode) return;
                var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                if (active.isDirty || !string.IsNullOrEmpty(active.path)) return;
                EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            };
        }

        [MenuItem("Shiver River/Open river")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Shiver River/Check project")]
        public static void Check()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new InvalidOperationException("Missing River scene.");
            foreach (string name in new[] { "BlueIce", "Alpenglow", "Flurries", "Snowpack" })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/"+name+".shader");
                if (!shader || ShaderUtil.ShaderHasError(shader))
                    throw new InvalidOperationException("Check shader " + name);
            }
            foreach (string name in new[] { "LilitaOne", "Nunito" })
                if (!AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/"+name+".ttf"))
                    throw new InvalidOperationException("Missing font " + name);

            var run = new SkatingRun();
            run.Advance(4,0);
            if (run.Course[0].Distance <= run.Distance + 1.5 || run.Points != 100)
                throw new InvalidOperationException("The opening four seconds should be clear.");
            // Test collisions independently of the random opening.
            run.Course.Clear();
            run.Course.Add(new Obstacle(Hazard.Hole,run.Distance + 3,0));
            run.Advance(.5,0);
            if (run.Points != 85 || run.LastHit != Hazard.Hole)
                throw new InvalidOperationException("The first hole should cost 15 points.");
            var endless = new SkatingRun(1, 12, endless: true);
            endless.Advance(10,0);
            if (endless.Finished || endless.SpeedStep != 1 || Math.Abs(endless.Speed - 9.24) > .000001)
                throw new InvalidOperationException("Endless should speed up at 10 seconds regardless of the timer.");
            endless.Advance(120,1);
            if (!endless.Finished || endless.Points != 0)
                throw new InvalidOperationException("Endless should finish when all points are gone.");
            Debug.Log("River scene, shaders, fonts, timed collision and endless run checked.");
        }

        [MenuItem("Shiver River/Build Windows player")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Shiver River.exe");
        }

        [MenuItem("Shiver River/Export iOS project")]
        public static void BuildIOS()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS)
                throw new InvalidOperationException("Switch to iOS in Build Profiles before exporting.");

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/RapidFreeze.png");
            if (!icon || icon.width != 1024 || icon.height != 1024)
                throw new InvalidOperationException("A 1024 x 1024 app icon is required.");

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Application);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, "com.brianhoulihan.rapidfreeze");
            PlayerSettings.iOS.appleEnableAutomaticSigning = true;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            Build(BuildTarget.iOS, "Builds/iOS");
        }

        static void Build(BuildTarget target, string path)
        {
            Check();
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = target,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Player build failed. See the Console.");
            // GameCI's macOS runner checks this success marker for custom builds.
            Debug.Log("Build succeeded! Built " + path);
        }
    }
}
