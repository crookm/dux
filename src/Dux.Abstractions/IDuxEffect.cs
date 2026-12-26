namespace Dux;

/// <summary>
/// Marks a class as containing effects: methods shaped like
/// <c>Task Method(TAction action, CancellationToken cancellationToken)</c>.
/// </summary>
/// <remarks>
/// Effects run after the reducers of an action. They may be static or instance methods, must be public or internal, may
/// omit the token, and may return <see cref="Task"/>, <see cref="ValueTask"/> or <see langword="void"/>.
/// </remarks>
public interface IDuxEffect;
