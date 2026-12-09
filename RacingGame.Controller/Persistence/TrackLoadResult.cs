using RacingGame.Controller.Tracks;

namespace RacingGame.Controller.Persistence;

// A validated track plus non-fatal warnings.
public sealed record TrackLoadResult(TrackDefinition Track, IReadOnlyList<string> Warnings);
