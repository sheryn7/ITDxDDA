#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using Evergreen.DDA;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evergreen.DDA.EditorTools
{
    /// <summary>
    /// Wires the team's own login screen (Assets/Scenes/Login.unity) to the
    /// DDA Firebase scripts and makes it the first scene in Build Settings.
    ///
    /// Menu:      DDA > Fix Login Scene
    /// Headless:  Unity.exe -batchmode -quit -projectPath . -executeMethod
    ///            Evergreen.DDA.EditorTools.DDALoginSceneSetup.Run
    ///
    /// It only creates what is missing, so re-running is safe.
    /// </summary>
    public static class DDALoginSceneSetup
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string GameScenePath = "Assets/Scenes/ITDxDDA.unity";

        [MenuItem("DDA/Fix Login Scene", false, 4)]
        public static void Run()
        {
            if (!File.Exists(LoginScenePath))
            {
                Debug.LogError("[DDA] " + LoginScenePath + " was not found.");
                return;
            }

            // If the Editor already has this scene open (with unsaved tweaks),
            // stay in it instead of reloading and risking a save prompt.
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != LoginScenePath)
                scene = EditorSceneManager.OpenScene(LoginScenePath, OpenSceneMode.Single);

            Debug.Log("[DDA] Opened " + scene.path + " (" + scene.name + ")");

            bool changed = false;

            // 1. Firebase managers. They are DontDestroyOnLoad, so the same
            //    connection is reused by the gameplay scene after sign-in.
            GameObject managers = FindRoot(scene, "[DDA Firebase]");
            if (managers == null)
            {
                managers = new GameObject("[DDA Firebase]");
                Undo.RegisterCreatedObjectUndo(managers, "Create DDA Firebase Managers");
                changed = true;
                Debug.Log("[DDA] Created [DDA Firebase].");
            }

            changed |= Ensure<FirebaseBootstrap>(managers);
            changed |= Ensure<FirebaseAuthManager>(managers);
            changed |= Ensure<FirebaseDatabaseManager>(managers);

            // 2. The controller that turns taps into Firebase calls.
            LoginSceneController controller = Object.FindFirstObjectByType<LoginSceneController>();
            if (controller == null)
            {
                GameObject controllerObject = new GameObject("DDA Login Screen");
                controller = controllerObject.AddComponent<LoginSceneController>();
                Undo.RegisterCreatedObjectUndo(controllerObject, "Create DDA Login Controller");
                changed = true;
                Debug.Log("[DDA] Created DDA Login Screen.");
            }

            // 3. Point it at her existing UI — nothing is rebuilt or restyled.
            GameObject loginPage = FindRoot(scene, "LogInPage");
            GameObject registerPage = FindRoot(scene, "RegisterPage");

            if (loginPage == null || registerPage == null)
            {
                Debug.LogError("[DDA] LogInPage / RegisterPage not found. Login flow NOT wired.");
                return;
            }

            SerializedObject serialized = new SerializedObject(controller);
            SetReference(serialized, "loginPage", loginPage);
            SetReference(serialized, "registerPage", registerPage);

            SetReference(serialized, "loginEmail", Child<TMP_InputField>(loginPage, "Email"));
            SetReference(serialized, "loginPassword", Child<TMP_InputField>(loginPage, "Password"));
            SetReference(serialized, "loginButton", Child<Button>(loginPage, "LogInButton"));
            SetReference(serialized, "goToRegisterButton", Child<Button>(loginPage, "GoToReg"));
            SetReference(serialized, "loginError", Child<TMP_Text>(loginPage, "ErrorText"));

            SetReference(serialized, "registerEmail", Child<TMP_InputField>(registerPage, "Email"));
            SetReference(serialized, "registerPassword", Child<TMP_InputField>(registerPage, "Password"));
            SetReference(serialized, "registerConfirmPassword", Child<TMP_InputField>(registerPage, "ConfirmPW"));
            SetReference(serialized, "registerButton", Child<Button>(registerPage, "RegisterButton"));
            SetReference(serialized, "goToLoginButton", Child<Button>(registerPage, "GoToLogIn"));
            SetReference(serialized, "registerError", Child<TMP_Text>(registerPage, "ErrorText"));

            SerializedProperty sceneName = serialized.FindProperty("gameplayScene");
            if (sceneName != null) sceneName.stringValue = "ITDxDDA";

            serialized.ApplyModifiedPropertiesWithoutUndo();

            // 4. Login first, gameplay second, so the app opens on her screen.
            List<EditorBuildSettingsScene> scenes =
                new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == LoginScenePath || s.path == GameScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(GameScenePath, true));
            scenes.Insert(0, new EditorBuildSettingsScene(LoginScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            if (changed)
                EditorSceneManager.MarkSceneDirty(scene);

            bool saved = EditorSceneManager.SaveScene(scene, LoginScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[DDA] Login scene saved: " + saved);
            Debug.Log("[DDA] Login flow: pages=" + loginPage.name + "/" + registerPage.name +
                      " | fields=" + (controller != null) +
                      " | build scenes=" + EditorBuildSettings.scenes.Length);
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name) return root;
            }

            return null;
        }

        private static T Child<T>(GameObject parent, string name) where T : Component
        {
            Transform child = parent.transform.Find(name);

            if (child == null)
            {
                Debug.LogWarning("[DDA] " + parent.name + "/" + name + " not found.");
                return null;
            }

            T component = child.GetComponent<T>();
            if (component == null)
                Debug.LogWarning("[DDA] " + parent.name + "/" + name + " has no " + typeof(T).Name + ".");

            return component;
        }

        private static void SetReference(SerializedObject serialized, string property, Object value)
        {
            SerializedProperty target = serialized.FindProperty(property);
            if (target == null)
            {
                Debug.LogWarning("[DDA] Property '" + property + "' not found on LoginSceneController.");
                return;
            }

            target.objectReferenceValue = value;
        }

        private static bool Ensure<T>(GameObject target) where T : Component
        {
            if (target.GetComponent<T>() != null) return false;

            target.AddComponent<T>();
            Debug.Log("[DDA] Added " + typeof(T).Name + " to " + target.name + ".");
            return true;
        }
    }
}
#endif
