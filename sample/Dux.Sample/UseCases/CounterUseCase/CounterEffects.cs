namespace Dux.Sample.UseCases.CounterUseCase;

public class CounterEffects(IDuxDispatcher dispatcher) : IDuxEffect
{
    public async Task HandleLoadValue(LoadValueAction action, CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken); // Pretend to call an API
        dispatcher.Dispatch(new SetValueAction(42), cancellationToken);
    }
}
