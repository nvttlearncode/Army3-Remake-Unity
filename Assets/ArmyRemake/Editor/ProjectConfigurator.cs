using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArmyRemake.Editor
{
    public static class ProjectConfigurator
    {
        private const string ProductName = "Army Reborn Offline";
        private const string AndroidIdentifier = "com.armyreborn.offline";
        private const string PrototypeScene = "Assets/ArmyRemake/Scenes/Prototype.unity";

        [MenuItem("Army Remake/Configure Project")]
        public static void ConfigureProject()
        {
            PlayerSettings.companyName = "Local Revival Project";
            PlayerSettings.productName = ProductName;
            PlayerSettings.bundleVersion = "0.0.1";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidIdentifier);
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(PrototypeScene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Army Remake project settings configured for Windows + Android ARM64.");
        }

        [MenuItem("Army Remake/Build Windows Prototype")]
        public static void BuildWindowsPrototype()
        {
            ConfigureProject();
            Directory.CreateDirectory("Builds/Windows");
            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { PrototypeScene },
                "Builds/Windows/ArmyRebornOffline.exe",
                BuildTarget.StandaloneWindows64,
                BuildOptions.Development);
            Report(report, "Windows");
        }

        [MenuItem("Army Remake/Build Android APK Prototype")]
        public static void BuildAndroidPrototype()
        {
            ConfigureProject();
            EditorUserBuildSettings.buildAppBundle = false;
            Directory.CreateDirectory("Builds/Android");
            BuildReport report = BuildPipeline.BuildPlayer(
                new[] { PrototypeScene },
                "Builds/Android/ArmyRebornOffline-debug.apk",
                BuildTarget.Android,
                BuildOptions.Development | BuildOptions.AllowDebugging);
            Report(report, "Android");
        }

        private static void Report(BuildReport report, string platform)
        {
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"{platform} build failed: {report.summary.result}");
            Debug.Log($"{platform} build succeeded: {report.summary.outputPath} ({report.summary.totalSize} bytes)");
        }
    }
}
