using RacingGame.Model;

namespace RacingGame.Controller;

/// <summary>The model's <see cref="Race"/> behind <see cref="IRaceRules"/>.</summary>
internal sealed class ModelRaceRules : IRaceRules
{
    private readonly Race _race;

    public ModelRaceRules(Race race)
    {
        ArgumentNullException.ThrowIfNull(race);
        _race = race;
    }

    public CarState Car
    {
        get { return _race.Car.State; }
    }

    public double ElapsedSeconds
    {
        get { return _race.ElapsedSeconds; }
    }

    public int CurrentLap
    {
        get { return _race.CurrentLap; }
    }

    public RaceStepResult Step(CarControls controls)
    {
        return _race.Step(controls);
    }
}
