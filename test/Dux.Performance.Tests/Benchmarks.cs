using BenchmarkDotNet.Attributes;
using Dux.Performance.Tests.TestData;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Performance.Tests;

[MemoryDiagnoser]
[ThreadingDiagnoser]
public class Benchmarks
{
    private IServiceProvider _serviceProvider = null!;
    private IDuxDispatcher _dispatcher = null!;
    private IDuxStore<TestState> _store = null!;

    [GlobalSetup]
    public void Setup()
    {
        _serviceProvider = new ServiceCollection()
            .AddDuxServices()
            .BuildServiceProvider();

        _dispatcher = _serviceProvider.GetRequiredService<IDuxDispatcher>();
        _store = _serviceProvider.GetRequiredService<IDuxStore<TestState>>();
    }

    [Benchmark]
    public async Task DispatchSingleWithEffect()
    {
        await _dispatcher.DispatchAsync(new ProcessItemAction("test item"), waitForCompletion: true);
    }

    [Benchmark]
    public async Task DispatchManyWithEffects()
    {
        for (var i = 0; i < 1000; i++)
        {
            await _dispatcher.DispatchAsync(new ProcessItemAction($"test item {i}"), waitForCompletion: true);
        }
    }
}