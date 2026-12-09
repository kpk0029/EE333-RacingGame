using RacingGame.Controller.Input;
using RacingGame.Controller.Tracks;
using RacingGame.Model;

namespace RacingGame.Controller;

// Read-only data for drawing one frame. Units: pixels (y down), px/s, seconds, radians.
public sealed record RaceSnapshot
{
    public required GameState State { get; init; }

    public required int LevelNumber { get; init; }

    // This level's track. Every snapshot of a level carries the same one.
    public required TrackDefinition Track { get; init; }

    public double CarX { get; init; }

    public double CarY { get; init; }

    public double CarHeadingRadians { get; init; }

    public double CarSpeed { get; init; }

    // Input from the last step, with steering smoothed.
    public ControlInput Input { get; init; }

    public double ElapsedSeconds { get; init; }

    public required double TimeLimitSeconds { get; init; }

    public double CountdownSecondsRemaining { get; init; }

    public required int CurrentLap { get; init; }

    public required int TotalLaps { get; init; }

    // Best time at the attempt start, or null. A faster finish is a new record.
    public double? BestTimeSeconds { get; init; }

    public double CarHeadingDegrees
    {
        get { return CarHeadingRadians * (180.0 / Math.PI); }
    }

    public double RemainingSeconds
    {
        get { return Math.Max(0.0, TimeLimitSeconds - ElapsedSeconds); }
    }
}
