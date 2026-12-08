using RacingGame.Controller.Input;

namespace RacingGame.Controller;

/// <summary>
/// State for one attempt at a level: countdown, input and the race rules that hold the car,
/// the clock and the laps.
/// </summary>
/// <remarks>
/// Recreated on every start/restart so nothing leaks between attempts.
/// </remarks>
internal sealed class RaceAttempt
{
    /// <param name="level">Level being played.</param>
    /// <param name="countdownSteps">Countdown length in steps (0 = none).</param>
    /// <param name="rules">Fresh race rules for this attempt, with the car on the start line.</param>
    public RaceAttempt(LevelSlot level, long countdownSteps, IRaceRules rules)
    {
        Level = level;
        BestTimeAtStart = level.BestTimeSeconds;
        CountdownStepsLeft = countdownSteps;
        Rules = rules;
    }

    public LevelSlot Level { get; }

    /// <summary>Best time when this attempt started.</summary>
    public double? BestTimeAtStart { get; }

    /// <summary>Car, race clock and laps. Only stepped while Racing.</summary>
    public IRaceRules Rules { get; }

    public long CountdownStepsLeft { get; set; }

    /// <summary>
    /// Race steps since the rules last reported a wall hit, or null if they never have.
    /// The view is told when a contact with a wall begins, not on every step of it.
    /// </summary>
    public long? StepsSinceWallHit { get; set; }

    /// <summary>Input from the last step (steering smoothed).</summary>
    public ControlInput Input { get; set; } = ControlInput.None;

    public SteeringRamp Steering { get; } = new SteeringRamp();
}
