namespace RacingGame.Controller.Persistence;

// Invalid track file, with file name, field and reason.
public sealed class TrackValidationException : Exception
{
    public TrackValidationException(string fileName, string field, string reason, Exception? innerException = null)
        : base($"{fileName}: {field}: {reason}", innerException)
    {
        FileName = fileName;
        Field = field;
        Reason = reason;
    }

    public string FileName { get; }

    public string Field { get; }

    public string Reason { get; }
}
