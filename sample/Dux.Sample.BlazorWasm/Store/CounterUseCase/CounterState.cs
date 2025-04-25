namespace Dux.Sample.BlazorWasm.Store.CounterUseCase;

public record CounterState : IDuxState
{
    public int Value { get; init; }
}