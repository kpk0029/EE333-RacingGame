using RacingGame.Controller.Persistence;
using RacingGame.Controller.Tracks;

namespace RacingGame.Controller;

// Per-level state: track load result, lock and best time.
internal sealed class LevelSlot
{
    public LevelSlot(TrackCatalogEntry entry)
    {
        Number = entry.LevelNumber;
        FileName = entry.FileName;
        Track = entry.Track;
        UnreportedWarnings = new List<string>(entry.Warnings);

        if (entry.Track is null)
        {
            Name = $"Level {entry.LevelNumber}";
        }
        else
        {
            Name = entry.Track.Name;
        }

        if (entry.Error is null)
        {
            Problem = null;
        }
        else
        {
            Problem = entry.Error.Message;
        }
    }

    public int Number { get; }

    public string Name { get; }

    public string FileName { get; }

    public TrackDefinition? Track { get; }

    public string? Problem { get; }

    public List<string> UnreportedWarnings { get; }

    public bool IsAvailable
    {
        get { return Track is not null; }
    }

    // Only meaningful when a track is loaded.
    public int Laps
    {
        get
        {
            if (Track is null)
            {
                return 0;
            }
            else
            {
                return Track.Laps;
            }
        }
    }

    public double TimeLimitSeconds
    {
        get
        {
            if (Track is null)
            {
                return 0.0;
            }
            else
            {
                return Track.TimeLimitSeconds;
            }
        }
    }

    public bool IsUnlocked { get; set; }

    public double? BestTimeSeconds { get; set; }
}
