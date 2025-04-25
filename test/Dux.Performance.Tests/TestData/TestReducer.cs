namespace Dux.Performance.Tests.TestData;

public class TestReducer : IDuxReducer
{
    public TestState HandleProcessItem(TestState state, ProcessItemAction action)
        => state with
        {
            Counter = state.Counter + 1,
            Items = state.Items.Add(action.Item)
        };
}