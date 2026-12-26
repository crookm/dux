namespace Dux.Tests;

public class ReducerTests
{
    [Fact]
    public void Dispatch_UpdatesStateBeforeReturning()
    {
        using var host = new TestHost();

        host.Dispatcher.Dispatch(new Add(2));
        host.Dispatcher.Dispatch(new Add(3));

        Assert.Equal(5, host.Counter.Value.Value);
    }

    [Fact]
    public async Task DispatchAsync_WithoutEffects_CompletesOnceReduced()
    {
        using var host = new TestHost();

        await host.Dispatcher.DispatchAsync(new Add());

        Assert.Equal(1, host.Counter.Value.Value);
    }

    [Fact]
    public void Reducers_OfTheSameAction_RunInOrderAndSeeEachOthersResult()
    {
        using var host = new TestHost(static builder =>
        {
            builder.AddReducer<Counter, Add>(static (_, state, _) => state with { Value = state.Value * 10 });
            builder.AddReducer<Counter, Add>(static (_, state, _) => state with { Value = state.Value + 5 });
        });

        host.Dispatcher.Dispatch(new Add(2));

        Assert.Equal(25, host.Counter.Value.Value);
    }

    [Fact]
    public void Reducers_OfABaseActionType_HandleDerivedActions()
    {
        using var host = new TestHost(static builder =>
        {
            builder.AddReducer<History, IDuxAction>(static (_, state, action) => new History(state.Entries + action.GetType().Name + ";"));
            builder.AddReducer<History, CounterAction>(static (_, state, _) => new History(state.Entries + "counter;"));
        });

        host.Dispatcher.Dispatch(new Add());
        host.Dispatcher.Dispatch(new Unhandled());

        Assert.Equal("Add;counter;Unhandled;", host.History.Value.Entries);
    }

    [Fact]
    public void Dispatch_UsesTheRuntimeTypeOfTheAction()
    {
        using var host = new TestHost();
        IDuxAction action = new Add();

        host.Dispatcher.Dispatch(action);

        Assert.Equal(1, host.Counter.Value.Value);
    }

    [Fact]
    public void Dispatch_WithoutHandlers_DoesNothing()
    {
        using var host = new TestHost();
        var before = host.Counter.Value;

        host.Dispatcher.Dispatch(new Unhandled());

        Assert.Same(before, host.Counter.Value);
        Assert.Empty(host.ExceptionHandler.Handled);
    }

    [Fact]
    public void Dispatch_WithoutAction_Throws()
    {
        using var host = new TestHost();

        Assert.Throws<ArgumentNullException>(() => host.Dispatcher.Dispatch(null!));
        Assert.Throws<ArgumentNullException>(() => { _ = host.Dispatcher.DispatchAsync(null!); });
    }

    [Fact]
    public async Task FailingReducer_LeavesAllStatesUntouchedAndSkipsEffects()
    {
        var effectRan = false;
        var failure = new InvalidOperationException("reducer");
        using var host = new TestHost(builder =>
        {
            builder.AddReducer<History, Add>((_, _, action) => action.Amount < 0 ? throw failure : new History("changed"));
            builder.AddEffect<Add>((_, _, _) =>
            {
                effectRan = true;
                return default;
            });
        });
        var notified = false;
        host.Dispatcher.StateChanged += (_, _) => notified = true;

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Dispatcher.DispatchAsync(new Add(-1)));

        Assert.Same(failure, exception);
        Assert.Equal(0, host.Counter.Value.Value);
        Assert.Equal("", host.History.Value.Entries);
        Assert.False(notified);
        Assert.False(effectRan);

        // The discarded result must not leak into the next action.
        host.Dispatcher.Dispatch(new Add(1));
        Assert.Equal(1, host.Counter.Value.Value);
        Assert.Equal("changed", host.History.Value.Entries);
    }

    [Fact]
    public void FailingReducer_OfADispatchNobodyAwaits_IsReported()
    {
        var failure = new InvalidOperationException("reducer");
        using var host = new TestHost(builder => builder.AddReducer<Counter, Reset>((_, _, _) => throw failure));
        var action = new Reset();

        host.Dispatcher.Dispatch(action);

        Assert.Equal((failure, action), Assert.Single(host.ExceptionHandler.Handled));
    }

    [Fact]
    public async Task ReducerReturningNull_Fails()
    {
        using var host = new TestHost(static builder => builder.AddReducer<Counter, Reset>(static (_, _, _) => null!));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => host.Dispatcher.DispatchAsync(new Reset()));

        Assert.Contains(nameof(Reset), exception.Message);
        Assert.NotNull(host.Counter.Value);
    }
}
