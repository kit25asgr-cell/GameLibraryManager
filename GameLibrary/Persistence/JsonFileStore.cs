using System.Text.Json;
using System.Text.Json.Serialization;
using GameLibrary.Exceptions;
using GameLibrary.Interfaces;

namespace GameLibrary.Persistence;

/// <summary>
/// Reads and writes data files safely.
///
/// <b>Saving</b> (nothing is ever half-written):
/// <list type="number">
/// <item>Write the whole file to <c>players.json.tmp</c> and force it onto the disk.</item>
/// <item>Swap it in with <see cref="File.Replace(string,string,string)"/>. The previous good file
/// becomes <c>players.json.bak</c>. If the program stops at any point, either the old or
/// the new file is complete.</item>
/// <item>If the file is briefly locked (antivirus, OneDrive, an editor), wait and try again, up to 3 times.</item>
/// </list>
///
/// <b>Loading</b>:
/// <list type="bullet">
/// <item>Missing file: use the backup if there is one, otherwise start empty (first run).</item>
/// <item>Damaged file (bad JSON, wrong shape, record count mismatch): keep a copy as
/// <c>*.corrupt-&lt;time&gt;</c>, restore from the backup, warn the user.</item>
/// <item>File from a newer version of the app: refuse to load, so it is never overwritten.</item>
/// </list>
/// </summary>
public sealed class JsonFileStore
{
    public const int CurrentSchemaVersion = 1;
    private const int MaxAttempts = 3;

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() } // "Pro" instead of 1 in the file
    };

    private readonly IAppLogger _logger;
    private readonly IClock _clock;
    private readonly List<string> _warnings = new();

    public JsonFileStore(IAppLogger logger, IClock clock)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Problems found while loading, shown to the user when the app starts.</summary>
    public IReadOnlyList<string> Warnings => _warnings;

    /// <summary>Delay between retries. Tests set it to zero.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromMilliseconds(150);

    public void AddWarning(string message)
    {
        _warnings.Add(message);
        _logger.Warning(message);
    }

    public static string BackupPath(string path) => path + ".bak";

    // ---- Loading -------------------------------------------------------------------------------

    public List<T> LoadList<T>(string path)
    {
        string backup = BackupPath(path);
        string name = Path.GetFileName(path);

        if (!File.Exists(path))
        {
            if (File.Exists(backup) && TryRead(backup, out List<T>? fromBackup))
            {
                AddWarning($"'{name}' was missing, so the last backup was loaded instead.");
                RestoreFromBackup(backup, path);
                return fromBackup!;
            }
            _logger.Info($"No data file '{name}' yet, starting with an empty list.");
            return new List<T>();
        }

        try
        {
            return Read<T>(path);
        }
        catch (CorruptDataException ex)
        {
            string corruptCopy = KeepCorruptCopy(path);
            _logger.Error($"'{name}' is damaged: {ex.Message}", ex.InnerException);

            if (File.Exists(backup) && TryRead(backup, out List<T>? fromBackup))
            {
                RestoreFromBackup(backup, path);
                AddWarning($"'{name}' was damaged ({ex.Message}). The last good backup was loaded; " +
                           $"the damaged file was kept as '{Path.GetFileName(corruptCopy)}'.");
                return fromBackup!;
            }

            AddWarning($"'{name}' was damaged ({ex.Message}) and there is no usable backup. " +
                       $"Starting empty; the damaged file was kept as '{Path.GetFileName(corruptCopy)}'.");
            return new List<T>();
        }
    }

    private bool TryRead<T>(string path, out List<T>? items)
    {
        try
        {
            items = Read<T>(path);
            return true;
        }
        catch (CorruptDataException ex)
        {
            _logger.Warning($"Backup '{Path.GetFileName(path)}' is not usable either: {ex.Message}");
            items = null;
            return false;
        }
    }

    private List<T> Read<T>(string path)
    {
        string json = WithRetry(() => File.ReadAllText(path), $"read '{Path.GetFileName(path)}'");
        if (string.IsNullOrWhiteSpace(json))
            throw new CorruptDataException("the file is empty");

        DataFileEnvelope<T>? envelope;
        try
        {
            envelope = JsonSerializer.Deserialize<DataFileEnvelope<T>>(json, Options);
        }
        catch (JsonException ex)
        {
            throw new CorruptDataException("it is not valid JSON", ex);
        }

        if (envelope?.Items is null || envelope.SchemaVersion < 1)
            throw new CorruptDataException("it is not in the expected format");
        if (envelope.SchemaVersion > CurrentSchemaVersion)
            throw new DataFileException(
                $"'{Path.GetFileName(path)}' was saved by a newer version of the app (format {envelope.SchemaVersion}). " +
                "It has not been changed. Please update the app.");
        if (envelope.RecordCount != envelope.Items.Count)
            throw new CorruptDataException($"it should contain {envelope.RecordCount} records but has {envelope.Items.Count}");
        if (envelope.Items.Any(item => item is null))
            throw new CorruptDataException("it contains an empty record");

        return envelope.Items;
    }

    // ---- Saving --------------------------------------------------------------------------------

    public void SaveList<T>(string path, IReadOnlyCollection<T> items)
    {
        var envelope = new DataFileEnvelope<T>
        {
            SchemaVersion = CurrentSchemaVersion,
            SavedAtUtc = _clock.Now.ToUniversalTime(),
            RecordCount = items.Count,
            Items = items.ToList()
        };
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(envelope, Options);
        string tempPath = path + ".tmp";

        WithRetry(() =>
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
            if (directory is not null)
                Directory.CreateDirectory(directory);

            using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true); // really on the disk, not just in a cache
            }

            if (File.Exists(path))
                File.Replace(tempPath, path, BackupPath(path), ignoreMetadataErrors: true);
            else
                File.Move(tempPath, path);
            return true;
        }, $"save '{Path.GetFileName(path)}'");
    }

    // ---- Helpers -------------------------------------------------------------------------------

    /// <summary>Runs a file operation, retrying when the file is temporarily locked.</summary>
    private TResult WithRetry<TResult>(Func<TResult> operation, string description)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return operation();
            }
            catch (IOException ex) when (attempt < MaxAttempts && ex is not FileNotFoundException and not DirectoryNotFoundException)
            {
                _logger.Warning($"Could not {description} (attempt {attempt} of {MaxAttempts}): {ex.Message}. Retrying.");
                Thread.Sleep(RetryDelay * attempt);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Error($"Could not {description}.", ex);
                throw new DataFileException($"Could not {description}: {ex.Message}", ex);
            }
        }
    }

    private void RestoreFromBackup(string backup, string path)
    {
        try
        {
            File.Copy(backup, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Error($"Could not copy the backup over '{path}'. It will be rewritten on the next save.", ex);
        }
    }

    private string KeepCorruptCopy(string path)
    {
        string copy = $"{path}.corrupt-{_clock.Now:yyyyMMdd-HHmmss}";
        try
        {
            File.Copy(path, copy, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.Error($"Could not keep a copy of the damaged file '{path}'.", ex);
        }
        return copy;
    }

    /// <summary>Internal signal that a file exists but its content cannot be trusted.</summary>
    private sealed class CorruptDataException : Exception
    {
        public CorruptDataException(string message, Exception? inner = null) : base(message, inner) { }
    }
}
