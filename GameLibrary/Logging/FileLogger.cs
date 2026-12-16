using GameLibrary.Interfaces;

namespace GameLibrary.Logging;

/// <summary>
/// Appends one line per event to a TXT file, e.g.
/// <c>2026-12-11 14:55:01 [INFO] PlayerRegistered: Registered Pro player NovaStrike [3f2a9c1e].</c>
/// When the file passes 1 MB it is renamed to <c>activity_log.1.txt</c> and a new one is started,
/// so the log cannot grow forever. A logging failure must never crash the app, so file errors
/// are reported once on screen and otherwise ignored.
/// </summary>
public sealed class FileLogger : IAppLogger
{
    public const long MaxFileBytes = 1_000_000;

    private readonly string _filePath;
    private readonly IClock _clock;
    private readonly object _lock = new();
    private bool _failureReported;

    public FileLogger(string filePath, IClock clock)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("A log file path is required.", nameof(filePath));
        _filePath = filePath;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public string FilePath => _filePath;

    public void Info(string message) => Write("INFO", message);

    public void Warning(string message) => Write("WARN", message);

    public void Error(string message, Exception? exception = null) =>
        Write("ERROR", exception is null ? message : $"{message} ({exception.GetType().Name}: {exception.Message})");

    private void Write(string level, string message)
    {
        // One line per entry: new lines inside a message would break the log format.
        string clean = message.Replace("\r", " ").Replace("\n", " ");
        string line = $"{_clock.Now:yyyy-MM-dd HH:mm:ss} [{level}] {clean}{Environment.NewLine}";
        lock (_lock)
        {
            try
            {
                string? directory = Path.GetDirectoryName(Path.GetFullPath(_filePath));
                if (directory is not null)
                    Directory.CreateDirectory(directory);
                RotateIfTooLarge();
                File.AppendAllText(_filePath, line);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (!_failureReported)
                {
                    _failureReported = true;
                    Console.Error.WriteLine($"Warning: could not write to the log file ({ex.Message}).");
                }
            }
        }
    }

    private void RotateIfTooLarge()
    {
        var info = new FileInfo(_filePath);
        if (!info.Exists || info.Length < MaxFileBytes)
            return;
        string archive = Path.ChangeExtension(_filePath, ".1.txt");
        File.Move(_filePath, archive, overwrite: true);
    }
}
