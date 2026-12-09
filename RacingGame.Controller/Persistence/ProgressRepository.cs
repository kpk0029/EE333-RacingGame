using System.Text;

namespace RacingGame.Controller.Persistence;

// Saves and loads progress. Writes a temp file, then replaces the real one.
public sealed class ProgressRepository
{
    public const string DefaultFileName = "progress.json";

    public const string AppFolderName = "RacingGame";

    public const string BackupSuffix = ".bak";

    public const long MaxFileBytes = 64 * 1024;

    public const string FileField = FileProblems.FileField;

    private const string TempSuffix = ".tmp";

    private readonly int _levelCount;

    public ProgressRepository(string filePath, int levelCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentOutOfRangeException.ThrowIfLessThan(levelCount, 1);

        FilePath = Path.GetFullPath(filePath);
        FileName = Path.GetFileName(FilePath);
        if (FileName.Length == 0)
        {
            throw new ArgumentException("The path must name a file, not a folder.", nameof(filePath));
        }

        _levelCount = levelCount;
    }

    public static string DefaultFilePath
    {
        get
        {
            string appData = Environment.GetFolderPath(
                Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrWhiteSpace(appData))
            {
                // No app data folder; use the executable's folder.
                appData = AppContext.BaseDirectory;
            }

            return Path.Combine(appData, AppFolderName, DefaultFileName);
        }
    }

    public string FilePath { get; }

    public string FileName { get; }

    public string BackupPath
    {
        get { return FilePath + BackupSuffix; }
    }

    private string TempPath
    {
        get { return FilePath + TempSuffix; }
    }

    public ProgressLoadResult Load()
    {
        // Treat a directory of this name as no file.
        if (!File.Exists(FilePath))
        {
            return new ProgressLoadResult(SavedProgress.Fresh, ProgressLoadOutcome.NoFile);
        }

        try
        {
            string? json = ReadText();
            if (json is null)
            {
                return new ProgressLoadResult(SavedProgress.Fresh, ProgressLoadOutcome.NoFile);
            }

            SavedProgress progress = ProgressFormat.Read(json, _levelCount);
            return new ProgressLoadResult(progress, ProgressLoadOutcome.Loaded);
        }
        catch (ProgressFormatException ex)
        {
            // Invalid contents. File closed, so it can be moved.
            string? backupFileName = null;
            if (TrySetAside())
            {
                backupFileName = Path.GetFileName(BackupPath);
            }

            return new ProgressLoadResult(SavedProgress.Fresh, ProgressLoadOutcome.Reset)
            {
                Problem = $"{FileName}: {ex.Field}: {ex.Reason}",
                BackupFileName = backupFileName,
            };
        }
        catch (Exception ex) when (FileProblems.IsFileProblem(ex))
        {
            // Could not read it, but it may be fine (temporarily locked). Leave it;
            // do not save over it.
            return new ProgressLoadResult(SavedProgress.Fresh, ProgressLoadOutcome.Unreadable)
            {
                Problem = $"{FileName}: {FileField}: The file could not be read. {FileProblems.Describe(ex, FilePath)}",
            };
        }
    }

    public void Save(SavedProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);

        // Best times cannot pass the highest level, so this check covers them too.
        if (progress.HighestEarnedLevel > _levelCount)
        {
            throw new ArgumentException(
                $"Level {progress.HighestEarnedLevel} is marked as earned but the game has {_levelCount} levels.",
                nameof(progress));
        }

        byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(progress.ToJson());
        string tempPath = TempPath;
        try
        {
            string? folder = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);

                // Flush to disk before replacing the old file.
                stream.Flush(flushToDisk: true);
            }

            File.Move(tempPath, FilePath, overwrite: true);
        }
        catch (Exception ex) when (FileProblems.IsFileProblem(ex))
        {
            TryDelete(tempPath);
            throw new ProgressSaveException(
                FileName, "The file could not be saved. " + FileProblems.Describe(ex, FilePath), ex);
        }
    }

    private string? ReadText()
    {
        try
        {
            using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (stream.Length > MaxFileBytes)
            {
                throw new ProgressFormatException(
                    FileField,
                    $"The file is {stream.Length} bytes; a progress file can be at most {MaxFileBytes} bytes.");
            }

            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            return reader.ReadToEnd();
        }
        catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
        {
            return null;
        }
    }

    private bool TrySetAside()
    {
        try
        {
            File.Move(FilePath, BackupPath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (FileProblems.IsFileProblem(ex))
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (FileProblems.IsFileProblem(ex))
        {
            // A leftover temp file is fine; the next save overwrites it.
        }
    }
}
