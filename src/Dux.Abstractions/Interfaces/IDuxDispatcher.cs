namespace Dux;

/// <summary>
/// Interface for dispatching actions in the Dux framework.
/// </summary>
public interface IDuxDispatcher
{
    /// <summary>
    /// Dispatches an action to all relevant reducers and effects.
    /// </summary>
    /// <param name="action">The action to dispatch.</param>
    /// <param name="cancellationToken">Optional cancellation token.</param>
    /// <typeparam name="TAction">The type of action being dispatched.</typeparam>
    ValueTask DispatchAsync<TAction>(TAction action, CancellationToken cancellationToken = default) 
        where TAction : class, IDuxAction;
} 