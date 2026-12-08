using RacingGame.Controller.Loop;
using RacingGame.Model;

namespace RacingGame.Controller.Persistence;

/// <summary>Settings for <see cref="TrackLoader"/>. Every one has a default.</summary>
public sealed record TrackLoaderOptions
{
    /// <summary>Largest track file the loader will read: 1 MiB.</summary>
    public const long DefaultMaxFileBytes = 1024 * 1024;

    /// <summary>
    /// The car's top speed in pixels per second, for the no-tunneling rule. Defaults to the
    /// model's <see cref="CarSettings.MaxSpeed"/>.
    /// </summary>
    public double MaxCarSpeed { get; init; } = CarSettings.Default.MaxSpeed;

    /// <summary>
    /// The car's collision radius in pixels: the car must fit at the start without touching
    /// a wall. Defaults to the model's <see cref="CarSettings.Radius"/>.
    /// </summary>
    public double CarRadius { get; init; } = CarSettings.Default.Radius;

    /// <summary>The length of one simulation step in seconds. Defaults to the game loop's own step.</summary>
    public double StepSeconds { get; init; } = GameLoop.DefaultStepSeconds;

    /// <summary>Files larger than this many bytes are refused without being read.</summary>
    public long MaxFileBytes { get; init; } = DefaultMaxFileBytes;
}
