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

    /// <summary>
    /// How many plants the player can collect. Keep this in sync with the
    /// plant log (Pothos + Xanadu); change it here if more plants are added.
    /// </summary>
    public static class GardenGoal
    {
        public const int TotalPlants = 2;
    }

    [Serializable]
    public class PlayerProgress
    {
        public int scannedCount;
        public int collectedCount;
        public bool completed;
        public long updatedAt;

        public PlayerProgress()
        {
        }

        public PlayerProgress(int scannedCount, int collectedCount, bool completed, long updatedAt)
        {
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
