using System;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine;

namespace Evergreen.DDA
{
    [DisallowMultipleComponent]


    public class FirebaseAuthManager : MonoBehaviour
    {
        public static FirebaseAuthManager Instance { get; private set; }
        private FirebaseAuth auth;
        private bool initialised;
        private string lastNotifiedUserId;
        private bool busy;

        public FirebaseUser CurrentUser => initialised ? auth.CurrentUser : null;
        public bool IsSignedIn => CurrentUser != null;
        public string UserId => CurrentUser != null ? CurrentUser.UserId : string.Empty;
        public string Email => CurrentUser != null ? CurrentUser.Email : string.Empty;

        public event Action<FirebaseUser> SignedIn;
        public event Action SignedOut;
        public event Action<string> Failed;
        public event Action<string> Info;
        public event Action<bool> BusyChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            EnsureInitialised();
        }

        public void EnsureInitialised()
        {
            if (initialised) return;

            FirebaseBootstrap bootstrap = FirebaseBootstrap.Instance;
            if (bootstrap == null) return;

            if (bootstrap.IsReady)
            {
                InitNow();
                return;
            }

            bootstrap.StateChanged += RetryWhenReady;
        }

        private void RetryWhenReady()
        {
            FirebaseBootstrap bootstrap = FirebaseBootstrap.Instance;

            if (bootstrap == null || !bootstrap.IsReady)
            {
                if (bootstrap != null && bootstrap.CurrentState == FirebaseBootstrap.State.Failed)
                    Failed?.Invoke(bootstrap.StatusMessage);
                return;
            }

            bootstrap.StateChanged -= RetryWhenReady;
            InitNow();
        }

        private void InitNow()
        {
            if (initialised) return;

            auth = FirebaseAuth.DefaultInstance;
            if (auth == null)
            {
                Failed?.Invoke("Authentication is unavailable. Please restart the app.");
                return;
            }

            initialised = true;
            auth.StateChanged += OnAuthStateChanged;

            if (auth.CurrentUser != null)
                NotifySignedIn(auth.CurrentUser);
            else
                SignedOut?.Invoke();
        }

        private void OnAuthStateChanged(object sender, EventArgs eventArgs)
        {
            if (!initialised) return;
            FirebaseUser user = auth.CurrentUser;
            if (user != null)
                NotifySignedIn(user);
            else
            {
                lastNotifiedUserId = null;
                SignedOut?.Invoke();
            }
        }

        private void NotifySignedIn(FirebaseUser user)
        {
            if (user == null) return;
            if (user.UserId == lastNotifiedUserId) return;
            lastNotifiedUserId = user.UserId;
            SignedIn?.Invoke(user);
        }

        public void SignUp(string email, string password)
        {
            if (!GuardReady()) return;
            if (!Validate(email, password)) return;

            SetBusy(true);
            auth.CreateUserWithEmailAndPasswordAsync(email, password)
                .ContinueWithOnMainThread(task =>
                {
                    SetBusy(false);

                    if (task.IsCanceled || task.IsFaulted)
                    {
                        Debug.LogWarning("[DDA] Sign up failed: " + task.Exception);
                        Failed?.Invoke(Describe(task.Exception));
                        return;
                    }

                    FirebaseUser user = task.Result.User;
                    string displayName = SuggestDisplayName(email);

                    user.UpdateUserProfileAsync(new UserProfile { DisplayName = displayName })
                        .ContinueWithOnMainThread(profileTask =>
                        {
                            if (profileTask.IsFaulted)
                                Debug.LogWarning("[DDA] Could not set display name: " + profileTask.Exception);

                            NotifySignedIn(user);
                        });
                });
        }

        public void SignIn(string email, string password)
        {
            if (!GuardReady()) return;
            if (!Validate(email, password)) return;

            SetBusy(true);
            auth.SignInWithEmailAndPasswordAsync(email, password)
                .ContinueWithOnMainThread(task =>
                {
                    SetBusy(false);

                    if (task.IsCanceled || task.IsFaulted)
                    {
                        Debug.LogWarning("[DDA] Sign in failed: " + task.Exception);
                        Failed?.Invoke(Describe(task.Exception));
                        return;
                    }

                    NotifySignedIn(task.Result.User);
                });
        }

        public void SignOut()
        {
            if (!initialised)
            {
                SignedOut?.Invoke();
                return;
            }

            auth.SignOut();
            lastNotifiedUserId = null;
        }

        public void SendPasswordReset(string email)
        {
            if (!GuardReady()) return;

            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
            {
                Failed?.Invoke("Enter your email first, then tap Forgot Password.");
                return;
            }

            SetBusy(true);
            auth.SendPasswordResetEmailAsync(email.Trim())
                .ContinueWithOnMainThread(task =>
                {
                    SetBusy(false);

                    if (task.IsCanceled || task.IsFaulted)
                    {
                        Debug.LogWarning("[DDA] Password reset failed: " + task.Exception);
                        Failed?.Invoke(Describe(task.Exception));
                        return;
                    }

                    Info?.Invoke("If that email has an account, a reset link was sent.");
                });
        }


        private bool GuardReady()
        {
            if (initialised) return true;

            Failed?.Invoke("Still connecting to Firebase. Give it a second and try again.");
            EnsureInitialised();
            return false;
        }

        private bool Validate(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                Failed?.Invoke("Please enter your email.");
                return false;
            }

            if (!email.Contains("@") || !email.Contains("."))
            {
                Failed?.Invoke("That email address doesn't look right.");
                return false;
            }

            if (string.IsNullOrEmpty(password))
            {
                Failed?.Invoke("Please enter your password.");
                return false;
            }

            if (password.Length < 6)
            {
                Failed?.Invoke("Passwords need at least 6 characters.");
                return false;
            }

            return true;
        }

        private static string SuggestDisplayName(string email)
        {
            int at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }

        private void SetBusy(bool value)
        {
            busy = value;
            BusyChanged?.Invoke(busy);
        }

        private static string Describe(Exception exception)
        {
            FirebaseException firebaseException =
                exception == null ? null : exception.GetBaseException() as FirebaseException;

            if (firebaseException == null)
                return "Something went wrong. Please try again.";

            string rawMessage = firebaseException.Message ?? string.Empty;
            if (rawMessage.IndexOf("internal error", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Couldn't sign in with those details. New here? Tap CREATE ACCOUNT first.";

            switch ((AuthError)firebaseException.ErrorCode)
            {
                case AuthError.EmailAlreadyInUse:
                    return "That email already has an account. Try signing in instead.";
                case AuthError.InvalidEmail:
                    return "That email address doesn't look right.";
                case AuthError.MissingEmail:
                    return "Please enter your email.";
                case AuthError.MissingPassword:
                    return "Please enter your password.";
                case AuthError.WeakPassword:
                    return "Passwords need at least 6 characters.";
                case AuthError.WrongPassword:
                    return "Incorrect password. Please try again.";
                case AuthError.UserNotFound:
                    return "No account found for that email. Tap CREATE ACCOUNT first.";
                case AuthError.InvalidCredential:
                    return "Email or password is incorrect. If you haven't signed up yet, tap CREATE ACCOUNT.";
                case AuthError.InvalidApiKey:
                    return "Firebase rejected the API key. Check google-services.json.";
                case AuthError.AppNotAuthorized:
                    return "This build isn't authorised in Firebase. Check the package name in Player Settings.";
                case AuthError.UserDisabled:
                    return "This account has been disabled.";
                case AuthError.TooManyRequests:
                    return "Too many attempts. Wait a minute, then try again.";
                case AuthError.NetworkRequestFailed:
                    return "Can't reach Firebase. Check your internet connection.";
                case AuthError.OperationNotAllowed:
                    return "Email sign-in is disabled in the Firebase console.";
                case AuthError.RequiresRecentLogin:
                    return "Please sign in again to continue.";
                default:
                    return "Sign-in failed (code " + firebaseException.ErrorCode + "). Please try again.";
            }
        }
    }
}
