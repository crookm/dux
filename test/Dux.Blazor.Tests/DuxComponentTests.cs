using Bunit;
using Dux.Blazor.Tests.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Blazor.Tests;

public class DuxComponentTests : BunitContext
{
    public DuxComponentTests() => Services.AddDux();

    private IDuxDispatcher Dispatcher => Services.GetRequiredService<IDuxDispatcher>();

    [Fact]
    public void Component_RendersWhenAnInjectedStoreChanges()
    {
        var component = Render<Counter>();

        Dispatcher.Dispatch(new Increment());

        component.WaitForAssertion(() => component.Find("button").MarkupMatches("<button>1</button>"));
    }

    [Fact]
    public void Component_RendersOnceForManyChangesInARow()
    {
        var component = Render<Counter>();

        // On the renderer, as if an event handler did this, so that no render can happen in between.
        component.InvokeAsync(() =>
        {
            for (var i = 0; i < 100; i++) Dispatcher.Dispatch(new Increment());
        });

        component.WaitForAssertion(() => component.Find("button").MarkupMatches("<button>100</button>"));
        Assert.Equal(2, component.RenderCount);
    }

    [Fact]
    public async Task Component_IgnoresStoresItDoesNotUse()
    {
        var component = Render<Counter>();

        Dispatcher.Dispatch(new IncrementOther());
        await Flush(component);

        Assert.Equal(1, component.RenderCount);
    }

    [Fact]
    public void Component_CanDispatchFromEventHandlers()
    {
        var component = Render<Counter>();

        component.Find("button").Click();
        component.Find("button").Click();

        component.WaitForAssertion(() => component.Find("button").MarkupMatches("<button>4</button>"));
    }

    [Fact]
    public void Component_RendersForChangesOnOtherThreads()
    {
        var component = Render<Counter>();

        Parallel.For(0, 1_000, _ => Dispatcher.Dispatch(new Increment()));

        component.WaitForAssertion(() => component.Find("button").MarkupMatches("<button>1000</button>"));
    }

    [Fact]
    public void Component_ObservesStoresInjectedIntoItsBaseClass()
    {
        var component = Render<DerivedCounter>();

        Dispatcher.Dispatch(new Increment());

        component.WaitForState(() => component.RenderCount == 2);
    }

    [Fact]
    public void Component_CanObserveStoresExplicitly()
    {
        var component = Render<ObservingCounter>();

        Dispatcher.Dispatch(new Increment());

        component.WaitForAssertion(() => component.Find("p").MarkupMatches("<p>1</p>"));
        Assert.Equal(2, component.RenderCount);
    }

    [Fact]
    public async Task RenderDelay_CollectsChangesOverTime()
    {
        var component = Render<DelayedCounter>();

        for (var i = 0; i < 5; i++)
        {
            Dispatcher.Dispatch(new Increment());
            await Flush(component);
        }

        component.WaitForAssertion(() => component.Find("p").MarkupMatches("<p>5</p>"));
        Assert.Equal(2, component.RenderCount);
    }

    [Fact]
    public async Task DisposedComponent_NoLongerRendersAndCancelsItsToken()
    {
        var component = Render<Counter>();
        var instance = component.Instance;
        var token = instance.Token;
        var renders = component.RenderCount;

        // The first change is still waiting to be rendered when the component is disposed.
        await component.InvokeAsync(() =>
        {
            Dispatcher.Dispatch(new Increment());
            ((IDisposable)instance).Dispose();
        });
        Dispatcher.Dispatch(new Increment());
        await Flush(component);

        Assert.Equal(renders, component.RenderCount);
        Assert.True(token.IsCancellationRequested);
        Assert.True(instance.Token.IsCancellationRequested);
        ((IDisposable)instance).Dispose();
    }

    /// <summary>
    /// Waits until everything queued on the renderer had a chance to run.
    /// </summary>
    private static async Task Flush(IRenderedComponent<IComponent> component)
    {
        for (var i = 0; i < 5; i++) await component.InvokeAsync(async () => await Task.Yield());
    }
}
