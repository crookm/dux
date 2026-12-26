namespace Dux;

/// <summary>
/// A store whose state type is not known, for code that only needs to observe changes.
/// </summary>
public interface IDuxStore
{
    /// <summary>
    /// Raised after an action replaced the state of this store.
    /// </summary>
    event EventHandler<DuxActionEventArgs>? StateChanged;
}

/// <summary>
/// Provides access to the current value of a state.
/// </summary>
/// <typeparam name="TState">The type of state to access.</typeparam>
public interface IDuxStore<out TState> : IDuxStore
    where TState : class, IDuxState
{
    /// <summary>
    /// Gets the current value of the state.
    /// </summary>
    TState Value { get; }
}
