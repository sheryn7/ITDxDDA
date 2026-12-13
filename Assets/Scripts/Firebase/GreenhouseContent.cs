using System;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;

namespace Evergreen.DDA
{
    /// <summary>
    /// Reads content/greenhouse from Realtime Database and keeps the latest
    /// values available to the team's UI through Title, Description and the
    /// Changed event.
    ///
    /// This remains the Web -> Firebase -> Unity half of the integration, but
    /// deliberately draws no separate greenhouse card over the AR interface.
    /// A future team UI element can subscribe to Changed without another panel.
    /// The last values are cached in PlayerPrefs for a dropped connection.
    /// </summary>
    [DisallowMultipleComponent]
    public class GreenhouseContent : MonoBehaviour
    {
        private const string CacheKey = "dda_greenhouse_json";

        public static GreenhouseContent Instance { get; private set; }

        public static string Title { get; private set; } = "Greenhouse";
        public static string Description { get; private set; } = string.Empty;
        public static bool HasRemoteData { get; private set; }

        /// <summary>Raised whenever the content changes (remote or cached).</summary>
        public static event Action Changed;

        [Serializable]
        public class Payload
        {
            public string title;
            public string description;
        }

        private FirebaseAuthManager auth;
        private Query contentRef;
        private EventHandler<ValueChangedEventArgs> contentHandler;

        // ------------------------------------------------------------------
        // Self-bootstrap: no scene setup needed
        // ------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GreenhouseContent>() != null)
                return;

            GameObject host = new GameObject("[DDA Greenhouse Content]");
            host.AddComponent<GreenhouseContent>();
            DontDestroyOnLoad(host);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadCache();
        }

        private void Start()
        {
            ConnectToAuth();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (auth != null)
            {
                auth.SignedIn -= OnSignedIn;
                auth.SignedOut -= OnSignedOut;
            }

            StopListening();
        }

        // ------------------------------------------------------------------
        // Auth: only listen while somebody is signed in
        // ------------------------------------------------------------------

        private void ConnectToAuth()
        {
            auth = FirebaseAuthManager.Instance != null
                ? FirebaseAuthManager.Instance
                : FindFirstObjectByType<FirebaseAuthManager>();

            if (auth == null)
            {
                // Scene is still building; try again shortly.
                Invoke(nameof(ConnectToAuth), 0.5f);
                return;
            }

            auth.SignedIn += OnSignedIn;
            auth.SignedOut += OnSignedOut;

            if (auth.IsSignedIn)
                OnSignedIn(auth.CurrentUser);
        }

        private void OnSignedIn(FirebaseUser user)
        {
            // Signing in proves Firebase already started, so reading is safe now.
            StartListening();
        }

        private void OnSignedOut()
        {
            StopListening();
        }

        // ------------------------------------------------------------------
        // Database read
        // ------------------------------------------------------------------

        private void StartListening()
        {
            if (contentHandler != null) return;

            if (FirebaseApp.DefaultInstance == null)
            {
                Debug.LogWarning("[DDA] Firebase is not ready yet; greenhouse content not loaded.");
                return;
            }

            contentRef = FirebaseDatabase.DefaultInstance.RootReference
                .Child("content")
                .Child("greenhouse");

            // Keep the last value on device so a dropped link does not erase it.
            contentRef.KeepSynced(true);

            contentHandler = (sender, args) => Apply(args.Snapshot);
            contentRef.ValueChanged += contentHandler;

            contentRef.GetValueAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    Debug.LogWarning("[DDA] Could not read greenhouse content: " + task.Exception);
                    return;
                }

                Apply(task.Result);
            });
        }

        private void StopListening()
        {
            if (contentRef != null && contentHandler != null)
                contentRef.ValueChanged -= contentHandler;

            contentHandler = null;
            contentRef = null;
        }

        private void Apply(DataSnapshot snapshot)
        {
            if (snapshot == null || !snapshot.Exists) return;

            string json = snapshot.GetRawJsonValue();
            if (string.IsNullOrEmpty(json)) return;

            Payload payload;
            try
            {
                payload = JsonUtility.FromJson<Payload>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DDA] Greenhouse content is malformed: " + e.Message);
                return;
            }

            if (payload == null) return;

            if (!string.IsNullOrEmpty(payload.title)) Title = payload.title;
            Description = payload.description ?? string.Empty;
            HasRemoteData = true;

            PlayerPrefs.SetString(CacheKey, json);
            PlayerPrefs.Save();

            Debug.Log("[DDA] Greenhouse content received: " + Title);
            Changed?.Invoke();
        }

        private static void LoadCache()
        {
            string json = PlayerPrefs.GetString(CacheKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                Payload payload = JsonUtility.FromJson<Payload>(json);
                if (payload == null) return;

                if (!string.IsNullOrEmpty(payload.title)) Title = payload.title;
                Description = payload.description ?? string.Empty;
            }
            catch (Exception)
            {
                // A corrupt cache is not worth crashing over; defaults are fine.
            }
        }

    }
}
