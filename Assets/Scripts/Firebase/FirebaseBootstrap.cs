using System;
using Firebase;
using Firebase.Extensions;
using UnityEngine;

namespace Evergreen.DDA
{
    /// <summary>
    /// Starts the Firebase SDK once, before Auth or Database is touched.
    /// Every other Firebase script waits for <see cref="IsReady"/>.
    ///
    /// Why this exists: if Firebase is initialised with a missing or invalid
    /// google-services.json, every later call fails with a useless null reference.
    /// This turns that into a readable message on screen instead.
    /// </summary>
    [DisallowMultipleComponent]
    public class FirebaseBootstrap : MonoBehaviour
    {
        public enum State { NotStarted, Initialising, Ready, Failed }

        public static FirebaseBootstrap Instance { get; private set; }

        public State CurrentState { get; private set; } = State.NotStarted;
        public string StatusMessage { get; private set; } = "Not connected";
        public bool IsReady => CurrentState == State.Ready;

        /// <summary>Raised whenever CurrentState or StatusMessage changes.</summary>
        public event Action StateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            Initialise();
        }

        public void Initialise()
        {
            if (CurrentState == State.Initialising || CurrentState == State.Ready)
                return;

            SetState(State.Initialising, "Connecting to Firebase...");

            FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled)
                {
                    SetState(State.Failed, "Firebase start-up was cancelled.");
                    return;
                }

                if (task.IsFaulted)
                {
                    Debug.LogError("[DDA] Firebase dependency check failed: " + task.Exception);
                    SetState(State.Failed, "Could not reach Firebase. Check your internet connection.");
                    return;
                }

                DependencyStatus status = task.Result;
                if (status == DependencyStatus.Available)
                {
                    SetState(State.Ready, "Connected");
                    Debug.Log("[DDA] Firebase ready.");
                }
                else
                {
                    // Log the raw enum for debugging, show a friendly line to the player.
                    Debug.LogError("[DDA] Firebase dependencies unavailable: " + status);
                    SetState(State.Failed, DescribeDependencyProblem(status));
                }
            });
        }

        private static string DescribeDependencyProblem(DependencyStatus status)
        {
            string name = status.ToString();

            if (name.Contains("MissingAppId") || name == "Invalid")
                return "Firebase config is invalid. Assets/google-services.json is missing or wrong.";

            if (name.Contains("PlayServices") || name.Contains("Update"))
                return "Google Play Services needs an update on this device.";

            if (name.Contains("Emulator"))
                return "Firebase cannot run on this emulator. Use a real device.";

            if (name.Contains("Network"))
                return "No internet connection. Check your network and try again.";

            if (name.Contains("Disabled") || name.Contains("Permissions"))
                return "Firebase is disabled or missing permissions on this device.";

            return "Firebase is unavailable (" + status + ").";
        }

        private void SetState(State state, string message)
        {
            CurrentState = state;
            StatusMessage = message;
            Debug.Log("[DDA] Firebase state: " + state + " - " + message);
            StateChanged?.Invoke();
        }
    }
}
