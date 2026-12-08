namespace RacingGame.Model;

/// <summary>
/// What happened in one <see cref="Race.Step"/>. The controller turns these into events and
/// state changes.
/// </summary>
public readonly record struct RaceStepResult
{
    /// <summary>Nothing happened.</summary>
    public static RaceStepResult None => default;

    /// <summary>The time limit passed this step. The car did not move.</summary>
    public bool TimeExpired { get; init; }

    /// <summary>The car hit a wall this step (it stayed where it was and stopped).</summary>
    public bool WallHit { get; init; }

    /// <summary>True if the wall hit ended the attempt.</summary>
    public bool CrashEndedAttempt { get; init; }

    /// <summary>Car centre at the hit, x. Only meaningful if <see cref="WallHit"/>.</summary>
    public double HitX { get; init; }

    /// <summary>Car centre at the hit, y. Only meaningful if <see cref="WallHit"/>.</summary>
    public double HitY { get; init; }

    /// <summary>A lap was completed this step.</summary>
    public bool LapCompleted { get; init; }

    /// <summary>The lap just completed (1-based). Only meaningful if <see cref="LapCompleted"/>.</summary>
    public int LapNumber { get; init; }

    /// <summary>Time for that lap in seconds.</summary>
    public double LapSeconds { get; init; }

    /// <summary>Total race time at the end of that lap in seconds.</summary>
    public double TotalSeconds { get; init; }

    /// <summary>The lap completed was the last one.</summary>
    public bool RaceFinished { get; init; }
}
