namespace RacingGame.Controller.Input;

// Rate-limits steering so A/D ramps instead of snapping to full lock.
public sealed class SteeringRamp
{
    public const float DefaultRatePerSecond = 3f;

    public SteeringRamp(float ratePerSecond = DefaultRatePerSecond)
    {
        if (!(ratePerSecond > 0f) || float.IsInfinity(ratePerSecond))
        {
            throw new ArgumentOutOfRangeException(
                nameof(ratePerSecond), ratePerSecond, "The steer rate must be a positive, finite number.");
        }

        RatePerSecond = ratePerSecond;
    }

    public float RatePerSecond { get; }

    public float Value { get; private set; }

    public float Step(float target, double deltaSeconds)
    {
        if (!(deltaSeconds > 0.0))
        {
            return Value;
        }

        if (float.IsNaN(target))
        {
            target = 0f;
        }
        else
        {
            target = Math.Clamp(target, -1f, 1f);
        }

        float maxChange = (float)(RatePerSecond * deltaSeconds);
        float difference = target - Value;

        // Snap to target when in reach, to avoid overshoot and rounding drift.
        if (Math.Abs(difference) <= maxChange)
        {
            Value = target;
        }
        else
        {
            Value = Value + (Math.Sign(difference) * maxChange);
        }

        return Value;
    }

    public void Reset()
    {
        Value = 0f;
    }
}
