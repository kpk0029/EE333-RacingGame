namespace RacingGame.Model;

/// <summary>How a <see cref="Race"/> is going. Once it leaves Running it stays put.</summary>
public enum RaceOutcome
{
    Running,

    /// <summary>Last lap completed in time.</summary>
    Finished,

    /// <summary>Hit a wall on a track where that ends the attempt.</summary>
    Crashed,

    /// <summary>The time limit passed.</summary>
    TimedOut,
}
