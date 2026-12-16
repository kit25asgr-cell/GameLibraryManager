namespace GameLibrary.Interfaces;

/// <summary>Writes important actions and errors somewhere (a TXT file in the real app).</summary>
public interface IAppLogger
{
    void Info(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}
