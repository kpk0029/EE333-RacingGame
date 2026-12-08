namespace RacingGame.Model;

/// <summary>
/// The car's motion. Knows nothing about the track: <see cref="Race"/> decides whether a move
/// is allowed.
/// </summary>
/// <remarks>
/// Coordinates are pixels with y down. Heading 0 points right and positive turns clockwise
/// on screen, so the forward vector is (cos h, sin h).
/// </remarks>
public sealed class Car
{
    private readonly CarSettings _settings;

    public Car(CarSettings settings, double x, double y, double headingRadians)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        _settings = settings;
        X = x;
        Y = y;
        HeadingRadians = NormalizeAngle(headingRadians);
    }

    public double X { get; private set; }

    public double Y { get; private set; }

    public double HeadingRadians { get; private set; }

    /// <summary>Signed speed: negative while reversing.</summary>
    public double Speed { get; private set; }

    /// <summary>Copy of the current state.</summary>
    public CarState State => new(X, Y, HeadingRadians, Speed);

    /// <summary>
    /// Updates speed and heading for one step. Does not move the car; call
    /// <see cref="PositionAfter"/> and <see cref="MoveTo"/> for that.
    /// </summary>
    public void Drive(CarControls input, double stepSeconds)
    {
        CarControls controls = input.Sanitized();
        double speed = Speed;

        if (controls.Throttle > 0.0)
        {
            speed += controls.Throttle * _settings.Acceleration * stepSeconds;
        }

        if (controls.Brake > 0.0)
        {
            if (speed > 0.0)
            {
                // Brake to a stop first; holding it on then reverses.
                speed = Math.Max(0.0, speed - controls.Brake * _settings.BrakeDeceleration * stepSeconds);
            }
            else
            {
                speed -= controls.Brake * _settings.ReverseAcceleration * stepSeconds;
            }
        }

        if (controls.Throttle == 0.0 && controls.Brake == 0.0)
        {
            speed = MoveToward(speed, 0.0, _settings.Drag * stepSeconds);
        }

        speed = Math.Clamp(speed, -_settings.MaxReverseSpeed, _settings.MaxSpeed);

        // No turning on the spot. Reversing flips the direction like a real car.
        double grip = Math.Clamp(speed / _settings.SteerFullSpeed, -1.0, 1.0);
        double highSpeed = 1.0 - _settings.HighSpeedSteerReduction * Math.Clamp(Math.Abs(speed) / _settings.MaxSpeed, 0.0, 1.0);
        double turn = controls.Steer * _settings.MaxSteerRate * grip * highSpeed * stepSeconds;

        Speed = speed;
        HeadingRadians = NormalizeAngle(HeadingRadians + turn);
    }

    /// <summary>Where the car would be after one step at its current speed and heading.</summary>
    public (double X, double Y) PositionAfter(double stepSeconds) => (
        X + Math.Cos(HeadingRadians) * Speed * stepSeconds,
        Y + Math.Sin(HeadingRadians) * Speed * stepSeconds);

    /// <summary>Moves the car (after the move was checked against the walls).</summary>
    public void MoveTo(double x, double y)
    {
        X = x;
        Y = y;
    }

    /// <summary>Sets speed to zero (after a wall hit).</summary>
    public void Stop() => Speed = 0.0;

    private static double MoveToward(double value, double target, double maxChange)
    {
        double difference = target - value;
        return Math.Abs(difference) <= maxChange ? target : value + Math.Sign(difference) * maxChange;
    }

    /// <summary>Wraps an angle into (-pi, pi].</summary>
    private static double NormalizeAngle(double angle) => Math.IEEERemainder(angle, 2.0 * Math.PI);
}
