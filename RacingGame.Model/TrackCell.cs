namespace RacingGame.Model;

/// <summary>What one square of the track grid is.</summary>
public enum TrackCell
{
    /// <summary>Drivable.</summary>
    Road,

    /// <summary>Solid. Outside the grid counts as wall too.</summary>
    Wall,

    /// <summary>Start/finish line. Drivable.</summary>
    Finish,

    /// <summary>Must be driven over once per lap before the finish line counts. Drivable.</summary>
    Checkpoint,
}
