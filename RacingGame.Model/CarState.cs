namespace RacingGame.Model;

/// <summary>Read-only copy of the car at one moment, for the snapshot.</summary>
/// <param name="X">Centre x (px, y down).</param>
/// <param name="Y">Centre y (px).</param>
/// <param name="HeadingRadians">0 = right, positive = clockwise (y is down).</param>
/// <param name="Speed">Signed speed along the heading (px/s). Negative while reversing.</param>
public readonly record struct CarState(double X, double Y, double HeadingRadians, double Speed);
