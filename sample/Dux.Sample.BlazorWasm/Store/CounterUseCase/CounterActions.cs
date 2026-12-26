namespace Dux.Sample.BlazorWasm.Store.CounterUseCase;

public record IncrementAction : IDuxAction;

public record DecrementAction : IDuxAction;

public record IncrementLaterAction : IDuxAction;
