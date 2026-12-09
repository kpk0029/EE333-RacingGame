using RacingGame.Controller.Input;

namespace RacingGame.Controller;

// State for one attempt: countdown, input, and rules holding car, clock and laps.
internal sealed class RaceAttempt
{
    public RaceAttempt(LevelSlot level, long countdownSteps, IRaceRules rules)
    {
        Level = level;
        BestTimeAtStart = level.BestTimeSeconds;
        CountdownStepsLeft = countdownSteps;
        Rules = rules;
    }

    public LevelSlot Level { get; }

    public double? BestTimeAtStart { get; }

    public IRaceRules Rules { get; }

    public long CountdownStepsLeft { get; set; }

    // Steps since the rules last reported a wall hit; null if none yet.
    public long? StepsSinceWallHit { get; set; }

    // Input from the last step, with steering smoothed.
    public ControlInput Input { get; set; } = ControlInput.None;

    public SteeringRamp Steering { get; } = new SteeringRamp();
}
