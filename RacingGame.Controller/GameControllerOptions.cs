using RacingGame.Controller.Input;
using RacingGame.Controller.Persistence;
using RacingGame.Model;

namespace RacingGame.Controller;

// Settings for GameController. All values have defaults.
public sealed record GameControllerOptions
{
    public const double DefaultCountdownSeconds = 3.0;

    public const string DefaultTracksFolderName = "Tracks";

    public double CountdownSeconds { get; init; } = DefaultCountdownSeconds;

    public InputBindings Bindings { get; init; } = InputBindings.Wasd;

    public string TracksFolder { get; init; } = Path.Combine(AppContext.BaseDirectory, DefaultTracksFolderName);

    public string? ProgressFile { get; init; } = ProgressRepository.DefaultFilePath;

    public CarSettings Car { get; init; } = CarSettings.Default;
}
