namespace RacingGame.Controller.Loop;

// Fixed-timestep loop. Carries the remainder so timer jitter does not change results.
public sealed class GameLoop
{
    public const int DefaultStepsPerSecond = 60;

    public const double DefaultStepSeconds = 1.0 / DefaultStepsPerSecond;

    public const double DefaultMaxElapsedSeconds = 0.25;

    // Floating point tolerance so 0.25 s comes out as exactly 15 steps, not 14.
    private const double Tolerance = 1e-9;

    private readonly Action<double> _step;
    private double _accumulator;
    private ITickSource? _tickSource;

    public GameLoop(
        Action<double> step,
        double stepSeconds = DefaultStepSeconds,
        double maxElapsedSeconds = DefaultMaxElapsedSeconds)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (!(stepSeconds > 0.0) || double.IsInfinity(stepSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(stepSeconds), stepSeconds, "The step must be a positive, finite number of seconds.");
        }

        if (!(maxElapsedSeconds >= stepSeconds) || double.IsInfinity(maxElapsedSeconds))
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxElapsedSeconds), maxElapsedSeconds, "The cap must be finite and at least one step long.");
        }

        _step = step;
        StepSeconds = stepSeconds;
        MaxElapsedSeconds = maxElapsedSeconds;
    }

    public event EventHandler? FrameCompleted;

    public double StepSeconds { get; }

    public double MaxElapsedSeconds { get; }

    public long TotalSteps { get; private set; }

    public double SimulatedSeconds
    {
        get { return TotalSteps * StepSeconds; }
    }

    public long StepsToCover(double seconds)
    {
        return (long)Math.Ceiling((seconds / StepSeconds) - Tolerance);
    }

    public long WholeStepsWithin(double seconds)
    {
        return (long)Math.Floor((seconds / StepSeconds) + Tolerance);
    }

    public int Advance(double elapsedSeconds)
    {
        if (!(elapsedSeconds > 0.0))
        {
            return 0;
        }

        _accumulator += Math.Min(elapsedSeconds, MaxElapsedSeconds);

        int steps = 0;
        while (_accumulator + Tolerance >= StepSeconds)
        {
            // Subtract first, so a Reset inside the step is not undone.
            _accumulator = Math.Max(0.0, _accumulator - StepSeconds);
            TotalSteps++;
            steps++;

            _step(StepSeconds);
        }

        if (steps > 0)
        {
            EventHandler? handler = FrameCompleted;
            if (handler is not null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        return steps;
    }

    public void Reset()
    {
        _accumulator = 0.0;
        TotalSteps = 0;
    }

    public void Attach(ITickSource tickSource)
    {
        ArgumentNullException.ThrowIfNull(tickSource);

        Detach();
        _tickSource = tickSource;
        _tickSource.Tick += OnTick;
    }

    public void Detach()
    {
        if (_tickSource is null)
        {
            return;
        }

        _tickSource.Tick -= OnTick;
        _tickSource = null;
    }

    private void OnTick(object? sender, TickEventArgs e)
    {
        Advance(e.ElapsedSeconds);
    }
}
