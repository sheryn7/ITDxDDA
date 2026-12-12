using System;
using Firebase;
using Firebase.Auth;
using Firebase.Database;
using Firebase.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Evergreen.DDA
{
    /// <summary>
    /// Reads content/greenhouse from Realtime Database and shows it on screen.
    ///
    /// This is the Web -> Firebase -> Unity half of the integration:
    /// edit the greenhouse title/description/reward on the admin dashboard,
    /// and the app updates while it is running.
    ///
    /// It adds itself at play time (see Bootstrap), so there is nothing to drag
    /// into the scene and no prefab to wire. The last values are cached in
    /// PlayerPrefs, so the card still shows something if the connection drops.
    ///
    /// ScanReporter uses GreenhouseContent.Reward instead of a hard-coded 10.
    /// </summary>
    [DisallowMultipleComponent]
    public class GreenhouseContent : MonoBehaviour
    {
        private const string CacheKey = "dda_greenhouse_json";
        private const int DefaultReward = 10;

        public static GreenhouseContent Instance { get; private set; }

        public static string Title { get; private set; } = "Greenhouse";
        public static string Description { get; private set; } = string.Empty;
        public static int Reward { get; private set; } = DefaultReward;
        public static bool HasRemoteData { get; private set; }

        /// <summary>Raised whenever the content changes (remote or cached).</summary>
        public static event Action Changed;

        [Serializable]
        public class Payload
        {
            public string title;
            public string description;
            public int reward;
        }

        private FirebaseAuthManager auth;
        private Query contentRef;
        private EventHandler<ValueChangedEventArgs> contentHandler;

        private GameObject card;
        private TMP_Text titleText;
        private TMP_Text bodyText;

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
            BuildUi();
            RefreshUi();
            SetVisible(false); // only shown while signed in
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
            SetVisible(true);

            // Signing in proves Firebase already started, so reading is safe now.
            StartListening();
        }

        private void OnSignedOut()
        {
            StopListening();
            SetVisible(false);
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

            // Keep the last value on device so a dropped link does not erase the card.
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
            Reward = payload.reward > 0 ? payload.reward : DefaultReward;
            HasRemoteData = true;

            PlayerPrefs.SetString(CacheKey, json);
            PlayerPrefs.Save();

            Debug.Log("[DDA] Greenhouse content: " + Title + " (" + Reward + " pts)");
            RefreshUi();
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
                Reward = payload.reward > 0 ? payload.reward : DefaultReward;
            }
            catch (Exception)
            {
                // A corrupt cache is not worth crashing over; defaults are fine.
            }
        }

        // ------------------------------------------------------------------
        // Screen card
        // ------------------------------------------------------------------

        private void BuildUi()
        {
            GameObject canvasObject = new GameObject("Content Canvas",
                typeof(Canvas), typeof(CanvasScaler));

            canvasObject.transform.SetParent(transform, false);

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600; // above the DDA login/HUD canvas (500)

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            card = new GameObject("Greenhouse Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvasObject.transform, false);

            RectTransform cardRect = (RectTransform)card.transform;
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(0f, 1f);
            cardRect.pivot = new Vector2(0f, 1f);
            cardRect.anchoredPosition = new Vector2(32f, -352f); // just below the HUD
            cardRect.sizeDelta = new Vector2(912f, 188f);

            Image background = card.GetComponent<Image>();
            background.color = new Color32(0x18, 0x20, 0x26, 0xE6);

            GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(card.transform, false);
            RectTransform accentRect = (RectTransform)accent.transform;
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = Vector2.zero;
            accentRect.sizeDelta = new Vector2(6f, 0f);
            accent.GetComponent<Image>().color = new Color32(0x3F, 0xB8, 0x7A, 0xFF);

            titleText = NewText("Title", card.transform, 36f, new Color32(0xF2, 0xF6, 0xF5, 0xFF));
            titleText.fontStyle = FontStyles.Bold;
            titleText.textWrappingMode = TextWrappingModes.NoWrap;
            titleText.overflowMode = TextOverflowModes.Ellipsis;
            SetOffsets(titleText.rectTransform, 30f, -18f, -30f, 118f);

            bodyText = NewText("Body", card.transform, 24f, new Color32(0x8A, 0x9B, 0xA8, 0xFF));
            bodyText.overflowMode = TextOverflowModes.Ellipsis;
            SetOffsets(bodyText.rectTransform, 30f, -76f, -30f, 14f);
        }

        private void RefreshUi()
        {
            if (titleText == null || bodyText == null) return;

            titleText.text = Title;

            string rewardLine = "Reward " + Reward + " pts per scan";
            bodyText.text = string.IsNullOrEmpty(Description)
                ? rewardLine
                : rewardLine + "\n" + Description;
        }

        private void SetVisible(bool visible)
        {
            if (card != null) card.SetActive(visible);
        }

        private static TMP_Text NewText(string name, Transform parent, float size, Color color)
        {
            GameObject textObject = new GameObject(name,
                typeof(RectTransform), typeof(TextMeshProUGUI));

            textObject.transform.SetParent(parent, false);

            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.TopLeft;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font != null) text.font = font;

            return text;
        }

        private static void SetOffsets(RectTransform rect, float left, float top, float right, float bottom)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);   // bottom edge
            rect.offsetMax = new Vector2(right, top);     // top edge
        }
    }
}
