using System;

namespace Evergreen.DDA
{
    /// <summary>
    /// users/{uid}/profile
    /// Written once when an account is created, then touched on every sign-in.
    /// Plain fields only, because JsonUtility cannot serialise dictionaries.
    /// </summary>
    [Serializable]
    public class PlayerProfile
    {
        public string displayName;
        public string email;
        public long createdAt;
        public long lastLogin;
    }

    /// <summary>
    /// users/{uid}/progress
    /// The single object the game updates and the HUD listens to.
    /// Counters live here so the admin dashboard can show progress at a glance.
    /// </summary>
    [Serializable]
    public class PlayerProgress
    {
        public int score;
        public int scannedCount;
        public int collectedCount;
        public bool completed;
        public long updatedAt;

        public PlayerProgress()
        {
        }

        public PlayerProgress(int score, int scannedCount, int collectedCount, bool completed, long updatedAt)
        {
            this.score = score;
            this.scannedCount = scannedCount;
            this.collectedCount = collectedCount;
            this.completed = completed;
            this.updatedAt = updatedAt;
        }
    }

    public static class DdaTime
    {
        /// <summary>Unix seconds, so the database stays readable and sortable.</summary>
        public static long NowUnix()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
