namespace RacingGame.Controller.Persistence;

// Result of trying to load progress.
public enum ProgressLoadOutcome
{
    NoFile,

    Loaded,

    Reset,

    Unreadable,
}

public sealed record ProgressLoadResult(SavedProgress Progress, ProgressLoadOutcome Outcome)
{
    public string? Problem { get; init; }

    public string? BackupFileName { get; init; }
}
