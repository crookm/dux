namespace Dux;

public static class DuxDispatcherExtensions
{
    /// <summary>
    /// Dispatches an action to the store.
    /// </summary>
    /// <param name="dispatcher">The dispatcher implementation.</param>
    /// <param name="action">The action to dispatch.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <typeparam name="TAction">The type of action being dispatched.</typeparam>
    public static ValueTask DispatchAsync<TAction>(this IDuxDispatcher dispatcher, TAction action, CancellationToken cancellationToken = default)
        where TAction : class, IDuxAction
        => dispatcher.DispatchAsync(action, false, cancellationToken);
}