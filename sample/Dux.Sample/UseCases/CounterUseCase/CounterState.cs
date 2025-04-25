namespace Dux.Sample.UseCases.CounterUseCase;

public record CounterState : IDuxState
{
    public int Value { get; init; }
}