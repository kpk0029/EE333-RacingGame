using RacingGame.Controller.Input;
using RacingGame.Controller.Loop;
using RacingGame.Controller.Tracks;
using RacingGame.Model;

namespace RacingGame.Controller;

// Main controller for the view. Owns game state, runs the fixed-step loop, reports events.
public sealed class GameController : IGameController
{
    public const int LevelCount = 3;

    public const double WallContactGapSeconds = 0.5;

    private readonly GameStateMachine _machine = new GameStateMachine();
    private readonly ITickSource _tickSource;
    private readonly GameLoop _loop;
    private readonly KeyboardInputSource _keyboard;
    private readonly IInputSource _inputSource;
    private readonly LevelProgression _progression;
    private readonly CarSettings _car;
    private readonly long _countdownSteps;
    private readonly long _wallContactGapSteps;

    // Queue events during a change; raise them in order once state is consistent. A handler
    // may call back in (RestartLevel from WallHit), so those events go to the back of the
    // queue.
    private readonly Queue<Action> _pendingEvents = new Queue<Action>();
    private bool _deliveringEvents;

    // True while a tick's steps run. Stepping and event delivery never overlap.
    private bool _stepping;

    // No level loaded (menu, controls).
    private RaceAttempt? _attempt;
    private bool _resyncOnNextTick;
    private bool _disposed;

    public GameController(ITickSource tickSource, GameControllerOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(tickSource);
        if (options is null)
        {
            options = new GameControllerOptions();
        }

        double countdown = options.CountdownSeconds;
        if (!(countdown >= 0.0) || double.IsInfinity(countdown))
        {
            throw new ArgumentOutOfRangeException(
                nameof(options), countdown, "The countdown must be zero or a positive, finite number of seconds.");
        }

        if (string.IsNullOrWhiteSpace(options.TracksFolder))
        {
            throw new ArgumentException("The tracks folder must be named.", nameof(options));
        }

        if (options.ProgressFile is not null && string.IsNullOrWhiteSpace(options.ProgressFile))
        {
            throw new ArgumentException(
                "The progress file must be named, or null to keep progress in memory only.", nameof(options));
        }

        if (options.Car is null)
        {
            throw new ArgumentException("The car settings must be given.", nameof(options));
        }

        // Validate throws ArgumentOutOfRangeException if the physics cannot use a value.
        options.Car.Validate();
        _car = options.Car;

        _loop = new GameLoop(Step);
        _loop.FrameCompleted += (_, _) => QueueFrame();
        _countdownSteps = _loop.StepsToCover(countdown);
        _wallContactGapSteps = _loop.StepsToCover(WallContactGapSeconds);

        _keyboard = new KeyboardInputSource(options.Bindings);

        // TODO: add serial joystick as a second source.
        _inputSource = new CompositeInputSource(_keyboard);

        _progression = new LevelProgression(
            options.TracksFolder, LevelCount, _loop.StepSeconds, options.ProgressFile, _car);
        RaceRulesFactory = CreateModelRace;

        _tickSource = tickSource;
        _tickSource.Tick += OnTick;
    }

    public event EventHandler<GameStateChangedEventArgs>? StateChanged;

    public event EventHandler<RaceFrameEventArgs>? FrameReady;

    public event EventHandler<LapCompletedEventArgs>? LapCompleted;

    public event EventHandler<WallHitEventArgs>? WallHit;

    public event EventHandler<ControllerErrorEventArgs>? ErrorOccurred;

    public GameState State
    {
        get { return _machine.State; }
    }

    public IReadOnlyList<LevelInfo> Levels
    {
        get { return _progression.Levels; }
    }

    internal Func<Track, IRaceRules> RaceRulesFactory { get; set; }

    // Only valid when a level is loaded.
    private RaceAttempt Attempt
    {
        get
        {
            if (_attempt is null)
            {
                throw new InvalidOperationException("No level is loaded.");
            }

            return _attempt;
        }
    }

    public void ShowControls()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.ShowControls);
        DeliverEvents();
    }

    public void StartLevel(int levelNumber)
    {
        if (_disposed)
        {
            return;
        }

        if (levelNumber < 1 || levelNumber > _progression.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(levelNumber),
                levelNumber,
                $"There is no level {levelNumber}. Levels run from 1 to {_progression.Count}.");
        }

        if (!_machine.CanFire(GameTrigger.StartLevel))
        {
            return;
        }

        // Report a bad progress file once, on the first level start.
        QueueProgressWarning(_progression.TakeLoadWarning());

        LevelSlot level = _progression.Slot(levelNumber);
        if (!level.IsAvailable)
        {
            QueueError(
                ErrorSeverity.Error, $"Level {level.Number} is unavailable. {level.Problem}", level.FileName);
        }
        else if (!level.IsUnlocked)
        {
            QueueError(
                ErrorSeverity.Warning,
                $"Level {level.Number} is locked. Finish level {_progression.LevelToFinishFirst(level)} to unlock it.");
        }
        else
        {
            ReportTrackWarnings(level);
            BeginLevel(level, GameTrigger.StartLevel);
        }

        DeliverEvents();
    }

    public void Pause()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.Pause);
        DeliverEvents();
    }

    public void Resume()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.Resume);
        DeliverEvents();
    }

    public void RestartLevel()
    {
        if (_disposed)
        {
            return;
        }

        if (_attempt is not null && _machine.CanFire(GameTrigger.RestartLevel))
        {
            BeginLevel(_attempt.Level, GameTrigger.RestartLevel);
        }

        DeliverEvents();
    }

    public void ReturnToMenu()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.ReturnToMenu);
        DeliverEvents();
    }

    public void KeyDown(InputKey key)
    {
        if (_disposed)
        {
            return;
        }

        // Only a fresh press toggles pause; auto-repeat is ignored.
        bool freshPress = _keyboard.KeyDown(key);

        if (!freshPress
            || !_keyboard.Bindings.TryGetAction(key, out InputAction action)
            || action != InputAction.Pause)
        {
            return;
        }

        switch (State)
        {
            case GameState.Racing:
                Apply(GameTrigger.Pause);
                break;
            case GameState.Paused:
                Apply(GameTrigger.Resume);
                break;
            case GameState.Controls:
                Apply(GameTrigger.ReturnToMenu);
                break;
        }

        DeliverEvents();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _tickSource.Tick -= OnTick;

        if (State == GameState.Countdown || State == GameState.Racing)
        {
            // Clock only runs in these states; stop it here.
            StopClock();
        }

        // Drop pending events.
        _pendingEvents.Clear();
    }

    public void KeyUp(InputKey key)
    {
        _keyboard.KeyUp(key);
    }

    public void ReleaseAllKeys()
    {
        _keyboard.ReleaseAll();
    }

    internal void ApplyStepResult(RaceStepResult result)
    {
        if (_disposed || State != GameState.Racing || _attempt is null)
        {
            return;
        }

        RaceAttempt attempt = _attempt;
        if (result.LapCompleted && !(result.TotalSeconds > 0.0))
        {
            // A zero-time lap is a rules bug and would save a best time of 0.
            throw new InvalidOperationException("A lap cannot be completed before the race has run a step.");
        }

        if (result.TimeExpired)
        {
            Apply(GameTrigger.TimeExpired);
        }
        else
        {
            if (result.WallHit)
            {
                // A car held against a wall hits it on every step. Tell the view once, when
                // the contact begins, and always when the hit ends the attempt.
                bool newContact = attempt.StepsSinceWallHit is null
                    || attempt.StepsSinceWallHit >= _wallContactGapSteps;
                attempt.StepsSinceWallHit = 0;
                if (newContact || result.CrashEndedAttempt)
                {
                    ReportWallHit(result);
                }
            }
            else if (attempt.StepsSinceWallHit is not null)
            {
                attempt.StepsSinceWallHit++;
            }

            // A crash ends Racing, so no lap counts after it.
            if (result.LapCompleted && State == GameState.Racing)
            {
                ReportLapCompleted(attempt.Level, result);
            }
        }

        DeliverEvents();
    }

    private void ReportWallHit(RaceStepResult result)
    {
        var args = new WallHitEventArgs(result.HitX, result.HitY, result.CrashEndedAttempt);
        _pendingEvents.Enqueue(() =>
        {
            EventHandler<WallHitEventArgs>? handler = WallHit;
            if (handler is not null)
            {
                handler(this, args);
            }
        });

        if (result.CrashEndedAttempt)
        {
            Apply(GameTrigger.Crash);
        }
    }

    private void ReportLapCompleted(LevelSlot level, RaceStepResult result)
    {
        var args = new LapCompletedEventArgs(result.LapNumber, level.Laps, result.LapSeconds, result.TotalSeconds);
        _pendingEvents.Enqueue(() =>
        {
            EventHandler<LapCompletedEventArgs>? handler = LapCompleted;
            if (handler is not null)
            {
                handler(this, args);
            }
        });

        if (result.RaceFinished)
        {
            // Save failure only warns; raise it before switching to Finished.
            QueueProgressWarning(_progression.RecordFinish(level, result.TotalSeconds));
            Apply(GameTrigger.FinishRace);
        }
    }

    private bool Apply(GameTrigger trigger)
    {
        GameState previous = State;
        if (!_machine.TryFire(trigger))
        {
            return false;
        }

        switch (State)
        {
            case GameState.MainMenu:
                StopClock();
                _attempt = null;
                break;

            case GameState.Racing when previous == GameState.Paused:
                StartClock();
                break;

            case GameState.Paused:
            case GameState.Crashed:
            case GameState.Finished:
            case GameState.Failed:
                StopClock();
                break;
        }

        QueueStateChanged(previous);
        return true;
    }

    private void BeginLevel(LevelSlot level, GameTrigger trigger)
    {
        // Fresh attempt: new race rules (car on the start line, clock and laps at zero),
        // input and steering reset. Build the rules first: if that fails, the state has not
        // moved and the previous level stays loaded.
        IRaceRules rules = RaceRulesFactory(RequireTrack(level).ModelTrack);

        GameState previous = State;
        _machine.TryFire(trigger);
        _attempt = new RaceAttempt(level, _countdownSteps, rules);

        if (_attempt.CountdownStepsLeft == 0)
        {
            // No countdown, go straight to Racing.
            _machine.TryFire(GameTrigger.CountdownFinished);
        }

        StartClock();
        QueueStateChanged(previous);

        // Send a frame now so the view can draw the start line.
        QueueFrame();
    }

    private void OnTick(object? sender, TickEventArgs e)
    {
        // A tick already in flight when Dispose ran still arrives.
        if (_disposed)
        {
            return;
        }

        if (State != GameState.Countdown && State != GameState.Racing)
        {
            return;
        }

        if (_deliveringEvents)
        {
            // A handler is still running (a message box pumping the timer). Hold the game
            // until it returns; cap the next tick at one step.
            _resyncOnNextTick = true;
            return;
        }

        double elapsedSeconds = e.ElapsedSeconds;
        if (_resyncOnNextTick)
        {
            // First tick after start, resume or a stall: cap at one step so idle time is not simulated.
            _resyncOnNextTick = false;
            elapsedSeconds = Math.Min(elapsedSeconds, _loop.StepSeconds);
        }

        // Queue events during steps; raise them after the tick.
        _stepping = true;
        try
        {
            _loop.Advance(elapsedSeconds);
        }
        catch
        {
            // Drop events from the unfinished tick, then rethrow.
            _pendingEvents.Clear();
            throw;
        }
        finally
        {
            _stepping = false;
        }

        DeliverEvents();
    }

    private void Step(double stepSeconds)
    {
        switch (State)
        {
            case GameState.Countdown:
                RaceAttempt counting = Attempt;
                counting.CountdownStepsLeft--;
                if (counting.CountdownStepsLeft <= 0)
                {
                    counting.CountdownStepsLeft = 0;
                    Apply(GameTrigger.CountdownFinished);
                }

                break;

            case GameState.Racing:
                StepRace(Attempt, stepSeconds);
                break;
        }
    }

    private void StepRace(RaceAttempt attempt, double stepSeconds)
    {
        ControlInput raw = _inputSource.Poll();
        attempt.Input = raw.WithSteer(attempt.Steering.Step(raw.Steer, stepSeconds));

        // Model moves the clock and car, checks walls, laps and time limit. Its report
        // becomes events and state changes.
        var controls = new CarControls(attempt.Input.Steer, attempt.Input.Throttle, attempt.Input.Brake);
        ApplyStepResult(attempt.Rules.Step(controls));
    }

    private IRaceRules CreateModelRace(Track track)
    {
        return new ModelRaceRules(new Race(track, _car, _loop.StepSeconds));
    }

    // Start only levels whose track loaded.
    private static TrackDefinition RequireTrack(LevelSlot level)
    {
        if (level.Track is null)
        {
            throw new InvalidOperationException($"Level {level.Number} has no track.");
        }

        return level.Track;
    }

    private void StartClock()
    {
        // Drop any partial step left in the accumulator.
        _loop.Reset();
        _resyncOnNextTick = true;
        _tickSource.Start();
    }

    private void StopClock()
    {
        _tickSource.Stop();
    }

    private RaceSnapshot CreateSnapshot()
    {
        RaceAttempt attempt = Attempt;
        LevelSlot level = attempt.Level;
        CarState car = attempt.Rules.Car;

        return new RaceSnapshot
        {
            State = State,
            LevelNumber = level.Number,
            Track = RequireTrack(level),
            CarX = car.X,
            CarY = car.Y,
            CarHeadingRadians = car.HeadingRadians,
            CarSpeed = car.Speed,
            Input = attempt.Input,
            ElapsedSeconds = attempt.Rules.ElapsedSeconds,
            TimeLimitSeconds = level.TimeLimitSeconds,
            CountdownSecondsRemaining = attempt.CountdownStepsLeft * _loop.StepSeconds,
            CurrentLap = attempt.Rules.CurrentLap,
            TotalLaps = level.Laps,
            BestTimeSeconds = attempt.BestTimeAtStart,
        };
    }

    private void QueueStateChanged(GameState previous)
    {
        if (previous == State)
        {
            return;
        }

        RaceSnapshot? snapshot = null;
        if (_attempt is not null)
        {
            snapshot = CreateSnapshot();
        }

        var args = new GameStateChangedEventArgs(previous, State, snapshot);
        _pendingEvents.Enqueue(() =>
        {
            EventHandler<GameStateChangedEventArgs>? handler = StateChanged;
            if (handler is not null)
            {
                handler(this, args);
            }
        });
    }

    private void QueueFrame()
    {
        if (_attempt is null)
        {
            return;
        }

        var args = new RaceFrameEventArgs(CreateSnapshot());
        _pendingEvents.Enqueue(() =>
        {
            EventHandler<RaceFrameEventArgs>? handler = FrameReady;
            if (handler is not null)
            {
                handler(this, args);
            }
        });
    }

    private void QueueError(ErrorSeverity severity, string message, string? sourceFile = null)
    {
        var args = new ControllerErrorEventArgs(severity, message, sourceFile);
        _pendingEvents.Enqueue(() =>
        {
            EventHandler<ControllerErrorEventArgs>? handler = ErrorOccurred;
            if (handler is not null)
            {
                handler(this, args);
            }
        });
    }

    private void QueueProgressWarning(ProgressWarning? warning)
    {
        if (warning is not null)
        {
            QueueError(ErrorSeverity.Warning, warning.Message, warning.FileName);
        }
    }

    private void ReportTrackWarnings(LevelSlot level)
    {
        foreach (string warning in level.UnreportedWarnings)
        {
            QueueError(ErrorSeverity.Warning, warning, level.FileName);
        }

        level.UnreportedWarnings.Clear();
    }

    private void DeliverEvents()
    {
        if (_stepping)
        {
            // Called during a step; OnTick delivers after the tick.
            return;
        }

        if (_deliveringEvents)
        {
            // A handler called back; the outer delivery loop will run it.
            return;
        }

        _deliveringEvents = true;
        try
        {
            while (_pendingEvents.TryDequeue(out Action? raise))
            {
                raise();
            }
        }
        catch
        {
            _pendingEvents.Clear();
            throw;
        }
        finally
        {
            _deliveringEvents = false;
        }
    }
}
