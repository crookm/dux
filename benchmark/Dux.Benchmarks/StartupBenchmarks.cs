using BenchmarkDotNet.Attributes;
using Fluxor;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Benchmarks;

/// <summary>
/// Registers all services, and prepares a store for its first dispatch.
/// </summary>
[MemoryDiagnoser]
public class StartupBenchmarks
{
    [Benchmark(Baseline = true)]
    public async Task Fluxor()
    {
        await using var provider = new ServiceCollection()
            .AddFluxor(static options => options.ScanAssemblies(typeof(DispatchBenchmarks).Assembly))
            .BuildServiceProvider();
        await provider.GetRequiredService<IStore>().InitializeAsync();
        provider.GetRequiredService<IDispatcher>().Dispatch(new FluxorIncrement());
    }

    [Benchmark]
    public async Task Dux()
    {
        await using var provider = new ServiceCollection()
            .AddDux()
            .BuildServiceProvider();
        provider.GetRequiredService<IDuxDispatcher>().Dispatch(new DuxIncrement());
    }
}
