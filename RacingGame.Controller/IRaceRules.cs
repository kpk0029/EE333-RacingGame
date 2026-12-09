using RacingGame.Model;

namespace RacingGame.Controller;

// Race rules for one attempt: the controller steps them and acts on each report.
internal interface IRaceRules
{
    CarState Car { get; }

    double ElapsedSeconds { get; }

    int CurrentLap { get; }

    RaceStepResult Step(CarControls controls);
}
