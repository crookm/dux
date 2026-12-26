using Fluxor;

namespace Dux.Benchmarks;

[FeatureState]
public sealed record FluxorCounter(int Value)
{
    public FluxorCounter()
        : this(0)
    {
    }
}

public sealed record FluxorIncrement;

public sealed record FluxorIncrementWithEffect;

public static class FluxorReducers
{
    [ReducerMethod]
    public static FluxorCounter On(FluxorCounter state, FluxorIncrement action) => new(state.Value + 1);

    [ReducerMethod]
    public static FluxorCounter On(FluxorCounter state, FluxorIncrementWithEffect action) => new(state.Value + 1);
}

public sealed class FluxorEffects
{
    [EffectMethod]
    public Task Handle(FluxorIncrementWithEffect action, IDispatcher dispatcher) => Task.CompletedTask;
}
