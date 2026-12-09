namespace RacingGame.Controller.Persistence;

// Progress file could not be written; the old file is unchanged.
public sealed class ProgressSaveException : Exception
{
    public ProgressSaveException(string fileName, string reason, Exception? innerException = null)
        : base($"{fileName}: {reason}", innerException)
    {
        FileName = fileName;
        Reason = reason;
    }

    public string FileName { get; }

    public string Reason { get; }
}
