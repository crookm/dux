namespace Dux.Sample.UseCases.CounterUseCase;

public class CounterReducer : IDuxReducer
{
    public CounterState HandleIncrement(CounterState state, IncrementAction action) => new() { Value = state.Value + 1 };

    public CounterState HandleDecrement(CounterState state, DecrementAction action) => new() { Value = state.Value - 1 };

    public CounterState HandleSetValue(CounterState state, SetValueAction action) => new() { Value = action.Value };
}