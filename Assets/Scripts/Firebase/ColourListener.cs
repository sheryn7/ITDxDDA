using Firebase.Database;
using UnityEngine;
using UnityEngine.UI;
 
namespace Evergreen.DDA
{
    // Attach this to the "Sign Out Button" object (the one with the red Image and the Button).
    // It reads content/greenhouse/signOutColor from Firebase (set on the web dashboard)
    // and colours the button with it. It updates live whenever the admin picks a new colour.
    [RequireComponent(typeof(Image))]
    public class SignOutColourListener : MonoBehaviour
    {
        private const string ColourPath = "content/greenhouse/signOutColor";
 
        [Tooltip("The button's text. Leave empty to find it automatically (the Label child).")]
        [SerializeField] private Graphic label;
 
        [SerializeField] private Color darkLabel = new Color32(0x2B, 0x35, 0x27, 0xFF);
        [SerializeField] private Color lightLabel = Color.white;
 
        private Image buttonImage;
        private DatabaseReference colourRef;
 
        private void Awake()
        {
            buttonImage = GetComponent<Image>();
 
            // Find the text on the button if it was not assigned
            if (label == null)
            {
                foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
                {
                    if (graphic != buttonImage)
                    {
                        label = graphic;
                        break;
                    }
                }
            }
        }
 
        // Subscribe when the button becomes visible (for example when the screen opens)
        private void OnEnable()
        {
            try
            {
                colourRef = FirebaseDatabase.DefaultInstance.GetReference(ColourPath);
                colourRef.ValueChanged += OnColourChanged;
            }
            catch (System.Exception error)
            {
                // Firebase is not ready yet. The button simply keeps its normal colour.
                Debug.LogWarning("[DDA] Sign out colour listener could not start: " + error.Message, this);
            }
        }
 
        // Unsubscribe when the button is hidden, so listeners do not pile up
        private void OnDisable()
        {
            if (colourRef != null)
            {
                colourRef.ValueChanged -= OnColourChanged;
                colourRef = null;
            }
        }
 
        private void OnColourChanged(object sender, ValueChangedEventArgs args)
        {
            if (args.DatabaseError != null)
            {
                Debug.LogWarning("[DDA] Sign out colour read failed: " + args.DatabaseError.Message, this);
                return;
            }
 
            // No colour saved yet: keep the colour set in the editor
            if (args.Snapshot == null || !args.Snapshot.Exists) return;
 
            string hex = args.Snapshot.Value as string;
            if (string.IsNullOrEmpty(hex) || !ColorUtility.TryParseHtmlString(hex, out Color colour))
            {
                Debug.LogWarning("[DDA] Ignoring invalid sign out colour: " + hex, this);
                return;
            }
 
            colour.a = buttonImage.color.a; // keep the button's current transparency
            buttonImage.color = colour;
 
            // Dark text on light colours and white text on dark ones, so it stays readable.
            // The web dashboard preview uses the same rule.
            if (label != null)
            {
                float brightness = 0.299f * colour.r + 0.587f * colour.g + 0.114f * colour.b;
                Color text = brightness > 0.6f ? darkLabel : lightLabel;
                text.a = label.color.a;
                label.color = text;
            }
 
            Debug.Log("[DDA] Sign out colour received: " + hex);
        }
    }
}
 
