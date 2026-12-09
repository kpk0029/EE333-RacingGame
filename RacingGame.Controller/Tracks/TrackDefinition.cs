using RacingGame.Model;

namespace RacingGame.Controller.Tracks;

// Validated, immutable track loaded from a file.
public sealed class TrackDefinition
{
    private readonly string[] _grid;
    private readonly IReadOnlyList<GridPosition> _startLine;
    private readonly IReadOnlyList<GridPosition>[] _checkpoints;

    internal TrackDefinition(
        string name,
        double cellSize,
        int laps,
        double timeLimitSeconds,
        CrashRule crashRule,
        string? backgroundImage,
        string? backgroundImagePath,
        GridPosition startCell,
        double startHeadingDegrees,
        string[] grid,
        IReadOnlyList<GridPosition> startLine,
        IReadOnlyList<GridPosition>[] checkpoints)
    {
        Name = name;
        CellSize = cellSize;
        Laps = laps;
        TimeLimitSeconds = timeLimitSeconds;
        CrashRule = crashRule;
        BackgroundImage = backgroundImage;
        BackgroundImagePath = backgroundImagePath;
        StartCell = startCell;
        StartHeadingDegrees = startHeadingDegrees;

        _grid = (string[])grid.Clone();
        GridRows = Array.AsReadOnly(_grid);
        Rows = _grid.Length;
        Columns = _grid[0].Length;
        _startLine = startLine;
        _checkpoints = (IReadOnlyList<GridPosition>[])checkpoints.Clone();

        // Last, because it reads the properties set above.
        ModelTrack = ModelTrackFactory.Create(this);
    }

    public string Name { get; }

    public double CellSize { get; }

    public int Laps { get; }

    public double TimeLimitSeconds { get; }

    public CrashRule CrashRule { get; }

    public string? BackgroundImage { get; }

    public string? BackgroundImagePath { get; }

    public GridPosition StartCell { get; }

    public double StartHeadingDegrees { get; }

    public double StartHeadingRadians
    {
        // Work out the factor first, so a huge heading cannot overflow on its way to radians.
        get { return StartHeadingDegrees * (Math.PI / 180.0); }
    }

    public double StartX
    {
        get { return (StartCell.Col + 0.5) * CellSize; }
    }

    public double StartY
    {
        get { return (StartCell.Row + 0.5) * CellSize; }
    }

    public int Columns { get; }

    public int Rows { get; }

    public double Width
    {
        get { return Columns * CellSize; }
    }

    public double Height
    {
        get { return Rows * CellSize; }
    }

    internal Track ModelTrack { get; }

    public IReadOnlyList<string> GridRows { get; }

    public IReadOnlyList<GridPosition> StartLineCells
    {
        get { return _startLine; }
    }

    public int CheckpointCount
    {
        get { return _checkpoints.Length; }
    }

    public IReadOnlyList<GridPosition> CheckpointCells(int number)
    {
        if (number < 1 || number > _checkpoints.Length)
        {
            throw new ArgumentOutOfRangeException(
                nameof(number), number, $"Checkpoint numbers on this track run from 1 to {_checkpoints.Length}.");
        }

        return _checkpoints[number - 1];
    }

    public TrackCell CellAt(int col, int row)
    {
        if (IsInside(col, row))
        {
            return TrackSymbols.Classify(_grid[row][col]);
        }
        else
        {
            return TrackCell.Wall;
        }
    }

    public int CheckpointAt(int col, int row)
    {
        if (IsInside(col, row))
        {
            return TrackSymbols.CheckpointNumber(_grid[row][col]);
        }
        else
        {
            return 0;
        }
    }

    public bool IsWall(int col, int row)
    {
        return CellAt(col, row) == TrackCell.Wall;
    }

    private bool IsInside(int col, int row)
    {
        return row >= 0 && row < Rows && col >= 0 && col < Columns;
    }
}
