using RacingGame.Model;

namespace RacingGame.Controller.Tracks;

// Builds the model's track from a loaded track file.
internal static class ModelTrackFactory
{
    public static Track Create(TrackDefinition track)
    {
        var cells = new TrackCell[track.Rows, track.Columns];
        for (int row = 0; row < track.Rows; row++)
        {
            for (int col = 0; col < track.Columns; col++)
            {
                cells[row, col] = track.CellAt(col, row);
            }
        }

        return new Track(
            track.Name,
            cells,
            track.CellSize,
            track.Laps,
            track.TimeLimitSeconds,
            crashEndsAttempt: track.CrashRule == CrashRule.RestartOnCrash,
            track.StartX,
            track.StartY,
            track.StartHeadingRadians);
    }
}
