namespace GameLibrary.Interfaces;

/// <summary>
/// The current time, behind an interface. Code that calls DateTime.Now directly cannot be
/// tested reliably; with IClock the tests pass a fixed time.
/// </summary>
public interface IClock
{
    DateTime Now { get; }
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}
