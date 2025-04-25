namespace Dux;

/// <summary>
/// Interface for accessing state objects.
/// </summary>
/// <typeparam name="TState">The type of state to access.</typeparam>
public interface IDuxStore<out TState> where TState : class, IDuxState
{
    /// <summary>
    /// Gets the current value of the state.
    /// </summary>
    TState Value { get; }

    /// <summary>
    /// Event raised when the state is changed by an action.
    /// </summary>
    event EventHandler<DuxActionEventArgs>? StateChanged;
} 