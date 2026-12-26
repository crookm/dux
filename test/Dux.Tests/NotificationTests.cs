namespace Dux.Tests;

public class NotificationTests
{
    [Fact]
    public void StateChanged_DescribesTheAction()
    {
        using var host = new TestHost();
        var received = new List<(object? Sender, DuxActionEventArgs Args)>();
        host.Counter.StateChanged += (sender, args) => received.Add((sender, args));
        host.Dispatcher.StateChanged += (sender, args) => received.Add((sender, args));
        var action = new Add();
        var before = DateTimeOffset.UtcNow;

        host.Dispatcher.Dispatch(action);

        Assert.Equal([host.Counter, host.Dispatcher], received.Select(static x => x.Sender));
        Assert.All(received, x => Assert.Same(action, x.Args.Action));
        Assert.All(received, x => Assert.InRange(x.Args.Timestamp, before, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void StateChanged_IsOnlyRaisedForStoresThatChanged()
    {
        using var host = new TestHost(static builder => builder.AddReducer<History, Add>(static (_, state, _) => state));
        var changes = new List<string>();
        host.Counter.StateChanged += (_, _) => changes.Add("counter");
        host.History.StateChanged += (_, _) => changes.Add("history");

        host.Dispatcher.Dispatch(new Add());

        Assert.Equal(["counter"], changes);
    }

    [Fact]
    public void StateChanged_IsNotRaisedWhenReducersReturnTheSameInstance()
    {
        using var host = new TestHost(static builder => builder.AddReducer<Counter, Reset>(static (_, state, _) => state));
        var notified = false;
        host.Counter.StateChanged += (_, _) => notified = true;
        host.Dispatcher.StateChanged += (_, _) => notified = true;

        host.Dispatcher.Dispatch(new Reset());

        Assert.False(notified);
    }

    [Fact]
    public void StateChanged_IsRaisedAfterAllStoresWereUpdated()
    {
        using var host = new TestHost(static builder => builder.AddReducer<History, Add>(static (_, _, _) => new History("added")));
        string? seen = null;
        host.Counter.StateChanged += (_, _) => seen = host.History.Value.Entries;

        host.Dispatcher.Dispatch(new Add());

        Assert.Equal("added", seen);
    }

    [Fact]
    public void DispatchFromASubscriber_RunsAfterAllSubscribersSawTheCurrentState()
    {
        using var host = new TestHost();
        var seen = new List<string>();
        host.Counter.StateChanged += (_, _) =>
        {
            seen.Add($"first:{host.Counter.Value.Value}");
            if (host.Counter.Value.Value == 1) host.Dispatcher.Dispatch(new Add(10));
        };
        host.Counter.StateChanged += (_, _) => seen.Add($"second:{host.Counter.Value.Value}");

        host.Dispatcher.Dispatch(new Add());

        Assert.Equal(["first:1", "second:1", "first:11", "second:11"], seen);
    }

    [Fact]
    public void ThrowingSubscriber_IsReportedAndDoesNotAffectOthers()
    {
        using var host = new TestHost();
        var failure = new InvalidOperationException("subscriber");
        var notified = false;
        host.Counter.StateChanged += (_, _) => throw failure;
        host.Counter.StateChanged += (_, _) => notified = true;

        host.Dispatcher.Dispatch(new Add());

        Assert.True(notified);
        Assert.Same(failure, Assert.Single(host.ExceptionHandler.Handled).Exception);
        Assert.Equal(1, host.Counter.Value.Value);
    }

    [Fact]
    public void Unsubscribing_StopsNotifications()
    {
        using var host = new TestHost();
        var kept = 0;
        var removed = 0;
        EventHandler<DuxActionEventArgs> keep = (_, _) => kept++;
        EventHandler<DuxActionEventArgs> remove = (_, _) => removed++;
        host.Counter.StateChanged += keep;
        host.Counter.StateChanged += remove;
        host.Counter.StateChanged += remove;

        host.Counter.StateChanged -= remove;
        host.Dispatcher.Dispatch(new Add());
        host.Counter.StateChanged -= remove;
        host.Counter.StateChanged -= remove;
        host.Dispatcher.Dispatch(new Add());

        Assert.Equal(2, kept);
        Assert.Equal(1, removed);
    }

    [Fact]
    public void Unsubscribing_DuringANotification_IsSafe()
    {
        using var host = new TestHost();
        var calls = 0;
        EventHandler<DuxActionEventArgs>? once = null;
        once = (_, _) =>
        {
            calls++;
            host.Counter.StateChanged -= once;
        };
        host.Counter.StateChanged += once;
        host.Counter.StateChanged += (_, _) => calls += 100;

        host.Dispatcher.Dispatch(new Add());
        host.Dispatcher.Dispatch(new Add());

        Assert.Equal(201, calls);
    }
}
