using RacingGame.Model;

namespace RacingGame.Controller;

// Event data for the controller's public events.
public sealed class GameStateChangedEventArgs : EventArgs
{
    public GameStateChangedEventArgs(GameState previous, GameState current, RaceSnapshot? snapshot)
    {
        Previous = previous;
        Current = current;
        Snapshot = snapshot;
    }

    public GameState Previous { get; }

    public GameState Current { get; }

    public RaceSnapshot? Snapshot { get; }
}

public sealed class RaceFrameEventArgs : EventArgs
{
    public RaceFrameEventArgs(RaceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Snapshot = snapshot;
    }

    public RaceSnapshot Snapshot { get; }
}

public sealed class LapCompletedEventArgs : EventArgs
{
    public LapCompletedEventArgs(int lapNumber, int totalLaps, double lapSeconds, double totalSeconds)
    {
        LapNumber = lapNumber;
        TotalLaps = totalLaps;
        LapSeconds = lapSeconds;
        TotalSeconds = totalSeconds;
    }

    public int LapNumber { get; }

    public int TotalLaps { get; }

    public double LapSeconds { get; }

    public double TotalSeconds { get; }

    public bool IsFinalLap
    {
        get { return LapNumber >= TotalLaps; }
    }
}

public sealed class WallHitEventArgs : EventArgs
{
    public WallHitEventArgs(double x, double y, bool restartRequired)
    {
        X = x;
        Y = y;
        RestartRequired = restartRequired;
    }

    public double X { get; }

    public double Y { get; }

    // True when the hit ended the attempt; the state is now Crashed.
    public bool RestartRequired { get; }
}

public enum ErrorSeverity
{
    Warning,

    Error,
}

public sealed class ControllerErrorEventArgs : EventArgs
{
    public ControllerErrorEventArgs(ErrorSeverity severity, string message, string? sourceFile = null)
    {
        ArgumentNullException.ThrowIfNull(message);
        Severity = severity;
        Message = message;
        SourceFile = sourceFile;
    }

    public ErrorSeverity Severity { get; }

    public string Message { get; }

    public string? SourceFile { get; }
}
