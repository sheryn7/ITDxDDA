using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Evergreen.DDA
{
    /// <summary>
    /// Minimal HUD for the AR gameplay scene. The plants-discovered counter is
    /// written directly into the team's existing Evergreen top banner, and the
    /// only separate DDA control left on screen is a small Sign Out button.
    ///
    /// The login form itself lives in Assets/Scenes/Login.unity. Signing out
    /// clears the Firebase session and loads that scene again.
    /// </summary>
    [DisallowMultipleComponent]
    public class HudController : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private TMP_Text hudPlantsText;
        [SerializeField] private Button signOutButton;

        [Header("Flow")]
        [SerializeField] private string loginScene = "Login";

        private FirebaseBootstrap bootstrap;
        private FirebaseAuthManager auth;
        private FirebaseDatabaseManager database;
        private bool leaving;

        /// <summary>
        /// Removes the old DDA strip and leaves only a small Sign Out button
        /// over the top-right of the team's banner. The counter itself belongs
        /// to ARCanvas/ScanPanel/TopBanner and is not duplicated here.
        /// </summary>
        public static void ApplyCompactLayout(Transform canvas)
        {
            if (canvas == null) return;

            RectTransform panel = canvas.Find("HUD Panel") as RectTransform;
            if (panel == null) return;

            Image background = panel.GetComponent<Image>();
            if (background != null) background.enabled = false;

            // Transparent overlay matching the 320-unit Evergreen header.
            Place(panel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 320f));

            SetChildActive(panel, "User Text", false);
            SetChildActive(panel, "Score Text", false);
            SetChildActive(panel, "Demo Score Button", false);
            SetChildActive(panel, "Sign Out Button", true);

            PlaceChild(panel, "Sign Out Button", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24f, -24f), new Vector2(150f, 60f));

            TMP_Text signOutLabel = panel.Find("Sign Out Button/Label")?.GetComponent<TMP_Text>();
            if (signOutLabel != null)
            {
                signOutLabel.text = "SIGN OUT";
                signOutLabel.fontSize = 22f;
            }

            Debug.Log("[DDA] HUD layout: counter in Evergreen header; Sign Out only.");
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            Transform child = parent.Find(name);
            if (child != null) child.gameObject.SetActive(active);
        }

        private static void PlaceChild(RectTransform parent, string name,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform child = parent.Find(name) as RectTransform;
            if (child == null) return;

            Place(child, anchor, anchor, pivot, position, size);
        }

        private static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private void Awake()
        {
            ApplyCompactLayout(transform);
            ResolveHeaderText();

            if (hudPlantsText != null)
            {
                hudPlantsText.text = "0/" + GardenGoal.TotalPlants + " plants discovered";
                hudPlantsText.fontSize = 30f;
                hudPlantsText.color = Color.white;
                hudPlantsText.rectTransform.sizeDelta = new Vector2(600f, 60f);
            }
        }

        private void ResolveHeaderText()
        {
            if (hudPlantsText != null) return;

            GameObject arCanvas = GameObject.Find("ARCanvas");
            if (arCanvas != null)
            {
                hudPlantsText = arCanvas.transform
                    .Find("ScanPanel/TopBanner/ProgressText")?.GetComponent<TMP_Text>();
            }
        }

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

        private void OnSignedIn(FirebaseUser user)
        {
            if (user == null) return;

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

            if (hudPlantsText != null)
            {
                hudPlantsText.text = progress.collectedCount + "/" + GardenGoal.TotalPlants +
                                     " plants discovered";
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
