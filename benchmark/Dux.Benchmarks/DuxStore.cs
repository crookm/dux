namespace Dux.Benchmarks;

public sealed record DuxCounter(int Value = 0) : IDuxState;

public sealed record DuxIncrement : IDuxAction;

public sealed record DuxIncrementWithEffect : IDuxAction;

public sealed class DuxHandlers : IDuxReducer, IDuxEffect
{
    public static DuxCounter On(DuxCounter state, DuxIncrement action) => new(state.Value + 1);

    public static DuxCounter On(DuxCounter state, DuxIncrementWithEffect action) => new(state.Value + 1);

    public Task Handle(DuxIncrementWithEffect action) => Task.CompletedTask;
}
