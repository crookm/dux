namespace Dux.Internal;

internal abstract class StateDefinition(int index)
{
    /// <summary>
    /// Gets the position of the store in <see cref="DuxDispatcher"/>.
    /// </summary>
    public int Index { get; } = index;

    public abstract DuxStore CreateStore();
}

internal sealed class StateDefinition<TState>(int index, Func<TState> createInitialState) : StateDefinition(index)
    where TState : class, IDuxState
{
    public override DuxStore CreateStore() => new DuxStore<TState>(createInitialState());
}

internal abstract class ReducerDefinition
{
    public abstract Type StateType { get; }

    public abstract Type ActionType { get; }

    public abstract void Reduce(IServiceProvider services, DuxStore store, IDuxAction action);
}

internal sealed class ReducerDefinition<TState, TAction>(Func<IServiceProvider, TState, TAction, TState> reduce) : ReducerDefinition
    where TState : class, IDuxState
    where TAction : IDuxAction
{
    public override Type StateType => typeof(TState);

    public override Type ActionType => typeof(TAction);

    public override void Reduce(IServiceProvider services, DuxStore store, IDuxAction action)
    {
        var typedStore = (DuxStore<TState>)store;
        typedStore.Pending = reduce(services, typedStore.Pending, (TAction)action)
            ?? throw new InvalidOperationException($"A reducer of {typeof(TAction)} returned null instead of a {typeof(TState)}.");
    }
}

internal abstract class EffectDefinition
{
    public abstract Type ActionType { get; }

    public abstract ValueTask Run(IServiceProvider services, IDuxAction action, CancellationToken cancellationToken);
}

internal sealed class EffectDefinition<TAction>(Func<IServiceProvider, TAction, CancellationToken, ValueTask> run) : EffectDefinition
    where TAction : IDuxAction
{
    public override Type ActionType => typeof(TAction);

    public override ValueTask Run(IServiceProvider services, IDuxAction action, CancellationToken cancellationToken)
        => run(services, (TAction)action, cancellationToken);
}
