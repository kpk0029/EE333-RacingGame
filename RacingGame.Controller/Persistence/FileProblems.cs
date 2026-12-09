using System.Security;

namespace RacingGame.Controller.Persistence;

// File-system error checks shared by the track loader and progress repository.
internal static class FileProblems
{
    public const string FileField = "file";

    public static bool IsFileProblem(Exception ex)
    {
        return ex is IOException
            || ex is UnauthorizedAccessException
            || ex is SecurityException
            || ex is NotSupportedException;
    }

    public static string Describe(Exception ex, string filePath)
    {
        string message = ex.Message;

        // Handle both separators so Windows paths work on any OS.
        int cut = filePath.LastIndexOfAny(Separators);
        if (cut <= 0)
        {
            return message;
        }

        string folder = filePath.Substring(0, cut);
        if (folder.Length < 2 || folder[folder.Length - 1] == ':')
        {
            // Drive root: nothing to strip.
            return message;
        }

        // ".../RacingGame/progress.json" -> "progress.json".
        message = message.Replace(filePath.Substring(0, cut + 1), string.Empty, StringComparison.Ordinal);

        // A bare folder path -> "RacingGame".
        string folderName = folder.Substring(folder.LastIndexOfAny(Separators) + 1);
        return message.Replace(folder, folderName, StringComparison.Ordinal);
    }

    private static readonly char[] Separators = { '/', '\\' };
}
