using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evergreen.DDA
{
    /// <summary>
    /// HUD for the AR gameplay scene: shows who is signed in and their score.
    ///
    /// The login form itself lives in the team's own screen
    /// (Assets/Scenes/Login.unity, driven by LoginSceneController) and is the
    /// only place credentials are entered. This scene therefore never shows a
    /// login card: signing out loads the Login scene again.
    /// </summary>
    [DisallowMultipleComponent]
    public class HudController : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private TMP_Text hudUserText;
        [SerializeField] private TMP_Text hudScoreText;
        [SerializeField] private Button signOutButton;
        [SerializeField] private Button demoScoreButton;

        [Header("Flow")]
        [SerializeField] private string loginScene = "Login";

        private FirebaseBootstrap bootstrap;
        private FirebaseAuthManager auth;
        private FirebaseDatabaseManager database;
        private bool leaving;

        private void Start()
        {
            ResolveManagers();
            BindUiEvents();

            if (auth == null)
            {
                Debug.LogError("[DDA] FirebaseAuthManager is missing from this scene.");
                return;
            }

            auth.SignedIn += OnSignedIn;
            auth.SignedOut += OnSignedOut;
            auth.Failed += OnAuthFailed;

            if (bootstrap != null)
                bootstrap.StateChanged += OnBootstrapChanged;

            auth.EnsureInitialised();

            if (auth.IsSignedIn)
                OnSignedIn(auth.CurrentUser);
        }

        private void OnDestroy()
        {
            if (auth != null)
            {
                auth.SignedIn -= OnSignedIn;
                auth.SignedOut -= OnSignedOut;
                auth.Failed -= OnAuthFailed;
            }

            if (bootstrap != null)
                bootstrap.StateChanged -= OnBootstrapChanged;

            if (database != null)
            {
                database.ProgressChanged -= OnProgressChanged;
                database.DatabaseError -= OnDatabaseError;
            }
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
            if (signOutButton != null) signOutButton.onClick.AddListener(OnSignOutPressed);
            if (demoScoreButton != null) demoScoreButton.onClick.AddListener(OnDemoScorePressed);
        }

        private void OnSignOutPressed()
        {
            // The Login scene is loaded by OnSignedOut once Firebase has
            // actually cleared the session, so we never bounce straight back.
            if (database != null) database.Unbind();

            if (auth != null)
            {
                auth.SignOut();
                // Safety net in case Firebase's state event is slow/dropped.
                Invoke(nameof(GoToLogin), 1f);
            }
            else
            {
                GoToLogin();
            }
        }

        private void OnDemoScorePressed()
        {
            if (auth == null || !auth.IsSignedIn)
            {
                Debug.LogWarning("[DDA] Sign in first.");
                return;
            }

            // Proves the write path from the app to Realtime Database.
            database.AddScore(1);
        }

        private void OnSignedIn(FirebaseUser user)
        {
            if (user == null) return;

            if (hudUserText != null)
                hudUserText.text = "Signed in as " + user.Email;

            database.BindUser(user.UserId);
            database.EnsureProfile(user.Email);
        }

        private void OnSignedOut()
        {
            GoToLogin();
        }

        private void OnAuthFailed(string message)
        {
            Debug.LogWarning("[DDA] " + message);
        }

        private void OnBootstrapChanged()
        {
            if (bootstrap == null) return;

            if (bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
                Debug.LogWarning("[DDA] " + bootstrap.StatusMessage);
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
            Debug.LogWarning("[DDA] " + message);
        }

        private void GoToLogin()
        {
            if (leaving) return;
            leaving = true;

            if (database != null) database.Unbind();

            SceneManager.LoadScene(loginScene);
        }
    }
}
