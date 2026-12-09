namespace RacingGame.Controller;

// Menu entry for one level.
public sealed record LevelInfo(int Number, string Name, bool IsUnlocked, double? BestTimeSeconds)
{
    public bool IsAvailable { get; init; } = true;

    public string? UnavailableReason { get; init; }
}
