namespace RacingGame.Model;

/// <summary>
/// What the driver asks of the car for one step. The controller builds this from keys
/// (or a joystick later) after smoothing the steering.
/// </summary>
/// <param name="Steer">-1 (full left) to +1 (full right).</param>
/// <param name="Throttle">0 to 1. W key.</param>
/// <param name="Brake">0 to 1. S key: brakes, then reverses once stopped.</param>
public readonly record struct CarControls(double Steer, double Throttle, double Brake)
{
    /// <summary>No input.</summary>
    public static CarControls None => default;

    /// <summary>Copy with every value in range. NaN and infinity become 0.</summary>
    public CarControls Sanitized() => new(
        Clean(Steer, -1.0, 1.0),
        Clean(Throttle, 0.0, 1.0),
        Clean(Brake, 0.0, 1.0));

    private static double Clean(double value, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : 0.0;
}
