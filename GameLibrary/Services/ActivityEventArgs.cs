namespace GameLibrary.Services;

public enum ActivityType
{
    PlayerRegistered,
    PlayerRenamed,
    PlayerDeleted,
    SessionRecorded,
    NewHighScore,
    TournamentWin,
    GameAdded
}

/// <summary>Data sent with every activity event.</summary>
public sealed class ActivityEventArgs : EventArgs
{
    public ActivityEventArgs(ActivityType type, string message, Guid? playerId = null)
    {
        Type = type;
        Message = message;
        PlayerId = playerId;
    }

    public ActivityType Type { get; }
    public string Message { get; }
    public Guid? PlayerId { get; }
}
