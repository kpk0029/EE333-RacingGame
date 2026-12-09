namespace RacingGame.Controller.Input;

// One sample of driving input, already normalized.
public readonly record struct ControlInput
{
    public ControlInput(float throttle, float brake, float steer)
    {
        Throttle = Clamp(throttle, 0f, 1f);
        Brake = Clamp(brake, 0f, 1f);
        Steer = Clamp(steer, -1f, 1f);
    }

    public float Throttle { get; }

    public float Brake { get; }

    public float Steer { get; }

    public static ControlInput None
    {
        get { return default; }
    }

    public bool IsNeutral
    {
        get { return Throttle == 0f && Brake == 0f && Steer == 0f; }
    }

    public ControlInput WithSteer(float steer)
    {
        return new ControlInput(Throttle, Brake, steer);
    }

    private static float Clamp(float value, float min, float max)
    {
        if (float.IsNaN(value))
        {
            return 0f;
        }
        else
        {
            return Math.Clamp(value, min, max);
        }
    }
}
