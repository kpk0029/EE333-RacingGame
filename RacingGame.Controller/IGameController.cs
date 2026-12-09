using RacingGame.Controller.Input;
using RacingGame.Model;

namespace RacingGame.Controller;

// Contract for the view. Calls invalid in the current state are ignored.
public interface IGameController : IDisposable
{
    GameState State { get; }

    // Re-read after a finish: locks and best times change.
    IReadOnlyList<LevelInfo> Levels { get; }

    // ----- Menu and race flow -----

    void ShowControls();

    // Locked or unavailable levels are refused through ErrorOccurred.
    void StartLevel(int levelNumber);

    void Pause();

    void Resume();

    void RestartLevel();

    void ReturnToMenu();

    // ----- Input: call these from the form's KeyDown, KeyUp and Deactivate -----

    void KeyDown(InputKey key);

    void KeyUp(InputKey key);

    void ReleaseAllKeys();

    // ----- Controller to view -----

    event EventHandler<GameStateChangedEventArgs>? StateChanged;

    // New snapshot on level start or restart, and every tick while running.
    event EventHandler<RaceFrameEventArgs>? FrameReady;

    event EventHandler<LapCompletedEventArgs>? LapCompleted;

    // Raised once per wall contact. RestartRequired means the state is now Crashed;
    // show the crash screen from StateChanged, not this event.
    event EventHandler<WallHitEventArgs>? WallHit;

    // Player-facing errors and warnings. Severity says whether the game can continue.
    event EventHandler<ControllerErrorEventArgs>? ErrorOccurred;
}
