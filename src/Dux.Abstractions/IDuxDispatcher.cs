namespace Dux;

public interface IDuxDispatcher
{
    /// <summary>
    /// Dispatches an action to the store.
    /// </summary>
    /// <param name="action">The action to dispatch.</param>
    /// <param name="waitForCompletion">Whether to wait for reducers and effects to complete before returning.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    /// <typeparam name="TAction">The type of action being dispatched.</typeparam>
    ValueTask DispatchAsync<TAction>(TAction action, bool waitForCompletion = false, CancellationToken cancellationToken = default)
        where TAction : class, IDuxAction;

    /// <summary>
    /// Event raised when an action changes any state.
    /// </summary>
    event EventHandler<DuxActionEventArgs>? StateChanged;
}