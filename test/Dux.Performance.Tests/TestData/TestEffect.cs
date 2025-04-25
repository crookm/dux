namespace Dux.Performance.Tests.TestData;

public class TestEffect : IDuxEffect
{
    public ValueTask HandleProcessItem(ProcessItemAction action, CancellationToken cancellationToken)
    {
        // Simulate processing work
        return new ValueTask(Task.Delay(1, cancellationToken));
    }
}