using System.Diagnostics;
using RacingGame.Controller.Loop;

namespace RacingGame.Controller.WinForms;

/// <summary>
/// The tick source for the WinForms view: a UI-thread timer, so every tick, and every event
/// the controller raises from one, arrives on the UI thread and the form needs no Invoke.
/// </summary>
/// <remarks>
/// <para>
/// Make one, hand it to <see cref="GameController"/>, and leave it alone: the controller
/// starts it when a level starts and stops it in the menus and on pause.
/// </para>
/// <code>
/// _ticks = new WinFormsTimerTickSource();
/// _game = new GameController(_ticks);
/// FormClosed += (_, _) =&gt; { _game.Dispose(); _ticks.Dispose(); };
/// </code>
/// <para>
/// The WinForms timer is not exact (it fires no more often than roughly every 15.6 ms, and
/// later when the form is busy painting), so the time between ticks is measured with a
/// stopwatch and the controller's fixed-step loop evens it out to 60 steps a second.
/// </para>
/// </remarks>
public sealed class WinFormsTimerTickSource : ITickSource, IDisposable
{
    /// <summary>Default timer interval. The timer cannot fire faster than about every 15.6 ms.</summary>
    public const int DefaultIntervalMilliseconds = 15;

    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _clock = new Stopwatch();
    private double _lastTickSeconds;
    private bool _disposed;

    /// <param name="intervalMilliseconds">Timer interval. Must be at least 1.</param>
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

    /// <inheritdoc />
    public event EventHandler<TickEventArgs>? Tick;

    /// <inheritdoc />
    public bool IsRunning
    {
        get { return _timer.Enabled; }
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public void Stop()
    {
        _timer.Stop();
        _clock.Stop();
    }

    /// <summary>Stops and releases the timer. Call when the form closes.</summary>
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
