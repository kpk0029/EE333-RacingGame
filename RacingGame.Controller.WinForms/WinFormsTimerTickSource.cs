using System.Diagnostics;
using RacingGame.Controller.Loop;

namespace RacingGame.Controller.WinForms;

// UI-thread tick source. The timer fires no faster than about every 15 ms, so the real
// interval is measured with a Stopwatch and the loop evens it out.
public sealed class WinFormsTimerTickSource : ITickSource, IDisposable
{
    public const int DefaultIntervalMilliseconds = 15;

    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _clock = new Stopwatch();
    private double _lastTickSeconds;
    private bool _disposed;

    public WinFormsTimerTickSource(int intervalMilliseconds = DefaultIntervalMilliseconds)
    {
        if (intervalMilliseconds < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intervalMilliseconds), intervalMilliseconds, "The interval must be at least 1 millisecond.");
        }

        _timer = new System.Windows.Forms.Timer();
        _timer.Interval = intervalMilliseconds;
        _timer.Tick += OnTimerTick;
    }

    public event EventHandler<TickEventArgs>? Tick;

    public bool IsRunning
    {
        get { return _timer.Enabled; }
    }

    public void Start()
    {
        // A disposed WinForms timer can be switched back on. This one stays off.
        if (_disposed || _timer.Enabled)
        {
            return;
        }

        _clock.Restart();
        _lastTickSeconds = 0.0;
        _timer.Start();
    }

    public void Stop()
    {
        _timer.Stop();
        _clock.Stop();
    }

    public void Dispose()
    {
        _disposed = true;
        _timer.Tick -= OnTimerTick;
        _timer.Dispose();
        _clock.Stop();
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        double now = _clock.Elapsed.TotalSeconds;
        double elapsed = now - _lastTickSeconds;
        _lastTickSeconds = now;

        EventHandler<TickEventArgs>? handler = Tick;
        if (handler is not null)
        {
            handler(this, new TickEventArgs(elapsed));
        }
    }
}
