using System;
using System.Collections.Generic;
using Firebase.Database;
using Firebase.Extensions;
using UnityEngine;

namespace Evergreen.DDA
{
    /// <summary>
    /// All Realtime Database access goes through here.
    ///
    /// Data structure (see the DDA readme):
    ///   users/{uid}/profile    displayName, email, createdAt, lastLogin
    ///   users/{uid}/progress   score, scannedCount, collectedCount, completed, updatedAt
    ///   users/{uid}/scanned/{targetId}    true   (set by AR image tracking)
    ///   users/{uid}/collected/{itemId}    true
    ///
    /// Every path is built from the signed-in uid, so one player physically
    /// cannot write into another player's node. That matches the security rules
    /// in the readme.
    /// </summary>
    [DisallowMultipleComponent]
    public class FirebaseDatabaseManager : MonoBehaviour
    {
        public static FirebaseDatabaseManager Instance { get; private set; }

        private DatabaseReference userRef;
        private EventHandler<ValueChangedEventArgs> progressHandler;
        private readonly HashSet<string> scannedThisSession = new HashSet<string>();

        public string CurrentUserId { get; private set; }
        public bool IsBound => userRef != null;
        public PlayerProgress Latest { get; private set; }

        public event Action<PlayerProgress> ProgressChanged;
        public event Action<string> DatabaseError;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        /// <summary>Points all reads and writes at one user's node.</summary>
        public void BindUser(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                ReportError("Cannot load player data: no signed-in user.");
                return;
            }

            Unbind();

            DatabaseReference root = FirebaseDatabase.DefaultInstance.RootReference;
            CurrentUserId = userId;
            userRef = root.Child("users").Child(userId);

            // Keep a local copy so a dropped connection does not empty the HUD.
            userRef.KeepSynced(true);

            Debug.Log("[DDA] Database bound to users/" + userId);
        }

        public void Unbind()
        {
            if (userRef != null && progressHandler != null)
                userRef.Child("progress").ValueChanged -= progressHandler;

            progressHandler = null;
            userRef = null;
            CurrentUserId = null;
            Latest = null;
            scannedThisSession.Clear();
        }

        /// <summary>
        /// Creates users/{uid}/profile and progress on first sign-in,
        /// and stamps lastLogin on every later sign-in.
        /// </summary>
        public void EnsureProfile(string email)
        {
            if (!IsBound)
            {
                ReportError("Cannot save profile: not signed in.");
                return;
            }

            DatabaseReference profileRef = userRef.Child("profile");

            profileRef.GetValueAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsCanceled)
                    return;

                if (task.IsFaulted)
                {
                    Debug.LogError("[DDA] Reading profile failed: " + task.Exception);
                    ReportError("Could not load your profile. Check your connection.");
                    return;
                }

                long now = DdaTime.NowUnix();

                if (task.Result.Exists)
                {
                    profileRef.Child("lastLogin").SetValueAsync(now)
                        .ContinueWithOnMainThread(WriteGuard("lastLogin"));
                    ListenToProgress();
                    return;
                }

                PlayerProfile profile = new PlayerProfile
                {
                    displayName = DisplayNameFrom(email),
                    email = email,
                    createdAt = now,
                    lastLogin = now
                };

                profileRef.SetRawJsonValueAsync(JsonUtility.ToJson(profile))
                    .ContinueWithOnMainThread(WriteGuard("profile"));

                PlayerProgress start = new PlayerProgress(0, 0, 0, false, now);
                userRef.Child("progress").SetRawJsonValueAsync(JsonUtility.ToJson(start))
                    .ContinueWithOnMainThread(WriteGuard("progress"));

                Debug.Log("[DDA] Created database record for " + email);
                ListenToProgress();
            });
        }

        /// <summary>Live listener: updates the HUD whenever the database changes.</summary>
        public void ListenToProgress()
        {
            if (!IsBound) return;

            DatabaseReference progressRef = userRef.Child("progress");

            if (progressHandler == null)
            {
                progressHandler = (sender, args) =>
                {
                    DataSnapshot snapshot = args.Snapshot;
                    if (snapshot == null || !snapshot.Exists) return;

                    PlayerProgress progress = Parse(snapshot);
                    if (progress == null) return;

                    Latest = progress;
                    ProgressChanged?.Invoke(progress);
                };
            }

            // Remove first so calling twice never double-subscribes.
            progressRef.ValueChanged -= progressHandler;
            progressRef.ValueChanged += progressHandler;

            progressRef.GetValueAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    ReportError("Could not read your progress.");
                    return;
                }

                if (task.Result.Exists)
                {
                    PlayerProgress progress = Parse(task.Result);
                    Latest = progress;
                    ProgressChanged?.Invoke(progress);
                }
                else
                {
                    // Record exists but progress is missing (e.g. deleted from
                    // the dashboard). Recreate it so the app keeps working.
                    SaveProgress(new PlayerProgress(0, 0, 0, false, DdaTime.NowUnix()));
                }
            });
        }

        /// <summary>Adds to the score and writes the whole progress node.</summary>
        public void AddScore(int amount)
        {
            if (!IsBound)
            {
                ReportError("Cannot save score: not signed in.");
                return;
            }

            PlayerProgress progress = Latest != null
                ? Latest
                : new PlayerProgress(0, 0, 0, false, DdaTime.NowUnix());

            progress.score += amount;
            progress.updatedAt = DdaTime.NowUnix();
            Latest = progress;

            // Update the UI first so the button feels instant, then persist.
            ProgressChanged?.Invoke(progress);
            SaveProgress(progress);
        }

        /// <summary>Called by AR image tracking when a target is recognised.</summary>
        public void MarkScanned(string targetId)
        {
            if (!IsBound || string.IsNullOrEmpty(targetId)) return;

            bool isNew = scannedThisSession.Add(targetId);

            userRef.Child("scanned").Child(targetId).SetValueAsync(true)
                .ContinueWithOnMainThread(WriteGuard("scanned/" + targetId));

            if (!isNew) return;

            PlayerProgress progress = Latest != null
                ? Latest
                : new PlayerProgress(0, 0, 0, false, DdaTime.NowUnix());

            progress.scannedCount += 1;
            progress.updatedAt = DdaTime.NowUnix();
            Latest = progress;

            ProgressChanged?.Invoke(progress);
            SaveProgress(progress);
        }

        public void MarkCompleted()
        {
            if (!IsBound) return;

            PlayerProgress progress = Latest != null
                ? Latest
                : new PlayerProgress(0, 0, 0, false, DdaTime.NowUnix());

            progress.completed = true;
            progress.updatedAt = DdaTime.NowUnix();
            Latest = progress;

            ProgressChanged?.Invoke(progress);
            SaveProgress(progress);
        }

        private void SaveProgress(PlayerProgress progress)
        {
            if (!IsBound || progress == null) return;

            userRef.Child("progress").SetRawJsonValueAsync(JsonUtility.ToJson(progress))
                .ContinueWithOnMainThread(WriteGuard("progress"));
        }

        private Action<System.Threading.Tasks.Task> WriteGuard(string path)
        {
            return task =>
            {
                if (task.IsFaulted)
                {
                    Debug.LogError("[DDA] Write to " + path + " failed: " + task.Exception);
                    ReportError("Could not save to the database. Your progress is kept locally for now.");
                }
            };
        }

        private static PlayerProgress Parse(DataSnapshot snapshot)
        {
            string json = snapshot.GetRawJsonValue();
            if (string.IsNullOrEmpty(json)) return null;

            try
            {
                return JsonUtility.FromJson<PlayerProgress>(json);
            }
            catch (Exception e)
            {
                Debug.LogError("[DDA] Progress data is malformed: " + e.Message);
                return null;
            }
        }

        private static string DisplayNameFrom(string email)
        {
            if (string.IsNullOrEmpty(email)) return "Player";
            int at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }

        private void ReportError(string message)
        {
            Debug.LogWarning("[DDA] " + message);
            DatabaseError?.Invoke(message);
        }
    }
}
