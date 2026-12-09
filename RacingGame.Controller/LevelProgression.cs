using RacingGame.Controller.Persistence;
using RacingGame.Model;

namespace RacingGame.Controller;

// Progress file warning for the view.
internal sealed record ProgressWarning(string Message, string FileName);

// Level and progress state: availability, unlocks, best times, saving.
internal sealed class LevelProgression
{
    private readonly LevelSlot[] _slots;
    private readonly bool[] _available;
    private readonly ProgressRepository? _progressFile;

    // Earned progress, as saved. Unlocks granted past broken tracks are recomputed, not
    // saved.
    private readonly PlayerProgress _progress;
    private bool _unsaved;
    private ProgressWarning? _loadWarning;

    // False if the file existed but could not be read, so a save must not overwrite it.
    private bool _mayReplaceTheFile = true;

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

    public int Count
    {
        get { return _slots.Length; }
    }

    public IReadOnlyList<LevelInfo> Levels { get; private set; }

    public LevelSlot Slot(int levelNumber)
    {
        return _slots[levelNumber - 1];
    }

    public ProgressWarning? TakeLoadWarning()
    {
        ProgressWarning? warning = _loadWarning;
        _loadWarning = null;
        return warning;
    }

    public int LevelToFinishFirst(LevelSlot locked)
    {
        return LevelUnlocks.LevelToFinishFirst(locked.Number, _available);
    }

    public ProgressWarning? RecordFinish(LevelSlot level, double totalSeconds)
    {
        // Model keeps a new best time and earns the next level.
        if (_progress.RecordFinish(level.Number, totalSeconds))
        {
            _unsaved = true;
        }

        RefreshSlots();
        Levels = BuildLevelList();
        return Save();
    }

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

        // Keep best times for missing tracks too, so the next save does not lose them.
        return new PlayerProgress(_slots.Length, saved.HighestEarnedLevel, saved.BestTimes);
    }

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

    private static LevelSlot[] LoadLevels(string tracksFolder, int levelCount, double stepSeconds, CarSettings car)
    {
        // Loader checks every track against the car that will drive it.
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
