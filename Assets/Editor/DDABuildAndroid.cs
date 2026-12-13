#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Evergreen.DDA.EditorTools
{
    /// <summary>
    /// Headless Android build used for the assignment demo APK.
    /// Menu: DDA > Build Android APK
    /// CLI:  Unity.exe -batchmode -quit -projectPath . -executeMethod
    ///       Evergreen.DDA.EditorTools.DDABuildAndroid.Build -buildTarget Android
    /// </summary>
    public static class DDABuildAndroid
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string ScenePath = "Assets/Scenes/ITDxDDA.unity";
        private const string OutputPath = "Submission/DDA_Asg1_Evergreen.apk";

        [MenuItem("DDA/Build Android APK", false, 2)]
        public static void Build()
        {
            string fullPath = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

            // Firebase needs ARM64; the APK is debug-signed for the demo.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { LoginScenePath, ScenePath },
                locationPathName = fullPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log("[DDA] Build " + summary.result + " — " + fullPath +
                      " (" + (summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB)");

            if (summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
#endif
