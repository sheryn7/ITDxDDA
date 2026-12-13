#if UNITY_EDITOR
using System.IO;
using Evergreen.DDA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evergreen.DDA.EditorTools
{
    /// <summary>
    /// Applies the compact HUD layout to the gameplay scene and saves it, so
    /// the Edit-mode view matches what the app does at runtime.
    ///
    /// The layout itself lives in HudController.ApplyCompactLayout, which also
    /// runs in play mode, so this menu is a convenience rather than a
    /// requirement.
    ///
    /// Menu:      DDA > Tidy HUD
    /// Headless:  Unity.exe -batchmode -quit -projectPath . -executeMethod
    ///            Evergreen.DDA.EditorTools.DDAHudLayout.Run
    ///
    /// Re-running is safe.
    /// </summary>
    public static class DDAHudLayout
    {
        private const string GameScenePath = "Assets/Scenes/ITDxDDA.unity";

        [MenuItem("DDA/Tidy HUD", false, 5)]
        public static void Run()
        {
            if (!File.Exists(GameScenePath))
            {
                Debug.LogError("[DDA] " + GameScenePath + " was not found.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != GameScenePath)
                scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            GameObject canvas = FindRoot(scene, "DDA Canvas");
            if (canvas == null)
            {
                Debug.LogError("[DDA] DDA Canvas not found in " + scene.path);
                return;
            }

            Transform hud = canvas.transform.Find("HUD Panel");
            if (hud == null)
            {
                Debug.LogError("[DDA] DDA Canvas/HUD Panel not found.");
                return;
            }

            HudController.ApplyCompactLayout(canvas.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, GameScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[DDA] HUD tidied: counter uses ARCanvas/ScanPanel/TopBanner/ProgressText" +
                      " | old HUD elements hidden | Sign Out only | scene saved=" + saved);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }

            return null;
        }
    }
}
#endif
