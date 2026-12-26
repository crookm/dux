namespace Dux;

/// <summary>
/// Marks a type as a state, held in an <see cref="IDuxStore{TState}"/>. States should be immutable.
/// </summary>
/// <remarks>The initial state is created with the parameterless constructor.</remarks>
public interface IDuxState;
