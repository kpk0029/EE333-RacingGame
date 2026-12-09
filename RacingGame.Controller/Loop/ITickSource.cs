namespace RacingGame.Controller.Loop;

// Real-time source for the fixed-step loop.
public interface ITickSource
{
    event EventHandler<TickEventArgs>? Tick;

    bool IsRunning { get; }

    void Start();

    void Stop();
}
