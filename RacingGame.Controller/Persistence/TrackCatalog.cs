using System.Globalization;
using RacingGame.Controller.Tracks;

namespace RacingGame.Controller.Persistence;

internal sealed record TrackCatalogEntry(
    int LevelNumber,
    string FileName,
    TrackDefinition? Track,
    IReadOnlyList<string> Warnings,
    TrackValidationException? Error);

// Finds and loads every level's track file.
internal static class TrackCatalog
{
    public static string FileNameFor(int levelNumber)
    {
        return "level" + levelNumber.ToString(CultureInfo.InvariantCulture) + ".json";
    }

    public static IReadOnlyList<TrackCatalogEntry> LoadAll(string folder, int levelCount, TrackLoader loader)
    {
        var entries = new List<TrackCatalogEntry>(Math.Max(levelCount, 0));
        for (int number = 1; number <= levelCount; number++)
        {
            string fileName = FileNameFor(number);
            try
            {
                TrackLoadResult result = loader.Load(Path.Combine(folder, fileName));
                entries.Add(new TrackCatalogEntry(number, fileName, result.Track, result.Warnings, Error: null));
            }
            catch (TrackValidationException ex)
            {
                entries.Add(new TrackCatalogEntry(number, fileName, Track: null, Array.Empty<string>(), ex));
            }
        }

        return entries.AsReadOnly();
    }
}
