#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Evergreen.DDA.EditorTools
{
    /// <summary>
    /// Adds the DDA Firebase objects to the gameplay scene used on the
    /// integration-test branch. Run from the menu (DDA > Fix Integration Scene)
    /// or headless:
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod
    ///   Evergreen.DDA.EditorTools.DDAIntegrationSetup.Run
    ///
    /// It only creates what is missing, so re-running is safe.
    /// </summary>
    public static class DDAIntegrationSetup
    {
        private const string ScenePath = "Assets/Scenes/ITDxDDA.unity";

        [MenuItem("DDA/Fix Integration Scene", false, 3)]
        public static void Run()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[DDA] Opened " + scene.path + " (" + scene.name + ")");

            bool changed = false;

            // 1. Login card + HUD + Firebase managers (Bootstrap/Auth/Database).
            if (Object.FindFirstObjectByType<LoginUIController>() == null)
            {
                DDALoginUISetup.Setup();
                changed = true;
                Debug.Log("[DDA] Login UI added to the gameplay scene.");
            }
            else
            {
                Debug.Log("[DDA] LoginUIController already present — left untouched.");
            }

            // 2. Scan reporting (finds the ARTrackedImageManager at runtime).
            if (Object.FindFirstObjectByType<ScanReporter>() == null)
            {
                GameObject scanReporter = new GameObject("Scan Reporter");
                scanReporter.AddComponent<ScanReporter>();
                Undo.RegisterCreatedObjectUndo(scanReporter, "Create Scan Reporter");
                changed = true;
                Debug.Log("[DDA] Scan Reporter added.");
            }
            else
            {
                Debug.Log("[DDA] ScanReporter already present — left untouched.");
            }

            // 3. Buttons need an EventSystem.
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                Debug.LogWarning("[DDA] No EventSystem in the scene — UI buttons will not respond.");

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.SaveAssets();
                Debug.Log("[DDA] Scene saved: " + saved);
            }

            int roots = scene.GetRootGameObjects().Length;
            Debug.Log("[DDA] Done. Root objects: " + roots +
                      " | LoginUIController: " + (Object.FindFirstObjectByType<LoginUIController>() != null) +
                      " | ScanReporter: " + (Object.FindFirstObjectByType<ScanReporter>() != null) +
                      " | FirebaseBootstrap: " + (Object.FindFirstObjectByType<FirebaseBootstrap>() != null));
        }
    }
}
#endif
