namespace Dux.Sample.UseCases.CounterUseCase;

public class CounterReducer : IDuxReducer
{
    public static CounterState HandleIncrement(CounterState state, IncrementAction action) => new() { Value = state.Value + 1 };

    public static CounterState HandleDecrement(CounterState state, DecrementAction action) => new() { Value = state.Value - 1 };

    public static CounterState HandleSetValue(CounterState state, SetValueAction action) => new() { Value = action.Value };
}