namespace Dux;

/// <summary>
/// Marks a class as containing reducers: methods shaped like <c>TState Method(TState state, TAction action)</c>.
/// </summary>
/// <remarks>
/// Reducers may be static or instance methods, must be public or internal, and should be pure functions. Return the
/// same instance that was passed in to signal that nothing changed.
/// </remarks>
public interface IDuxReducer;
