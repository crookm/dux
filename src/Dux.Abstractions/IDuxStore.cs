namespace Dux;

/// <summary>
/// Interface for accessing state objects in the Dux framework.
/// </summary>
/// <typeparam name="TState">The type of state to access.</typeparam>
public interface IDuxStore<out TState> where TState : class, IDuxState
{
    /// <summary>
    /// Gets the current value of the state.
    /// </summary>
    TState Value { get; }
} 