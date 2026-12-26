using Dux.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Tests;

public class DispatcherTests
{
    [Fact]
    public async Task ConcurrentDispatches_AreReducedOneAtATime()
    {
        const int threads = 8;
        const int dispatches = 5_000;
        var notified = 0;
        var notifying = 0;
        var overlapped = false;
        using var host = new TestHost();
        host.Counter.StateChanged += (_, _) =>
        {
            if (Interlocked.Increment(ref notifying) != 1) overlapped = true;
            notified++;
            Interlocked.Decrement(ref notifying);
        };

        await Task.WhenAll(Enumerable.Range(0, threads).Select(_ => Task.Run(async () =>
        {
            for (var i = 0; i < dispatches; i++)
            {
                if (i % 2 == 0) host.Dispatcher.Dispatch(new Add());
                else await host.Dispatcher.DispatchAsync(new Add());
            }

            await host.Dispatcher.DispatchAsync(new Unhandled());
        })));

        Assert.Equal(threads * dispatches, host.Counter.Value.Value);
        Assert.Equal(threads * dispatches, notified);
        Assert.False(overlapped);
    }

    [Fact]
    public void DisposedDispatcher_RejectsActions()
    {
        var host = new TestHost();
        var dispatcher = host.Dispatcher;

        host.Dispose();
        ((IDisposable)dispatcher).Dispose();

        Assert.Throws<ObjectDisposedException>(() => dispatcher.Dispatch(new Add()));
        Assert.Throws<ObjectDisposedException>(() => { _ = dispatcher.DispatchAsync(new Add()); });
    }

    [Fact]
    public void FailingExceptionHandler_DoesNotBreakTheDispatcher()
    {
        var services = new ServiceCollection().AddSingleton<IDuxExceptionHandler, FailingExceptionHandler>();
        DuxRegistration.AddDux(services, null, new TestModule(static builder =>
        {
            builder.AddState(static () => new Counter());
            builder.AddReducer<Counter, Reset>(static (_, _, _) => throw new InvalidOperationException());
            builder.AddReducer<Counter, Add>(static (_, state, _) => new Counter(state.Value + 1));
        }));
        using var provider = services.BuildServiceProvider();
        var dispatcher = provider.GetRequiredService<IDuxDispatcher>();

        dispatcher.Dispatch(new Reset());
        dispatcher.Dispatch(new Add());

        Assert.Equal(1, provider.GetRequiredService<IDuxStore<Counter>>().Value.Value);
    }

    private sealed class FailingExceptionHandler : IDuxExceptionHandler
    {
        public void Handle(Exception exception, IDuxAction action) => throw new InvalidOperationException("handler");
    }
}
