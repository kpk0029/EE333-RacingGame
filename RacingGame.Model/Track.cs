namespace RacingGame.Model;

/// <summary>
/// One level's track: the grid plus the rules that come with it. Immutable.
/// </summary>
/// <remarks>
/// The controller builds this from its loaded track file. Grid squares are
/// <see cref="CellSize"/> pixels wide; cell (column, row) covers x from column*CellSize and
/// y from row*CellSize (y down).
/// </remarks>
public sealed class Track
{
    private readonly TrackCell[] _cells;

    /// <param name="name">Display name.</param>
    /// <param name="cells">Grid indexed [row, column]. Must not be empty.</param>
    /// <param name="cellSize">Width of one square in pixels.</param>
    /// <param name="laps">Laps to finish (at least 1).</param>
    /// <param name="timeLimitSeconds">Time limit for the whole race.</param>
    /// <param name="crashEndsAttempt">True if a wall hit ends the attempt, false if the car just stops.</param>
    /// <param name="startX">Car start, x (px).</param>
    /// <param name="startY">Car start, y (px).</param>
    /// <param name="startHeadingRadians">Car start heading (0 = right, clockwise positive).</param>
    public Track(
        string name,
        TrackCell[,] cells,
        double cellSize,
        int laps,
        double timeLimitSeconds,
        bool crashEndsAttempt,
        double startX,
        double startY,
        double startHeadingRadians)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(cells);

        Rows = cells.GetLength(0);
        Columns = cells.GetLength(1);
        if (Rows == 0 || Columns == 0)
        {
            throw new ArgumentException("The track grid must have at least one square.", nameof(cells));
        }

        RequirePositive(cellSize, nameof(cellSize));
        RequirePositive(timeLimitSeconds, nameof(timeLimitSeconds));
        if (laps < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(laps), laps, "A track needs at least one lap.");
        }

        if (!double.IsFinite(startX) || !double.IsFinite(startY) || !double.IsFinite(startHeadingRadians))
        {
            throw new ArgumentException("The start position and heading must be finite numbers.");
        }

        _cells = new TrackCell[Rows * Columns];
        for (int row = 0; row < Rows; row++)
        {
            for (int column = 0; column < Columns; column++)
            {
                TrackCell cell = cells[row, column];
                if (!Enum.IsDefined(cell))
                {
                    throw new ArgumentException($"Unknown cell value at row {row}, column {column}.", nameof(cells));
                }

                _cells[row * Columns + column] = cell;
            }
        }

        Name = name;
        CellSize = cellSize;
        Laps = laps;
        TimeLimitSeconds = timeLimitSeconds;
        CrashEndsAttempt = crashEndsAttempt;
        StartX = startX;
        StartY = startY;
        StartHeadingRadians = startHeadingRadians;
    }

    public string Name { get; }

    /// <summary>Grid height in squares.</summary>
    public int Rows { get; }

    /// <summary>Grid width in squares.</summary>
    public int Columns { get; }

    /// <summary>Width of one square in pixels.</summary>
    public double CellSize { get; }

    public int Laps { get; }

    public double TimeLimitSeconds { get; }

    /// <summary>True if a wall hit ends the attempt.</summary>
    public bool CrashEndsAttempt { get; }

    public double StartX { get; }

    public double StartY { get; }

    public double StartHeadingRadians { get; }

    /// <summary>Whole track width in pixels.</summary>
    public double WidthPixels => Columns * CellSize;

    /// <summary>Whole track height in pixels.</summary>
    public double HeightPixels => Rows * CellSize;

    /// <summary>The square at a grid position. Outside the grid is <see cref="TrackCell.Wall"/>.</summary>
    public TrackCell CellAt(int column, int row)
    {
        if (column < 0 || column >= Columns || row < 0 || row >= Rows)
        {
            return TrackCell.Wall;
        }

        return _cells[row * Columns + column];
    }

    /// <summary>The square under a point in pixels.</summary>
    public TrackCell CellAtPoint(double x, double y) =>
        CellAt((int)Math.Floor(x / CellSize), (int)Math.Floor(y / CellSize));

    /// <summary>True if a circle overlaps any wall square (or leaves the grid).</summary>
    public bool CircleHitsWall(double x, double y, double radius)
    {
        int firstColumn = (int)Math.Floor((x - radius) / CellSize);
        int lastColumn = (int)Math.Floor((x + radius) / CellSize);
        int firstRow = (int)Math.Floor((y - radius) / CellSize);
        int lastRow = (int)Math.Floor((y + radius) / CellSize);

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                if (CellAt(column, row) != TrackCell.Wall)
                {
                    continue;
                }

                // Closest point of the square to the circle's centre.
                double left = column * CellSize;
                double top = row * CellSize;
                double dx = x - Math.Clamp(x, left, left + CellSize);
                double dy = y - Math.Clamp(y, top, top + CellSize);
                if (dx * dx + dy * dy < radius * radius)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void RequirePositive(double value, string name)
    {
        if (!(value > 0.0) || double.IsInfinity(value))
        {
            throw new ArgumentOutOfRangeException(name, value, "Must be a positive, finite number.");
        }
    }
}
