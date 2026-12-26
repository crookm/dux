namespace Dux.Sample.UseCases.CounterUseCase;

public record IncrementAction : IDuxAction;

public record DecrementAction : IDuxAction;

public record SetValueAction(int Value) : IDuxAction;

public record LoadValueAction : IDuxAction;
