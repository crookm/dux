namespace Dux;

/// <summary>
/// Describes the action that caused a state change.
/// </summary>
/// <param name="Action">The action that was dispatched.</param>
/// <param name="Timestamp">The time at which the state changed.</param>
public sealed record DuxActionEventArgs(IDuxAction Action, DateTimeOffset Timestamp);
