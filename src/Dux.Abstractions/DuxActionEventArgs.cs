namespace Dux;

/// <summary>
/// Event arguments for state change notifications.
/// </summary>
public sealed record DuxActionEventArgs
{
    public IDuxAction Action { get; }
    public DateTimeOffset Timestamp { get; }

    public DuxActionEventArgs(IDuxAction action, DateTimeOffset timestamp)
    {
        Action = action;
        Timestamp = timestamp;
    }
}