namespace RacingGame.Controller.Input;

// Combines input sources.
public sealed class CompositeInputSource : IInputSource
{
    private readonly IInputSource[] _sources;

    public CompositeInputSource(params IInputSource[] sources)
    {
        ArgumentNullException.ThrowIfNull(sources);

        foreach (IInputSource source in sources)
        {
            if (source is null)
            {
                throw new ArgumentException("An input source is null.", nameof(sources));
            }
        }

        _sources = (IInputSource[])sources.Clone();
    }

    public ControlInput Poll()
    {
        float throttle = 0f;
        float brake = 0f;
        float steer = 0f;

        foreach (IInputSource source in _sources)
        {
            ControlInput input = source.Poll();

            throttle = Math.Max(throttle, input.Throttle);
            brake = Math.Max(brake, input.Brake);

            if (Math.Abs(input.Steer) > Math.Abs(steer))
            {
                steer = input.Steer;
            }
        }

        return new ControlInput(throttle, brake, steer);
    }
}
