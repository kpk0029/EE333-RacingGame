namespace RacingGame.Model;

/// <summary>
/// The race rules for one attempt: car movement, wall collisions, lap counting and the time
/// limit. Deterministic: same track, settings and inputs always give the same result.
/// </summary>
/// <remarks>
/// The model has no countdown, no pause and no events. The controller only calls
/// <see cref="Step"/> while the game is in the Racing state and acts on the returned
/// <see cref="RaceStepResult"/>. Create a new Race for every start and restart.
/// <para>
/// A lap counts when the car enters a Finish square after touching a Checkpoint square
/// since the last lap (or the start). The car begins on the line, so it has to leave and
/// come back; reversing over the line at the start does nothing.
/// </para>
/// </remarks>
public sealed class Race
{
    private readonly CarSettings _settings;
    private bool _checkpointSeen;
    private bool _onFinishSquare;
    private long _stepsAtLapStart;

    /// <param name="track">The level's track.</param>
    /// <param name="settings">Car tuning, or null for <see cref="CarSettings.Default"/>.</param>
    /// <param name="stepSeconds">Length of one fixed step (1/60).</param>
    public Race(Track track, CarSettings? settings, double stepSeconds)
    {
        ArgumentNullException.ThrowIfNull(track);
        settings ??= CarSettings.Default;
        settings.Validate();

        if (!(stepSeconds > 0.0) || double.IsInfinity(stepSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(stepSeconds), stepSeconds, "Must be a positive, finite number.");
        }

        if (settings.MaxStepDistance(stepSeconds) >= track.CellSize)
        {
            throw new ArgumentException(
                $"The car can move {settings.MaxStepDistance(stepSeconds):0.##} px in one step, which is not less than the "
                + $"track's {track.CellSize:0.##} px squares. It could pass through a wall.",
                nameof(track));
        }

        if (track.CircleHitsWall(track.StartX, track.StartY, settings.Radius))
        {
            throw new ArgumentException("The start position overlaps a wall.", nameof(track));
        }

        _settings = settings;
        Track = track;
        StepSeconds = stepSeconds;
        TimeLimitSteps = (long)Math.Floor(track.TimeLimitSeconds / stepSeconds + 1e-9);
        Car = new Car(settings, track.StartX, track.StartY, track.StartHeadingRadians);
        _onFinishSquare = track.CellAtPoint(track.StartX, track.StartY) == TrackCell.Finish;
    }

    public Track Track { get; }

    public Car Car { get; }

    public double StepSeconds { get; }

    /// <summary>Last allowed step. The race times out on the step after it.</summary>
    public long TimeLimitSteps { get; }

    public RaceOutcome Outcome { get; private set; } = RaceOutcome.Running;

    /// <summary>Race steps run so far. Counted in whole steps so timing is exact.</summary>
    public long ElapsedSteps { get; private set; }

    public double ElapsedSeconds => ElapsedSteps * StepSeconds;

    public int LapsCompleted { get; private set; }

    /// <summary>The lap being driven, from 1 to the track's lap count.</summary>
    public int CurrentLap => Math.Min(LapsCompleted + 1, Track.Laps);

    /// <summary>Runs one step: clock, time limit, driving, walls, laps. Does nothing once the race is over.</summary>
    public RaceStepResult Step(CarControls controls)
    {
        if (Outcome != RaceOutcome.Running)
        {
            return RaceStepResult.None;
        }

        ElapsedSteps++;

        // Time limit first so no lap can finish past it.
        if (ElapsedSteps > TimeLimitSteps)
        {
            Outcome = RaceOutcome.TimedOut;
            return new RaceStepResult { TimeExpired = true };
        }

        Car.Drive(controls, StepSeconds);

        (double nextX, double nextY) = Car.PositionAfter(StepSeconds);
        if (Track.CircleHitsWall(nextX, nextY, _settings.Radius))
        {
            double hitX = Car.X;
            double hitY = Car.Y;
            Car.Stop();

            bool ends = Track.CrashEndsAttempt;
            if (ends)
            {
                Outcome = RaceOutcome.Crashed;
            }

            return new RaceStepResult { WallHit = true, CrashEndedAttempt = ends, HitX = hitX, HitY = hitY };
        }

        Car.MoveTo(nextX, nextY);
        return CheckLap();
    }

    private RaceStepResult CheckLap()
    {
        TrackCell under = Track.CellAtPoint(Car.X, Car.Y);

        if (under == TrackCell.Checkpoint)
        {
            _checkpointSeen = true;
        }

        bool onFinish = under == TrackCell.Finish;
        bool crossedLine = onFinish && !_onFinishSquare && _checkpointSeen;
        _onFinishSquare = onFinish;

        if (!crossedLine)
        {
            return RaceStepResult.None;
        }

        LapsCompleted++;
        _checkpointSeen = false;

        double lapSeconds = (ElapsedSteps - _stepsAtLapStart) * StepSeconds;
        _stepsAtLapStart = ElapsedSteps;

        bool last = LapsCompleted >= Track.Laps;
        if (last)
        {
            Outcome = RaceOutcome.Finished;
        }

        return new RaceStepResult
        {
            LapCompleted = true,
            LapNumber = LapsCompleted,
            LapSeconds = lapSeconds,
            TotalSeconds = ElapsedSeconds,
            RaceFinished = last,
        };
    }
}
