using System;
using UnityEditor;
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

        [MenuItem("Rapid Freeze/Open river")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Rapid Freeze/Check project")]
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
            run.Advance(2.7,0);
            if (run.Points != 85 || run.LastHit != Hazard.Hole)
                throw new InvalidOperationException("The first hole should cost 15 points.");
            Debug.Log("River scene, shaders, fonts and opening collision checked.");
        }

        [MenuItem("Rapid Freeze/Build Windows player")]
        public static void BuildWindows()
        {
            Check();
            string path = "Builds/Windows/Rapid Freeze.exe";
            System.IO.Directory.CreateDirectory("Builds/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Player build failed. See the Console.");
            Debug.Log("Built " + path);
        }
    }
}
