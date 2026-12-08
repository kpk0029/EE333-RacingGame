using RacingGame.Model;

namespace RacingGame.Controller.Tracks;

/// <summary>Builds the model's track from a loaded track file.</summary>
/// <remarks>
/// The model does not tell checkpoints apart, so every numbered checkpoint becomes a plain
/// checkpoint square. The background image stays with <see cref="TrackDefinition"/>.
/// </remarks>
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
