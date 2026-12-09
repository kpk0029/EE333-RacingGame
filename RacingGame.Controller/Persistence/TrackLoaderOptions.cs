using RacingGame.Controller.Loop;
using RacingGame.Model;

namespace RacingGame.Controller.Persistence;

// TrackLoader settings. All values have defaults.
public sealed record TrackLoaderOptions
{
    public const long DefaultMaxFileBytes = 1024 * 1024;

    public double MaxCarSpeed { get; init; } = CarSettings.Default.MaxSpeed;

    public double CarRadius { get; init; } = CarSettings.Default.Radius;

    public double StepSeconds { get; init; } = GameLoop.DefaultStepSeconds;

    public long MaxFileBytes { get; init; } = DefaultMaxFileBytes;
}
