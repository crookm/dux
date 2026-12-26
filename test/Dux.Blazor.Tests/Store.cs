namespace Dux.Blazor.Tests;

public sealed record CounterState(int Value = 0) : IDuxState;

public sealed record OtherState(int Value = 0) : IDuxState;

public sealed record Increment : IDuxAction;

public sealed record IncrementOther : IDuxAction;

internal sealed class Reducers : IDuxReducer
{
    public static CounterState OnIncrement(CounterState state, Increment action) => new(state.Value + 1);

    public static OtherState OnIncrementOther(OtherState state, IncrementOther action) => new(state.Value + 1);
}
