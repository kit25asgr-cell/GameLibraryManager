using GameLibrary.Exceptions;

namespace GameLibrary.Persistence;

/// <summary>
/// Stops two copies of the app from using the same data folder at once. Without it, both
/// would load the same file and the one that saves last silently wipes out the other's
/// changes (a "lost update"). The lock file is held open with FileShare.None for as long
/// as the app runs; the operating system releases it even if the app crashes.
/// </summary>
public sealed class SingleInstanceLock : IDisposable
{
    private readonly FileStream _stream;

    private SingleInstanceLock(FileStream stream) => _stream = stream;

    public static SingleInstanceLock Acquire(string lockFilePath)
    {
        try
        {
            string? directory = Path.GetDirectoryName(Path.GetFullPath(lockFilePath));
            if (directory is not null)
                Directory.CreateDirectory(directory);

            var stream = new FileStream(lockFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return new SingleInstanceLock(stream);
        }
        catch (IOException ex)
        {
            throw new DataFolderLockedException(
                "Another copy of the Game Library is already running with this data folder. " +
                "Close it first, so neither copy overwrites the other's changes.", ex);
        }
    }

    public void Dispose() => _stream.Dispose();
}
