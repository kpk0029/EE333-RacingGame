namespace RacingGame.Model;

/// <summary>
/// What the player has achieved: highest level earned and best times. Plain data plus the
/// rules for updating it. No file access (the controller side saves and loads it).
/// </summary>
public sealed class PlayerProgress
{
    private readonly Dictionary<int, double> _bestTimes = new();

    /// <param name="levelCount">Number of levels.</param>
    /// <param name="highestEarnedLevel">Highest level the player has earned, 1 for a new player.</param>
    /// <param name="bestTimes">Best time in seconds by level number, or null.</param>
    public PlayerProgress(
        int levelCount,
        int highestEarnedLevel = 1,
        IEnumerable<KeyValuePair<int, double>>? bestTimes = null)
    {
        if (levelCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(levelCount), levelCount, "There must be at least one level.");
        }

        if (highestEarnedLevel < 1 || highestEarnedLevel > levelCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(highestEarnedLevel), highestEarnedLevel, $"Must be from 1 to {levelCount}.");
        }

        LevelCount = levelCount;
        HighestEarnedLevel = highestEarnedLevel;

        if (bestTimes is not null)
        {
            foreach ((int level, double seconds) in bestTimes)
            {
                CheckLevel(level);
                CheckTime(seconds);
                _bestTimes[level] = seconds;
            }
        }
    }

    public int LevelCount { get; }

    /// <summary>Highest level earned (1-based). Skips past unavailable levels are not counted here.</summary>
    public int HighestEarnedLevel { get; private set; }

    /// <summary>Best times by level number.</summary>
    public IReadOnlyDictionary<int, double> BestTimes => _bestTimes;

    /// <summary>Best time for a level, or null if never finished.</summary>
    public double? BestTimeFor(int levelNumber)
    {
        CheckLevel(levelNumber);
        return _bestTimes.TryGetValue(levelNumber, out double seconds) ? seconds : null;
    }

    /// <summary>
    /// Records a finished race: keeps the time if it is a new best and earns the next level.
    /// </summary>
    /// <returns>True if anything changed (so the caller knows to save).</returns>
    public bool RecordFinish(int levelNumber, double totalSeconds)
    {
        CheckLevel(levelNumber);
        CheckTime(totalSeconds);

        bool changed = false;

        if (!_bestTimes.TryGetValue(levelNumber, out double best) || totalSeconds < best)
        {
            _bestTimes[levelNumber] = totalSeconds;
            changed = true;
        }

        // Finishing a level earns the next one (none after the last).
        int earned = Math.Min(levelNumber + 1, LevelCount);
        if (earned > HighestEarnedLevel)
        {
            HighestEarnedLevel = earned;
            changed = true;
        }

        return changed;
    }

    private void CheckLevel(int levelNumber)
    {
        if (levelNumber < 1 || levelNumber > LevelCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(levelNumber), levelNumber, $"Levels run from 1 to {LevelCount}.");
        }
    }

    private static void CheckTime(double seconds)
    {
        if (!(seconds > 0.0) || double.IsInfinity(seconds))
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A time must be a positive, finite number.");
        }
    }
}
