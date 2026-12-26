namespace Dux;

/// <summary>
/// Handles exceptions that no caller is waiting for: those from actions dispatched with
/// <see cref="IDuxDispatcher.Dispatch"/>, and those thrown by state change subscribers.
/// </summary>
/// <remarks>The default implementation logs an error. Register your own implementation to replace it.</remarks>
public interface IDuxExceptionHandler
{
    /// <summary>
    /// Handles an exception. Implementations should not throw.
    /// </summary>
    /// <param name="exception">The exception that was thrown.</param>
    /// <param name="action">The action that was being processed.</param>
    void Handle(Exception exception, IDuxAction action);
}
