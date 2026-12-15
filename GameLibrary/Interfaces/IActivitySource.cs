using GameLibrary.Services;

namespace GameLibrary.Interfaces;

/// <summary>
/// Observer pattern: a service that announces what happened (player registered,
/// new high score, ...). Listeners such as the logger subscribe to the event.
/// </summary>
public interface IActivitySource
{
    event EventHandler<ActivityEventArgs>? ActivityOccurred;
}
