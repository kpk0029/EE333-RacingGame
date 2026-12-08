using RacingGame.Model;

namespace RacingGame.Controller;

/// <summary>
/// The race rules for one attempt, as the controller uses them: it asks for one step at a
/// time and acts on what the step reports.
/// </summary>
/// <remarks>
/// The game's rules are the model's <see cref="Race"/>, wrapped by <see cref="ModelRaceRules"/>.
/// The controller tests plug in scripted rules through
/// <see cref="GameController.RaceRulesFactory"/>.
/// </remarks>
internal interface IRaceRules
{
    /// <summary>The car right now.</summary>
    CarState Car { get; }

    /// <summary>Race time so far. Only moves when <see cref="Step"/> is called.</summary>
    double ElapsedSeconds { get; }

    /// <summary>The lap being driven, from 1 to the track's lap count.</summary>
    int CurrentLap { get; }

    /// <summary>Runs one fixed step and says what happened in it.</summary>
    RaceStepResult Step(CarControls controls);
}
