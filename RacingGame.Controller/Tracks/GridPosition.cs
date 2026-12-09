namespace RacingGame.Controller.Tracks;

// Cell of the track grid.
public readonly record struct GridPosition(int Col, int Row)
{
    public override string ToString()
    {
        return $"(col {Col}, row {Row})";
    }
}
