namespace Dux.Sample.BlazorWasm.Store.CounterUseCase;

public class CounterEffects(IDuxDispatcher dispatcher) : IDuxEffect
{
    public async Task HandleIncrementLater(IncrementLaterAction action, CancellationToken cancellationToken)
    {
        await Task.Delay(1000, cancellationToken); // Pretend to call an API
        dispatcher.Dispatch(new IncrementAction(), cancellationToken);
    }
}
