using System;

namespace Evergreen.DDA
{
    [Serializable]
    public class PlayerProfile
    {
        public string displayName;
        public string email;
        public long createdAt;
        public long lastLogin;
    }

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
        public static long NowUnix()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }
    }
}
