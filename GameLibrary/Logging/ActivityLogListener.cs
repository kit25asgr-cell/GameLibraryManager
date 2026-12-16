using GameLibrary.Interfaces;
using GameLibrary.Services;

namespace GameLibrary.Logging;

/// <summary>
/// Observer pattern: listens to the services' events and writes each one to the log.
/// The services do not know the logger exists; they only raise events.
/// </summary>
public sealed class ActivityLogListener
{
    private readonly IAppLogger _logger;

    public ActivityLogListener(IAppLogger logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public void Subscribe(IActivitySource source) => source.ActivityOccurred += OnActivity;

    public void Unsubscribe(IActivitySource source) => source.ActivityOccurred -= OnActivity;

    private void OnActivity(object? sender, ActivityEventArgs e) => _logger.Info($"{e.Type}: {e.Message}");
}
