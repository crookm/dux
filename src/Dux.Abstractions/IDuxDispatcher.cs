namespace Dux;

/// <summary>
/// Dispatches actions to reducers and effects.
/// </summary>
/// <remarks>
/// Actions are reduced one at a time, in the order they were dispatched. Reducers run on the calling thread, so the new
/// state is visible as soon as a dispatch returns. The exception is a dispatch made while another action is being reduced
/// (from a <see cref="StateChanged"/> handler, or from another thread): that action is queued, and is reduced as soon as
/// the current one is done.
/// </remarks>
public interface IDuxDispatcher
{
    /// <summary>
    /// Dispatches an action without waiting for its effects.
    /// </summary>
    /// <param name="action">The action to dispatch.</param>
    /// <param name="cancellationToken">A token that cancels the effects of the action.</param>
    /// <remarks>Exceptions thrown by reducers and effects are passed to the registered exception handler.</remarks>
    /// <exception cref="OperationCanceledException">The token was already canceled; nothing was dispatched.</exception>
    /// <exception cref="ObjectDisposedException">The dispatcher was disposed.</exception>
    void Dispatch(IDuxAction action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Dispatches an action, and waits for its effects.
    /// </summary>
    /// <param name="action">The action to dispatch.</param>
    /// <param name="cancellationToken">A token that cancels the effects of the action.</param>
    /// <returns>
    /// A task that completes once all reducers and effects of the action are done, and that carries their exceptions.
    /// </returns>
    /// <exception cref="ObjectDisposedException">The dispatcher was disposed.</exception>
    Task DispatchAsync(IDuxAction action, CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised once per action that changed any state, after all affected stores were updated.
    /// </summary>
    event EventHandler<DuxActionEventArgs>? StateChanged;
}
