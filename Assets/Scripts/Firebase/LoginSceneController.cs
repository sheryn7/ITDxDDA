using System.Collections;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Management;

namespace Evergreen.DDA
{
    /// <summary>
    /// Drives the team's own login screen (Assets/Scenes/Login.unity) with
    /// Firebase Authentication.
    ///
    /// It reuses the same FirebaseBootstrap / FirebaseAuthManager /
    /// FirebaseDatabaseManager objects as the gameplay scene, so signing in
    /// here carries straight through to the HUD in ITDxDDA.unity.
    /// On success it loads the AR scene; the AR scene's HudController sees
    /// the signed-in user and shows the HUD.
    /// </summary>
    [DisallowMultipleComponent]
    public class LoginSceneController : MonoBehaviour
    {
        private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f);
        private static readonly Color InfoColor = new Color(0.62f, 0.70f, 0.78f);
        private static readonly Color SuccessColor = new Color(0.30f, 0.78f, 0.53f);

        [Header("Pages")]
        [SerializeField] private GameObject loginPage;
        [SerializeField] private GameObject registerPage;

        [Header("Log In page")]
        [SerializeField] private TMP_InputField loginEmail;
        [SerializeField] private TMP_InputField loginPassword;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button goToRegisterButton;
        [SerializeField] private TMP_Text loginError;

        [Header("Register page")]
        [SerializeField] private TMP_InputField registerEmail;
        [SerializeField] private TMP_InputField registerPassword;
        [SerializeField] private TMP_InputField registerConfirmPassword;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button goToLoginButton;
        [SerializeField] private TMP_Text registerError;

        [Header("Flow")]
        [SerializeField] private string gameplayScene = "ITDxDDA";

        private FirebaseBootstrap bootstrap;
        private FirebaseAuthManager auth;
        private bool openingGame;

        private void Awake()
        {
            ResolveManagers();
            BindButtons();
        }

        private void Start()
        {
            ClearStatus(loginError);
            ClearStatus(registerError);
            ShowLoginPage();

            if (auth == null)
            {
                ShowMessage("Firebase is missing from this scene.", MessageKind.Error);
                SetInteractable(false);
                return;
            }

            auth.SignedIn += OnSignedIn;
            auth.SignedOut += OnSignedOut;
            auth.Failed += OnFailed;
            auth.Info += OnInfo;
            auth.BusyChanged += OnBusyChanged;

            if (bootstrap != null)
                bootstrap.StateChanged += OnBootstrapChanged;

            auth.EnsureInitialised();

            // The Firebase SDK keeps the session across scenes and app restarts,
            // so a returning player skips straight to the greenhouse.
            if (auth.IsSignedIn)
                OnSignedIn(auth.CurrentUser);
            else
                ShowConnectionMessage();
        }

        private void OnDestroy()
        {
            if (auth != null)
            {
                auth.SignedIn -= OnSignedIn;
                auth.SignedOut -= OnSignedOut;
                auth.Failed -= OnFailed;
                auth.Info -= OnInfo;
                auth.BusyChanged -= OnBusyChanged;
            }

            if (bootstrap != null)
                bootstrap.StateChanged -= OnBootstrapChanged;
        }

        private void ResolveManagers()
        {
            bootstrap = FirebaseBootstrap.Instance;
            if (bootstrap == null) bootstrap = FindFirstObjectByType<FirebaseBootstrap>();

            auth = FirebaseAuthManager.Instance;
            if (auth == null) auth = FindFirstObjectByType<FirebaseAuthManager>();

            FirebaseDatabaseManager database = FirebaseDatabaseManager.Instance;
            if (database == null) database = FindFirstObjectByType<FirebaseDatabaseManager>();

            if (bootstrap == null)
            {
                GameObject managers = new GameObject("[DDA Firebase]");
                bootstrap = managers.AddComponent<FirebaseBootstrap>();
            }

            // All three live on the DontDestroyOnLoad bootstrap object, so the
            // gameplay scene reuses the same connection instead of starting over.
            if (auth == null)
                auth = bootstrap.gameObject.AddComponent<FirebaseAuthManager>();

            if (database == null)
                bootstrap.gameObject.AddComponent<FirebaseDatabaseManager>();
        }

        private void BindButtons()
        {
            if (loginButton != null) loginButton.onClick.AddListener(OnLoginPressed);
            if (registerButton != null) registerButton.onClick.AddListener(OnRegisterPressed);
            if (goToLoginButton != null) goToLoginButton.onClick.AddListener(ShowLoginPage);
            if (goToRegisterButton != null) goToRegisterButton.onClick.AddListener(ShowRegisterPage);

            if (loginPassword != null)
                loginPassword.onSubmit.AddListener(_ => OnLoginPressed());

            if (registerConfirmPassword != null)
                registerConfirmPassword.onSubmit.AddListener(_ => OnRegisterPressed());
        }

        private void OnLoginPressed()
        {
            if (openingGame || auth == null) return;
            if (!EnsureConnected()) return;

            ShowMessage("Signing in...", MessageKind.Info);
            auth.SignIn(loginEmail.text.Trim(), loginPassword.text);
        }

        private void OnRegisterPressed()
        {
            if (openingGame || auth == null) return;

            string email = registerEmail.text.Trim();
            string password = registerPassword.text;
            string confirm = registerConfirmPassword.text;

            if (password.Length < 6)
            {
                ShowMessage("Passwords need at least 6 characters.", MessageKind.Error);
                return;
            }

            if (password != confirm)
            {
                ShowMessage("Those passwords don't match.", MessageKind.Error);
                return;
            }

            if (!EnsureConnected()) return;

            ShowMessage("Planting your account...", MessageKind.Info);
            auth.SignUp(email, password);
        }

        private void OnSignedIn(FirebaseUser user)
        {
            if (user == null || openingGame) return;

            openingGame = true;
            SetInteractable(false);
            ShowMessage("Signed in as " + user.Email + ". Opening your greenhouse...",
                MessageKind.Success);

            StartCoroutine(OpenGameplayScene());
        }

        private IEnumerator OpenGameplayScene()
        {
            yield return new WaitForSecondsRealtime(0.6f);

            if (!Application.CanStreamedLevelBeLoaded(gameplayScene))
            {
                ShowMessage("Scene '" + gameplayScene + "' is missing from Build Settings.",
                    MessageKind.Error);
                openingGame = false;
                SetInteractable(true);
                yield break;
            }

            #if UNITY_EDITOR
            var xrManager = XRGeneralSettings.Instance.Manager;

            if (xrManager != null)
            {
                xrManager.StopSubsystems();
                xrManager.DeinitializeLoader();

                yield return null;
                yield return xrManager.InitializeLoader();

                if (xrManager.activeLoader != null)
                    xrManager.StartSubsystems();
            }
        #endif

        SceneManager.LoadScene(gameplayScene);
        }

        private void OnSignedOut()
        {
            if (!openingGame) ShowLoginPage();
        }

        private void OnFailed(string message)
        {
            ShowMessage(message, MessageKind.Error);
            SetInteractable(true);
        }

        private void OnInfo(string message)
        {
            ShowMessage(message, MessageKind.Success);
        }

        private void OnBusyChanged(bool busy)
        {
            SetInteractable(!busy);
        }

        private void OnBootstrapChanged()
        {
            if (bootstrap == null || openingGame) return;

            if (bootstrap.IsReady)
            {
                if (auth != null) auth.EnsureInitialised();
                if (auth != null && auth.IsSignedIn) return;
                ShowConnectionMessage();
            }
            else if (bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
            {
                ShowMessage(bootstrap.StatusMessage, MessageKind.Error);
            }
            else
            {
                ShowMessage(bootstrap.StatusMessage, MessageKind.Info);
            }
        }

        private bool EnsureConnected()
        {
            if (bootstrap == null) return false;
            if (bootstrap.IsReady) return true;

            if (bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
            {
                ShowMessage("Reconnecting to Firebase...", MessageKind.Info);
                bootstrap.Initialise();
            }
            else
            {
                ShowMessage("Still connecting. One moment...", MessageKind.Info);
            }

            return false;
        }

        private void ShowConnectionMessage()
        {
            if (bootstrap == null) return;

            ShowMessage(
                bootstrap.IsReady
                    ? "Connected. Sign in to keep your progress."
                    : bootstrap.StatusMessage,
                MessageKind.Info);
        }

        private void ShowLoginPage()
        {
            if (loginPage != null) loginPage.SetActive(true);
            if (registerPage != null) registerPage.SetActive(false);
            ClearStatus(loginError);
        }

        private void ShowRegisterPage()
        {
            if (loginPage != null) loginPage.SetActive(false);
            if (registerPage != null) registerPage.SetActive(true);
            ClearStatus(registerError);
        }

        private TMP_Text ActiveStatusText
        {
            get
            {
                bool onRegister = registerPage != null && registerPage.activeSelf;
                return onRegister ? registerError : loginError;
            }
        }

        private void ShowMessage(string message, MessageKind kind)
        {
            TMP_Text target = ActiveStatusText;
            if (target == null) return;

            target.text = message;

            switch (kind)
            {
                case MessageKind.Error:
                    target.color = ErrorColor;
                    break;
                case MessageKind.Success:
                    target.color = SuccessColor;
                    break;
                default:
                    target.color = InfoColor;
                    break;
            }
        }

        private static void ClearStatus(TMP_Text target)
        {
            if (target != null) target.text = string.Empty;
        }

        private void SetInteractable(bool value)
        {
            bool enabled = value && !openingGame;

            if (loginEmail != null) loginEmail.interactable = enabled;
            if (loginPassword != null) loginPassword.interactable = enabled;
            if (registerEmail != null) registerEmail.interactable = enabled;
            if (registerPassword != null) registerPassword.interactable = enabled;
            if (registerConfirmPassword != null) registerConfirmPassword.interactable = enabled;
            if (loginButton != null) loginButton.interactable = enabled;
            if (registerButton != null) registerButton.interactable = enabled;
        }

        private enum MessageKind { Info, Error, Success }
    }
}
