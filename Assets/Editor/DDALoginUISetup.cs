#if UNITY_EDITOR
using Evergreen.DDA;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// One-click scene setup: DDA > Setup Login UI.
///
/// Builds the login screen and HUD as real scene objects (not runtime-only),
/// creates the Firebase manager object, and wires every reference, so there is
/// nothing to drag in the Inspector.
///
/// Safe to re-run: it refuses to build a second copy.
/// </summary>
public static class DDALoginUISetup
{
    private static readonly Color BackgroundColor = new Color32(0x0B, 0x0F, 0x12, 0xFF);
    private static readonly Color CardColor = new Color32(0x18, 0x20, 0x26, 0xFF);
    private static readonly Color InputColor = new Color32(0x0F, 0x16, 0x1B, 0xFF);
    private static readonly Color AccentColor = new Color32(0x3F, 0xB8, 0x7A, 0xFF);
    private static readonly Color SecondaryColor = new Color32(0x2A, 0x35, 0x3D, 0xFF);
    private static readonly Color TextColor = new Color32(0xF2, 0xF6, 0xF5, 0xFF);
    private static readonly Color MutedColor = new Color32(0x8A, 0x9B, 0xA8, 0xFF);

    private static Sprite _uiSprite;
    private static Sprite _inputSprite;

    [MenuItem("DDA/Setup Login UI", false, 1)]
    public static void Setup()
    {
        if (Object.FindFirstObjectByType<LoginUIController>() != null)
        {
            EditorUtility.DisplayDialog(
                "DDA Login UI",
                "A LoginUIController already exists in this scene. Delete it first if you want to rebuild the screen.",
                "OK");
            return;
        }

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            Debug.LogWarning("[DDA] No EventSystem in this scene. Buttons will not respond until one exists.");

        _uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        _inputSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");

        GameObject canvasObject = BuildCanvas();
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create DDA Login UI");

        bool createdManagers;
        GameObject managersObject = BuildManagers(out createdManagers);
        if (createdManagers)
            Undo.RegisterCreatedObjectUndo(managersObject, "Create DDA Firebase Managers");

        RectTransform loginPanel = BuildLoginPanel(canvasObject.transform,
            out TMP_InputField emailField,
            out TMP_InputField passwordField,
            out Button signInButton,
            out Button signUpButton,
            out Button forgotPasswordButton,
            out TMP_Text statusText);

        RectTransform hudPanel = BuildHud(canvasObject.transform,
            out TMP_Text hudUserText,
            out TMP_Text hudScoreText,
            out Button signOutButton,
            out Button demoScoreButton);

        hudPanel.gameObject.SetActive(false);

        LoginUIController controller = canvasObject.AddComponent<LoginUIController>();

        SerializedObject serialized = new SerializedObject(controller);
        SetReference(serialized, "loginPanel", loginPanel.gameObject);
        SetReference(serialized, "hudPanel", hudPanel.gameObject);
        SetReference(serialized, "emailField", emailField);
        SetReference(serialized, "passwordField", passwordField);
        SetReference(serialized, "signInButton", signInButton);
        SetReference(serialized, "signUpButton", signUpButton);
        SetReference(serialized, "forgotPasswordButton", forgotPasswordButton);
        SetReference(serialized, "statusText", statusText);
        SetReference(serialized, "hudUserText", hudUserText);
        SetReference(serialized, "hudScoreText", hudScoreText);
        SetReference(serialized, "signOutButton", signOutButton);
        SetReference(serialized, "demoScoreButton", demoScoreButton);
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = canvasObject;

        Debug.Log("[DDA] Login UI created. Press Play to test. " +
                  "Remember: Email/Password must be enabled in the Firebase console.");
    }

    // ----------------------------------------------------------------------
    // Scene objects
    // ----------------------------------------------------------------------

    private static GameObject BuildCanvas()
    {
        GameObject canvasObject = new GameObject("DDA Canvas",
            typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        return canvasObject;
    }

    private static GameObject BuildManagers(out bool created)
    {
        FirebaseBootstrap existing = Object.FindFirstObjectByType<FirebaseBootstrap>();

        GameObject managers = existing != null
            ? existing.gameObject
            : new GameObject("[DDA Firebase]");

        created = existing == null;

        if (managers.GetComponent<FirebaseBootstrap>() == null)
            managers.AddComponent<FirebaseBootstrap>();

        if (managers.GetComponent<FirebaseAuthManager>() == null)
            managers.AddComponent<FirebaseAuthManager>();

        if (managers.GetComponent<FirebaseDatabaseManager>() == null)
            managers.AddComponent<FirebaseDatabaseManager>();

        return managers;
    }

    private static RectTransform BuildLoginPanel(
        Transform parent,
        out TMP_InputField emailField,
        out TMP_InputField passwordField,
        out Button signInButton,
        out Button signUpButton,
        out Button forgotPasswordButton,
        out TMP_Text statusText)
    {
        RectTransform panel = NewRect("Login Panel", parent);
        Stretch(panel);

        Image background = panel.gameObject.AddComponent<Image>();
        background.color = BackgroundColor;

        RectTransform card = NewRect("Card", panel);
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = new Vector2(880f, 0f);

        Image cardImage = card.gameObject.AddComponent<Image>();
        cardImage.sprite = _uiSprite;
        cardImage.type = Image.Type.Sliced;
        cardImage.color = CardColor;

        VerticalLayoutGroup layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(56, 56, 56, 56);
        layout.spacing = 20;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = card.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TextMeshProUGUI title = NewText("Title", card, "EVERGREEN", 62f, TextColor, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 12f;

        TextMeshProUGUI subtitle = NewText("Subtitle", card,
            "Sign in to save your progress to Firebase", 28f, MutedColor, TextAlignmentOptions.Center);
        subtitle.margin = new Vector4(0f, 0f, 0f, 12f);

        emailField = NewInput("Email Field", card, "Email address", TMP_InputField.ContentType.EmailAddress);
        passwordField = NewInput("Password Field", card, "Password (6+ characters)", TMP_InputField.ContentType.Password);

        signInButton = NewButton("Sign In Button", card, "SIGN IN", AccentColor, new Color32(0x08, 0x14, 0x0E, 0xFF));
        signUpButton = NewButton("Sign Up Button", card, "CREATE ACCOUNT", SecondaryColor, TextColor);

        forgotPasswordButton = NewButton("Forgot Password Button", card, "Forgot password?",
            new Color(0f, 0f, 0f, 0f), MutedColor);
        forgotPasswordButton.GetComponent<LayoutElement>().preferredHeight = 56f;
        forgotPasswordButton.GetComponent<LayoutElement>().minHeight = 56f;

        statusText = NewText("Status Text", card, string.Empty, 26f, MutedColor, TextAlignmentOptions.Center);
        LayoutElement statusLayout = statusText.gameObject.AddComponent<LayoutElement>();
        statusLayout.minHeight = 86f;
        statusText.textWrappingMode = TextWrappingModes.Normal;

        TextMeshProUGUI footer = NewText("Footer", card,
            "DDA \u00B7 Firebase Authentication + Realtime Database", 20f, MutedColor, TextAlignmentOptions.Center);

        return panel;
    }

    private static RectTransform BuildHud(
        Transform parent,
        out TMP_Text userText,
        out TMP_Text scoreText,
        out Button signOutButton,
        out Button demoScoreButton)
    {
        RectTransform hud = NewRect("HUD Panel", parent);
        hud.anchorMin = new Vector2(0f, 1f);
        hud.anchorMax = new Vector2(1f, 1f);
        hud.pivot = new Vector2(0.5f, 1f);
        hud.anchoredPosition = new Vector2(0f, -32f);
        hud.sizeDelta = new Vector2(-64f, 300f);

        Image background = hud.gameObject.AddComponent<Image>();
        background.sprite = _uiSprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(CardColor.r, CardColor.g, CardColor.b, 0.92f);

        userText = NewText("User Text", hud, "Signed in as -", 24f, MutedColor, TextAlignmentOptions.Left);
        Place(userText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -20f), new Vector2(760f, 40f));

        scoreText = NewText("Score Text", hud, "Score 0   |   Scanned 0", 46f, TextColor, TextAlignmentOptions.Left);
        scoreText.fontStyle = FontStyles.Bold;
        Place(scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(28f, -74f), new Vector2(760f, 62f));

        demoScoreButton = NewButton("Demo Score Button", hud, "DEMO +1 POINT", SecondaryColor, TextColor);
        Place(demoScoreButton.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(28f, 24f), new Vector2(380f, 84f));

        signOutButton = NewButton("Sign Out Button", hud, "SIGN OUT", new Color32(0x3A, 0x24, 0x26, 0xFF), TextColor);
        Place(signOutButton.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-28f, 24f), new Vector2(240f, 84f));

        return hud;
    }

    // ----------------------------------------------------------------------
    // Builders
    // ----------------------------------------------------------------------

    private static TMP_InputField NewInput(string name, Transform parent, string placeholderText,
        TMP_InputField.ContentType contentType)
    {
        GameObject fieldObject = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        fieldObject.transform.SetParent(parent, false);

        LayoutElement layout = fieldObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 112f;
        layout.minHeight = 112f;

        Image image = fieldObject.GetComponent<Image>();
        image.sprite = _inputSprite;
        image.type = Image.Type.Sliced;
        image.color = InputColor;

        TMP_InputField input = fieldObject.GetComponent<TMP_InputField>();
        input.targetGraphic = image;

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(fieldObject.transform, false);
        RectTransform textAreaRect = (RectTransform)textArea.transform;
        textAreaRect.anchorMin = Vector2.zero;
        textAreaRect.anchorMax = Vector2.one;
        textAreaRect.offsetMin = new Vector2(24f, 8f);
        textAreaRect.offsetMax = new Vector2(-24f, -8f);

        TextMeshProUGUI text = NewText("Text", textArea.transform, string.Empty, 34f, TextColor,
            TextAlignmentOptions.MidlineLeft);

        TextMeshProUGUI placeholder = NewText("Placeholder", textArea.transform, placeholderText, 34f, MutedColor,
            TextAlignmentOptions.MidlineLeft);
        placeholder.fontStyle = FontStyles.Italic;

        input.textViewport = textAreaRect;
        input.textComponent = text;
        input.placeholder = placeholder;
        input.pointSize = 34f;
        input.lineType = TMP_InputField.LineType.SingleLine;
        input.contentType = contentType;
        input.customCaretColor = true;
        input.caretColor = AccentColor;
        input.selectionColor = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.35f);

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font != null)
        {
            input.fontAsset = font;
            text.font = font;
            placeholder.font = font;
        }

        return input;
    }

    private static Button NewButton(string name, Transform parent, string label, Color background, Color labelColor)
    {
        GameObject buttonObject = new GameObject(name,
            typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        LayoutElement layout = buttonObject.AddComponent<LayoutElement>();
        layout.preferredHeight = 112f;
        layout.minHeight = 112f;

        Image image = buttonObject.GetComponent<Image>();
        image.sprite = _uiSprite;
        image.type = Image.Type.Sliced;
        image.color = background;

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
        colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TextMeshProUGUI labelText = NewText("Label", buttonObject.transform, label, 34f, labelColor,
            TextAlignmentOptions.Center);
        labelText.fontStyle = FontStyles.Bold;
        Stretch(labelText.rectTransform, 16f, 16f, 0f, 0f);

        return button;
    }

    private static TextMeshProUGUI NewText(string name, Transform parent, string content, float size,
        Color color, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        Stretch((RectTransform)textObject.transform);

        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;

        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font != null) text.font = font;

        return text;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject rectObject = new GameObject(name, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return (RectTransform)rectObject.transform;
    }

    private static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetReference(SerializedObject serialized, string fieldName, Object value)
    {
        SerializedProperty property = serialized.FindProperty(fieldName);
        if (property == null)
        {
            Debug.LogError("[DDA] Missing serialized field: " + fieldName);
            return;
        }

        property.objectReferenceValue = value;
    }
}
#endif
