namespace RacingGame.Model;

/// <summary>
/// Tuning numbers for the car. Units: pixels, seconds, radians.
/// </summary>
public sealed record CarSettings
{
    /// <summary>The settings the game uses.</summary>
    public static CarSettings Default { get; } = new();

    /// <summary>Top forward speed (px/s). The track loader's tunneling check should use this.</summary>
    public double MaxSpeed { get; init; } = 150.0;

    /// <summary>Top reverse speed (px/s, positive number).</summary>
    public double MaxReverseSpeed { get; init; } = 120.0;

    /// <summary>Forward acceleration at full throttle (px/s^2).</summary>
    public double Acceleration { get; init; } = 120.0;

    /// <summary>Braking while moving forward at full brake (px/s^2).</summary>
    public double BrakeDeceleration { get; init; } = 420.0;

    /// <summary>Reverse acceleration at full brake once stopped (px/s^2).</summary>
    public double ReverseAcceleration { get; init; } = 160.0;

    /// <summary>Slow-down when neither throttle nor brake is held (px/s^2).</summary>
    public double Drag { get; init; } = 160.0;

    /// <summary>Turn rate at full steering and full grip (rad/s).</summary>
    public double MaxSteerRate { get; init; } = 2.8;

    /// <summary>Speed (px/s) at which steering reaches full strength. Slower means less turning.</summary>
    public double SteerFullSpeed { get; init; } = 50.0;

    /// <summary>How much steering is lost at top speed, 0 to 1 (0.15 = 15% less).</summary>
    public double HighSpeedSteerReduction { get; init; } = 0.15;

    /// <summary>Collision radius (px). The car is a circle for wall tests.</summary>
    public double Radius { get; init; } = 8.0;

    /// <summary>Furthest the car can move in one step (px). Must stay under the track's cell size.</summary>
    public double MaxStepDistance(double stepSeconds) => MaxSpeed * stepSeconds;

    /// <summary>Throws if any value would break the physics.</summary>
    public void Validate()
    {
        RequirePositive(MaxSpeed, nameof(MaxSpeed));
        RequirePositive(MaxReverseSpeed, nameof(MaxReverseSpeed));
        RequirePositive(Acceleration, nameof(Acceleration));
        RequirePositive(BrakeDeceleration, nameof(BrakeDeceleration));
        RequirePositive(ReverseAcceleration, nameof(ReverseAcceleration));
        RequirePositive(Drag, nameof(Drag));
        RequirePositive(MaxSteerRate, nameof(MaxSteerRate));
        RequirePositive(SteerFullSpeed, nameof(SteerFullSpeed));
        RequirePositive(Radius, nameof(Radius));

        if (!(HighSpeedSteerReduction >= 0.0 && HighSpeedSteerReduction <= 1.0))
        {
            throw new ArgumentOutOfRangeException(
                nameof(HighSpeedSteerReduction), HighSpeedSteerReduction, "Must be between 0 and 1.");
        }
    }

    private static void RequirePositive(double value, string name)
    {
        if (!(value > 0.0) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be a positive, finite number.");
        }
    }
}
