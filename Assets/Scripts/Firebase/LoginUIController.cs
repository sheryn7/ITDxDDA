using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Evergreen.DDA
{
    /// <summary>
    /// Drives the login screen and the in-game HUD.
    ///
    /// Flow: Firebase starts -> if a session is cached the player goes straight
    /// to the HUD, otherwise the login panel is shown. Signing in binds the
    /// database to that user and starts the live progress listener, so the score
    /// on screen is coming from Realtime Database, not from PlayerPrefs.
    /// </summary>
    public class LoginUIController : MonoBehaviour
    {
        private static readonly Color ErrorColor = new Color(1f, 0.42f, 0.42f);
        private static readonly Color InfoColor = new Color(0.62f, 0.70f, 0.78f);
        private static readonly Color SuccessColor = new Color(0.30f, 0.78f, 0.53f);

        [Header("Panels")]
        [SerializeField] private GameObject loginPanel;
        [SerializeField] private GameObject hudPanel;

        [Header("Login fields")]
        [SerializeField] private TMP_InputField emailField;
        [SerializeField] private TMP_InputField passwordField;
        [SerializeField] private Button signInButton;
        [SerializeField] private Button signUpButton;
        [SerializeField] private Button forgotPasswordButton;
        [SerializeField] private TMP_Text statusText;

        [Header("HUD")]
        [SerializeField] private TMP_Text hudUserText;
        [SerializeField] private TMP_Text hudScoreText;
        [SerializeField] private Button signOutButton;
        [SerializeField] private Button demoScoreButton;

        private FirebaseBootstrap bootstrap;
        private FirebaseAuthManager auth;
        private FirebaseDatabaseManager database;

        private void Start()
        {
            ResolveManagers();
            BindUiEvents();

            if (auth == null)
            {
                ShowStatus("Authentication is not set up in this scene.", MessageKind.Error);
                SetLoginInteractable(false);
                return;
            }

            auth.SignedIn += OnSignedIn;
            auth.SignedOut += OnSignedOut;
            auth.Failed += OnAuthFailed;
            auth.Info += OnAuthInfo;
            auth.BusyChanged += OnBusyChanged;

            if (bootstrap != null)
                bootstrap.StateChanged += OnBootstrapChanged;

            // Order matters: subscribe first, then initialise, so a cached
            // session is not announced before this script is listening.
            auth.EnsureInitialised();

            if (auth.IsSignedIn)
                OnSignedIn(auth.CurrentUser);
            else
            {
                ShowLogin();
                ShowStatus(ConnectionText(), MessageKind.Info);
            }
        }

        private void OnDestroy()
        {
            if (auth != null)
            {
                auth.SignedIn -= OnSignedIn;
                auth.SignedOut -= OnSignedOut;
                auth.Failed -= OnAuthFailed;
                auth.Info -= OnAuthInfo;
                auth.BusyChanged -= OnBusyChanged;
            }

            if (bootstrap != null)
                bootstrap.StateChanged -= OnBootstrapChanged;

            if (database != null)
                database.ProgressChanged -= OnProgressChanged;
        }

        private void ResolveManagers()
        {
            bootstrap = FirebaseBootstrap.Instance != null
                ? FirebaseBootstrap.Instance
                : FindFirstObjectByType<FirebaseBootstrap>();

            auth = FirebaseAuthManager.Instance != null
                ? FirebaseAuthManager.Instance
                : FindFirstObjectByType<FirebaseAuthManager>();

            database = FirebaseDatabaseManager.Instance != null
                ? FirebaseDatabaseManager.Instance
                : FindFirstObjectByType<FirebaseDatabaseManager>();

            if (bootstrap == null)
                bootstrap = new GameObject("[Firebase]").AddComponent<FirebaseBootstrap>();

            if (auth == null)
                auth = bootstrap.gameObject.AddComponent<FirebaseAuthManager>();

            if (database == null)
                database = bootstrap.gameObject.AddComponent<FirebaseDatabaseManager>();

            database.ProgressChanged += OnProgressChanged;
            database.DatabaseError += OnDatabaseError;
        }

        private void BindUiEvents()
        {
            if (signInButton != null) signInButton.onClick.AddListener(OnSignInPressed);
            if (signUpButton != null) signUpButton.onClick.AddListener(OnSignUpPressed);
            if (forgotPasswordButton != null) forgotPasswordButton.onClick.AddListener(OnForgotPasswordPressed);
            if (signOutButton != null) signOutButton.onClick.AddListener(OnSignOutPressed);
            if (demoScoreButton != null) demoScoreButton.onClick.AddListener(OnDemoScorePressed);

            if (emailField != null)
            {
                emailField.onSubmit.AddListener(_ => Focus(passwordField));
            }

            if (passwordField != null)
            {
                passwordField.onSubmit.AddListener(_ => OnSignInPressed());
            }
        }

        // ------------------------------------------------------------------
        // Button handlers
        // ------------------------------------------------------------------

        private void OnSignInPressed()
        {
            if (!EnsureConnected()) return;

            ShowStatus("Signing in...", MessageKind.Info);
            auth.SignIn(emailField.text.Trim(), passwordField.text);
        }

        private void OnSignUpPressed()
        {
            if (!EnsureConnected()) return;

            ShowStatus("Creating your account...", MessageKind.Info);
            auth.SignUp(emailField.text.Trim(), passwordField.text);
        }

        private void OnForgotPasswordPressed()
        {
            if (!EnsureConnected()) return;

            ShowStatus("Sending reset link...", MessageKind.Info);
            auth.SendPasswordReset(emailField.text.Trim());
        }

        private void OnSignOutPressed()
        {
            database.Unbind();
            auth.SignOut();
            ShowLogin();
            ShowStatus("Signed out. Your progress is saved.", MessageKind.Info);
        }

        private void OnDemoScorePressed()
        {
            if (auth == null || !auth.IsSignedIn)
            {
                ShowStatus("Sign in first.", MessageKind.Error);
                return;
            }

            // Proves the write path from the app to Realtime Database.
            database.AddScore(1);
        }

        // ------------------------------------------------------------------
        // Firebase events
        // ------------------------------------------------------------------

        private void OnSignedIn(FirebaseUser user)
        {
            if (user == null) return;

            ShowGame();

            if (hudUserText != null)
                hudUserText.text = "Signed in as " + user.Email;

            // Bind before reading, so every path is uid-scoped.
            database.BindUser(user.UserId);
            database.EnsureProfile(user.Email);

            if (passwordField != null)
                passwordField.text = string.Empty;

            ShowStatus("Signed in.", MessageKind.Success);
        }

        private void OnSignedOut()
        {
            if (database != null) database.Unbind();
            ShowLogin();
        }

        private void OnAuthFailed(string message)
        {
            ShowStatus(message, MessageKind.Error);
        }

        private void OnAuthInfo(string message)
        {
            ShowStatus(message, MessageKind.Success);
        }

        private void OnBusyChanged(bool busy)
        {
            SetLoginInteractable(!busy);

            if (statusText != null && busy && statusText.text.Length > 0)
                statusText.color = InfoColor;
        }

        private void OnBootstrapChanged()
        {
            if (bootstrap == null) return;

            if (bootstrap.IsReady)
            {
                auth.EnsureInitialised();
                ShowStatus("Connected. Sign in to save your progress.", MessageKind.Info);
            }
            else if (bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
            {
                ShowStatus(bootstrap.StatusMessage, MessageKind.Error);
            }
            else
            {
                ShowStatus(bootstrap.StatusMessage, MessageKind.Info);
            }
        }

        private void OnProgressChanged(PlayerProgress progress)
        {
            if (progress == null) return;

            if (hudScoreText != null)
            {
                hudScoreText.text = "Score " + progress.score +
                                    "   |   Scanned " + progress.scannedCount;
            }
        }

        private void OnDatabaseError(string message)
        {
            ShowStatus(message, MessageKind.Error);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        /// <summary>
        /// Firebase checks are slow on cold start. Rather than disabling the
        /// buttons silently, tell the player what is happening and retry.
        /// </summary>
        private bool EnsureConnected()
        {
            if (bootstrap == null) return false;

            if (bootstrap.IsReady) return true;

            if (bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
            {
                ShowStatus("Reconnecting to Firebase...", MessageKind.Info);
                bootstrap.Initialise();
            }
            else
            {
                ShowStatus("Still connecting. One moment...", MessageKind.Info);
            }

            return false;
        }

        private string ConnectionText()
        {
            if (bootstrap == null) return string.Empty;
            return bootstrap.IsReady ? "Connected. Sign in to save your progress." : bootstrap.StatusMessage;
        }

        private void ShowLogin()
        {
            if (loginPanel != null) loginPanel.SetActive(true);
            if (hudPanel != null) hudPanel.SetActive(false);
            SetLoginInteractable(true);
        }

        private void ShowGame()
        {
            if (loginPanel != null) loginPanel.SetActive(false);
            if (hudPanel != null) hudPanel.SetActive(true);
        }

        private void SetLoginInteractable(bool value)
        {
            if (emailField != null) emailField.interactable = value;
            if (passwordField != null) passwordField.interactable = value;
            if (signInButton != null) signInButton.interactable = value;
            if (signUpButton != null) signUpButton.interactable = value;
            if (forgotPasswordButton != null) forgotPasswordButton.interactable = value;
        }

        private enum MessageKind { Info, Error, Success }

        private void ShowStatus(string message, MessageKind kind)
        {
            if (statusText == null) return;

            statusText.text = message;
            switch (kind)
            {
                case MessageKind.Error:
                    statusText.color = ErrorColor;
                    break;
                case MessageKind.Success:
                    statusText.color = SuccessColor;
                    break;
                default:
                    statusText.color = InfoColor;
                    break;
            }
        }

        private static void Focus(TMP_InputField field)
        {
            if (field != null) field.Select();
        }
    }
}
