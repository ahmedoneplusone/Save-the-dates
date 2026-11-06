using System.Collections.Generic;
using System.IO;
using Alhaq.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Alhaq.EditorTools
{
    /// <summary>Menu items under "Alhaq" that set the project up and build the playable prototype scene.</summary>
    public static class PrototypeSetup
    {
        const string ScenePath = "Assets/_Game/Scenes/Prototype.unity";

        [MenuItem("Alhaq/Build Prototype Scene", priority = 1)]
        public static void BuildPrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/_Game/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 4.22f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.525f, 0.804f, 0.949f);
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<CameraFit>();

            var game = new GameObject("Game");
            game.AddComponent<GameRunner>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild(ScenePath);
            Debug.Log("[Alhaq] Prototype scene saved to " + ScenePath + ". Press Play: drag to aim, release to kick.");
        }

        [MenuItem("Alhaq/Apply Project Settings", priority = 2)]
        public static void ApplyProjectSettings()
        {
            PlayerSettings.productName = "الحق التمر!";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Debug.Log("[Alhaq] Player settings: product name «الحق التمر!», portrait only, linear colour.");
        }

        static void AddToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
