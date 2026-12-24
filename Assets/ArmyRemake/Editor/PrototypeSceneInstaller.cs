using System.IO;
using ArmyRemake.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArmyRemake.Editor
{
    [InitializeOnLoad]
    public static class PrototypeSceneInstaller
    {
        private const string SceneDirectory = "Assets/ArmyRemake/Scenes";
        private const string ScenePath = SceneDirectory + "/Prototype.unity";

        static PrototypeSceneInstaller()
        {
            EditorApplication.delayCall += EnsureSceneExists;
        }

        [MenuItem("Army Remake/Create or Reset Prototype Scene")]
        public static void CreateOrResetScene()
        {
            Directory.CreateDirectory(SceneDirectory);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("Army Reborn Prototype");
            root.AddComponent<GameFlowController>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = root;
            AssetDatabase.SaveAssets();
            Debug.Log("Army Remake prototype scene created: " + ScenePath);
        }

        private static void EnsureSceneExists()
        {
            if (Application.isPlaying || File.Exists(ScenePath)) return;
            CreateOrResetScene();
        }
    }
}
