namespace Dux.Internal;

internal abstract class DuxStore : IDuxStore
{
    public Subscribers Subscribers { get; } = new();

    /// <summary>
    /// Gets whether the last <see cref="Commit"/> changed the state.
    /// </summary>
    public bool Changed { get; protected set; }

    public event EventHandler<DuxActionEventArgs>? StateChanged
    {
        add => Subscribers.Add(value);
        remove => Subscribers.Remove(value);
    }

    /// <summary>
    /// Makes the pending state current.
    /// </summary>
    public abstract void Commit();

    /// <summary>
    /// Drops the pending state.
    /// </summary>
    public abstract void Discard();
}

internal sealed class DuxStore<TState>(TState initialState) : DuxStore, IDuxStore<TState>
    where TState : class, IDuxState
{
    private volatile TState _value = initialState;

    public TState Value => _value;

    /// <summary>
    /// Gets or sets the outcome of the reducers that ran so far. Only accessed by the dispatcher, while reducing.
    /// </summary>
    public TState Pending { get; set; } = initialState;

    public override void Commit()
    {
        Changed = !ReferenceEquals(_value, Pending);
        if (Changed) _value = Pending;
    }

    public override void Discard() => Pending = _value;
}
