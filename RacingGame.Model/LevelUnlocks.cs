namespace RacingGame.Model;

/// <summary>
/// Which levels the player can pick. Levels with no valid track are skipped over so a broken
/// file never blocks the levels after it.
/// </summary>
public static class LevelUnlocks
{
    /// <summary>
    /// Works out the lock state of every level.
    /// </summary>
    /// <param name="highestEarnedLevel">From <see cref="PlayerProgress.HighestEarnedLevel"/> (1-based).</param>
    /// <param name="available">Per level (index 0 = level 1): true if its track loaded.</param>
    /// <returns>Per level: true if unlocked.</returns>
    public static bool[] Compute(int highestEarnedLevel, IReadOnlyList<bool> available)
    {
        ArgumentNullException.ThrowIfNull(available);

        var unlocked = new bool[available.Count];
        for (int index = 0; index < unlocked.Length; index++)
        {
            unlocked[index] = index < highestEarnedLevel;
        }

        // From the highest earned level, unlock forward through unavailable levels until
        // one that can actually be played.
        for (int index = highestEarnedLevel - 1; index >= 0 && index < unlocked.Length; index++)
        {
            unlocked[index] = true;
            if (available[index])
            {
                break;
            }
        }

        return unlocked;
    }

    /// <summary>
    /// The level that must be finished to unlock <paramref name="levelNumber"/>: the nearest
    /// earlier level that can be played.
    /// </summary>
    public static int LevelToFinishFirst(int levelNumber, IReadOnlyList<bool> available)
    {
        ArgumentNullException.ThrowIfNull(available);

        for (int index = levelNumber - 2; index >= 0; index--)
        {
            if (index < available.Count && available[index])
            {
                return index + 1;
            }
        }

        return levelNumber - 1;
    }
}
