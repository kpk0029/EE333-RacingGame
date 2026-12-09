namespace RacingGame.Controller.Loop;

// Elapsed real time since the previous tick.
public sealed class TickEventArgs : EventArgs
{
    public TickEventArgs(double elapsedSeconds)
    {
        ElapsedSeconds = elapsedSeconds;
    }

    public double ElapsedSeconds { get; }
}
