using RacingGame.Controller.Input;
using RacingGame.Controller.Loop;
using RacingGame.Controller.Tracks;
using RacingGame.Model;

namespace RacingGame.Controller;

/// <summary>
/// Main controller the view talks to. Owns the game state, turns key events into input,
/// runs the fixed-step loop and reports back through events.
/// </summary>
/// <remarks>
/// Handles state flow, the countdown and the event queue. Levels/progress live in
/// <see cref="LevelProgression"/>, per-attempt state in <see cref="RaceAttempt"/>.
/// Car movement, walls, laps and the time limit are the model's: every race step goes to
/// its <see cref="Race"/>, and <see cref="ApplyStepResult"/> turns what the step reports
/// into events and state changes. Not thread-safe.
/// </remarks>
public sealed class GameController : IGameController
{
    /// <summary>Number of levels. Level n loads from <c>level{n}.json</c>.</summary>
    public const int LevelCount = 5;

    /// <summary>
    /// How long the car must stay clear of the walls before its next hit is a new contact and
    /// raises <see cref="WallHit"/> again. A car pushed against a wall hits it on every step,
    /// and one that has just hit creeps back into it within a few steps.
    /// </summary>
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

    // Events are queued during a change and raised in order once state is consistent.
    // Handlers can call back in (e.g. RestartLevel from WallHit); those events go to the
    // back of the queue so ordering is preserved.
    private readonly Queue<Action> _pendingEvents = new Queue<Action>();
    private bool _deliveringEvents;

    // True while a tick's steps are running. Stepping and event delivery never overlap.
    private bool _stepping;

    // Null when no level is loaded (menu, controls).
    private RaceAttempt? _attempt;
    private bool _resyncOnNextTick;
    private bool _disposed;

    /// <param name="tickSource">Real-time source. Started on level start, stopped when idle.</param>
    /// <param name="options">Settings, or null for defaults.</param>
    /// <remarks>
    /// Reads track and progress files. Bad track files mark that level unavailable instead of
    /// throwing. A corrupt progress file is set aside and progress resets; an unreadable one
    /// disables saving for the session. Both cases warn on the first <see cref="StartLevel"/>.
    /// </remarks>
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

        // Throws ArgumentOutOfRangeException for a value the physics cannot use.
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

    /// <inheritdoc />
    public event EventHandler<GameStateChangedEventArgs>? StateChanged;

    /// <inheritdoc />
    public event EventHandler<RaceFrameEventArgs>? FrameReady;

    /// <inheritdoc />
    public event EventHandler<LapCompletedEventArgs>? LapCompleted;

    /// <inheritdoc />
    public event EventHandler<WallHitEventArgs>? WallHit;

    /// <inheritdoc />
    public event EventHandler<ControllerErrorEventArgs>? ErrorOccurred;

    /// <inheritdoc />
    public GameState State
    {
        get { return _machine.State; }
    }

    /// <inheritdoc />
    public IReadOnlyList<LevelInfo> Levels
    {
        get { return _progression.Levels; }
    }

    /// <summary>
    /// Makes the race rules for one attempt at a track. The game uses the model's
    /// <see cref="Race"/>; the controller tests swap in scripted rules.
    /// </summary>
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

    /// <inheritdoc />
    public void ShowControls()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.ShowControls);
        DeliverEvents();
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public void Pause()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.Pause);
        DeliverEvents();
    }

    /// <inheritdoc />
    public void Resume()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.Resume);
        DeliverEvents();
    }

    /// <inheritdoc />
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

    /// <inheritdoc />
    public void ReturnToMenu()
    {
        if (_disposed)
        {
            return;
        }

        Apply(GameTrigger.ReturnToMenu);
        DeliverEvents();
    }

    /// <inheritdoc />
    public void KeyDown(InputKey key)
    {
        if (_disposed)
        {
            return;
        }

        // Ignore auto-repeat so holding Escape only toggles pause once.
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

    /// <inheritdoc />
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
            // We only started the clock in these states, so only stop it here.
            StopClock();
        }

        // Drop any pending events.
        _pendingEvents.Clear();
    }

    /// <inheritdoc />
    public void KeyUp(InputKey key)
    {
        _keyboard.KeyUp(key);
    }

    /// <inheritdoc />
    public void ReleaseAllKeys()
    {
        _keyboard.ReleaseAll();
    }

    /// <summary>
    /// Acts on what the race rules reported for one step: raises <see cref="WallHit"/> and
    /// <see cref="LapCompleted"/>, and ends the race on a crash, the last lap or the time
    /// limit. Ignored unless racing.
    /// </summary>
    /// <exception cref="InvalidOperationException">A lap was reported with no race time on the clock.</exception>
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
                // A car held against a wall hits it again on every step. The view hears of
                // the contact once, when it begins (and always of a hit that ends the attempt).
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

            // A crash that ended the attempt leaves Racing, and then no lap counts.
            if (result.LapCompleted && State == GameState.Racing)
            {
                ReportLapCompleted(attempt.Level, result);
            }
        }

        DeliverEvents();
    }

    /// <summary>Car hit a wall. Raises <see cref="WallHit"/>; goes to Crashed if the hit ended the attempt.</summary>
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

    /// <summary>
    /// Valid lap completed. Raises <see cref="LapCompleted"/> and finishes the race on the
    /// last lap.
    /// </summary>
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
            // Save failure is just a warning, raised before the switch to Finished.
            QueueProgressWarning(_progression.RecordFinish(level, result.TotalSeconds));
            Apply(GameTrigger.FinishRace);
        }
    }

    /// <summary>Fires a trigger and runs the entry logic for the new state.</summary>
    /// <returns>False if the move isn't allowed (nothing changes).</returns>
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

    /// <summary>Loads a level at the start line. Used for start and restart.</summary>
    private void BeginLevel(LevelSlot level, GameTrigger trigger)
    {
        // Fresh attempt: new race rules (car on the start line, clock and laps at zero),
        // and input and steering reset. The rules are made first, so that if they cannot
        // be, the state has not moved and the level before is still loaded.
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
        // A tick already on its way to us when Dispose ran still arrives.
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
            // A handler is still running (e.g. a message box pumping the timer). Hold the
            // game until it returns; the next tick is capped at one step.
            _resyncOnNextTick = true;
            return;
        }

        double elapsedSeconds = e.ElapsedSeconds;
        if (_resyncOnNextTick)
        {
            // First tick after start/resume/stall: cap at one step so idle time isn't simulated.
            _resyncOnNextTick = false;
            elapsedSeconds = Math.Min(elapsedSeconds, _loop.StepSeconds);
        }

        // Events are queued during steps and raised after the tick finishes.
        _stepping = true;
        try
        {
            _loop.Advance(elapsedSeconds);
        }
        catch
        {
            // Step threw, so throw out events from the unfinished tick.
            _pendingEvents.Clear();
            throw;
        }
        finally
        {
            _stepping = false;
        }

        DeliverEvents();
    }

    /// <summary>One fixed simulation step.</summary>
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

        // The model moves the clock and the car and judges walls, laps and the time limit.
        // It reports what happened and the controller raises the events.
        var controls = new CarControls(attempt.Input.Steer, attempt.Input.Throttle, attempt.Input.Brake);
        ApplyStepResult(attempt.Rules.Step(controls));
    }

    /// <summary>The game's own race rules: the model's <see cref="Race"/> for this track and car.</summary>
    private IRaceRules CreateModelRace(Track track)
    {
        return new ModelRaceRules(new Race(track, _car, _loop.StepSeconds));
    }

    // Only levels whose track loaded can be started.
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
        // Clear leftover partial step.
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

    /// <summary>Queues any progress file warning from <see cref="LevelProgression"/>.</summary>
    private void QueueProgressWarning(ProgressWarning? warning)
    {
        if (warning is not null)
        {
            QueueError(ErrorSeverity.Warning, warning.Message, warning.FileName);
        }
    }

    /// <summary>Raises non-fatal track loader warnings, once per level.</summary>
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
            // Called from inside a step; OnTick raises it after the tick.
            return;
        }

        if (_deliveringEvents)
        {
            // Re-entrant call from a handler; the outer loop will deliver it.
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
