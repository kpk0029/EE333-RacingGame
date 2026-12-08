using RacingGame.Controller.Persistence;
using RacingGame.Model;

namespace RacingGame.Controller;

/// <summary>Progress file warning to show the player.</summary>
/// <param name="Message">Display-ready message.</param>
/// <param name="FileName">Progress file name (no folder).</param>
internal sealed record ProgressWarning(string Message, string FileName);

/// <summary>
/// Tracks levels and player progress: availability, unlocks, best times, and saving.
/// </summary>
/// <remarks>
/// The rules are the model's: <see cref="PlayerProgress"/> decides what a finish earns and
/// <see cref="LevelUnlocks"/> decides which levels are open. This class reads the files,
/// keeps the level list for the menu and saves. No events here: warnings are returned as
/// <see cref="ProgressWarning"/> for <see cref="GameController"/> to raise.
/// </remarks>
internal sealed class LevelProgression
{
    private readonly LevelSlot[] _slots;
    private readonly bool[] _available;
    private readonly ProgressRepository? _progressFile;

    // What the player has earned. This is what gets saved; skip-unlocks past broken
    // tracks are recomputed, not saved.
    private readonly PlayerProgress _progress;
    private bool _unsaved;
    private ProgressWarning? _loadWarning;

    // False if the file existed but couldn't be read, so we don't overwrite it.
    private bool _mayReplaceTheFile = true;

    /// <summary>Reads every level's track file, then the progress file.</summary>
    /// <param name="tracksFolder">Folder with <c>level1.json</c>..<c>level{levelCount}.json</c>.</param>
    /// <param name="levelCount">Number of levels.</param>
    /// <param name="stepSeconds">Loop step length (for the tunneling check).</param>
    /// <param name="progressFile">Progress file, or null for memory only.</param>
    /// <param name="car">The car that will drive the tracks (top speed and size for the track checks).</param>
    public LevelProgression(
        string tracksFolder, int levelCount, double stepSeconds, string? progressFile, CarSettings car)
    {
        _slots = LoadLevels(tracksFolder, levelCount, stepSeconds, car);

        _available = new bool[_slots.Length];
        for (int index = 0; index < _slots.Length; index++)
        {
            _available[index] = _slots[index].IsAvailable;
        }

        if (progressFile is null)
        {
            _progressFile = null;
        }
        else
        {
            _progressFile = new ProgressRepository(progressFile, levelCount);
        }

        _progress = LoadProgress();
        RefreshSlots();
        Levels = BuildLevelList();
    }

    /// <summary>Total levels, including unavailable ones.</summary>
    public int Count
    {
        get { return _slots.Length; }
    }

    /// <summary>Level list for the menu. Rebuilt after each finish.</summary>
    public IReadOnlyList<LevelInfo> Levels { get; private set; }

    /// <summary>Level by number (1-based).</summary>
    public LevelSlot Slot(int levelNumber)
    {
        return _slots[levelNumber - 1];
    }

    /// <summary>Returns the load warning once, then null.</summary>
    public ProgressWarning? TakeLoadWarning()
    {
        ProgressWarning? warning = _loadWarning;
        _loadWarning = null;
        return warning;
    }

    /// <summary>Level that must be finished to unlock this one.</summary>
    public int LevelToFinishFirst(LevelSlot locked)
    {
        return LevelUnlocks.LevelToFinishFirst(locked.Number, _available);
    }

    /// <summary>Updates best time and unlocks after a finish, then saves if changed.</summary>
    /// <returns>
    /// Warning if the save failed, else null. Doesn't save if the file was unreadable at
    /// startup (already warned).
    /// </returns>
    public ProgressWarning? RecordFinish(LevelSlot level, double totalSeconds)
    {
        // The model keeps the time if it is a new best and earns the next level.
        if (_progress.RecordFinish(level.Number, totalSeconds))
        {
            _unsaved = true;
        }

        RefreshSlots();
        Levels = BuildLevelList();
        return Save();
    }

    /// <summary>
    /// Loads saved progress into the model's <see cref="PlayerProgress"/>. Problems are
    /// stored for <see cref="TakeLoadWarning"/>.
    /// </summary>
    private PlayerProgress LoadProgress()
    {
        SavedProgress saved = SavedProgress.Fresh;

        if (_progressFile is not null)
        {
            ProgressLoadResult loaded = _progressFile.Load();
            saved = loaded.Progress;

            if (loaded.Outcome == ProgressLoadOutcome.Reset)
            {
                string oldFile;
                if (loaded.BackupFileName is null)
                {
                    oldFile = "The old file could not be set aside and will be replaced at the next save.";
                }
                else
                {
                    oldFile = $"The old file was kept as {loaded.BackupFileName}.";
                }

                _loadWarning = new ProgressWarning(
                    $"Saved progress could not be used, so progress starts again from level 1. {oldFile} {loaded.Problem}",
                    _progressFile.FileName);
            }
            else if (loaded.Outcome == ProgressLoadOutcome.Unreadable)
            {
                _mayReplaceTheFile = false;
                _loadWarning = new ProgressWarning(
                    "Saved progress could not be read, so this session starts from level 1 and will not be saved. "
                    + $"The file was left as it is. {loaded.Problem}",
                    _progressFile.FileName);
            }
        }

        // Best times for missing tracks are kept too, so the next save doesn't lose them.
        return new PlayerProgress(_slots.Length, saved.HighestEarnedLevel, saved.BestTimes);
    }

    /// <summary>Saves if changed. On failure returns a warning and retries next finish.</summary>
    private ProgressWarning? Save()
    {
        if (_progressFile is null || !_mayReplaceTheFile || !_unsaved)
        {
            return null;
        }

        try
        {
            _progressFile.Save(new SavedProgress(_progress.HighestEarnedLevel, _progress.BestTimes));
            _unsaved = false;
            return null;
        }
        catch (ProgressSaveException ex)
        {
            return new ProgressWarning(
                $"Progress could not be saved. It will be tried again the next time a level is finished. {ex.Message}",
                ex.FileName);
        }
    }

    /// <summary>
    /// Copies locks and best times from the model into the slots. The model's unlock rule
    /// skips past unavailable levels.
    /// </summary>
    private void RefreshSlots()
    {
        bool[] unlocked = LevelUnlocks.Compute(_progress.HighestEarnedLevel, _available);
        for (int index = 0; index < _slots.Length; index++)
        {
            _slots[index].IsUnlocked = unlocked[index];
            _slots[index].BestTimeSeconds = _progress.BestTimeFor(_slots[index].Number);
        }
    }

    private IReadOnlyList<LevelInfo> BuildLevelList()
    {
        var infos = new LevelInfo[_slots.Length];
        for (int index = 0; index < infos.Length; index++)
        {
            LevelSlot slot = _slots[index];
            infos[index] = new LevelInfo(slot.Number, slot.Name, slot.IsUnlocked, slot.BestTimeSeconds)
            {
                IsAvailable = slot.IsAvailable,
                UnavailableReason = slot.Problem,
            };
        }

        return Array.AsReadOnly(infos);
    }

    /// <summary>Loads all track files. Bad ones mark the level unavailable.</summary>
    private static LevelSlot[] LoadLevels(string tracksFolder, int levelCount, double stepSeconds, CarSettings car)
    {
        // The loader checks each track against the car that will drive it.
        var loader = new TrackLoader(new TrackLoaderOptions
        {
            StepSeconds = stepSeconds,
            MaxCarSpeed = car.MaxSpeed,
            CarRadius = car.Radius,
        });
        IReadOnlyList<TrackCatalogEntry> entries = TrackCatalog.LoadAll(tracksFolder, levelCount, loader);

        var slots = new LevelSlot[entries.Count];
        for (int index = 0; index < slots.Length; index++)
        {
            slots[index] = new LevelSlot(entries[index]);
        }

        return slots;
    }
}
