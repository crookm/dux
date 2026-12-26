using BenchmarkDotNet.Attributes;
using Fluxor;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Benchmarks;

/// <summary>
/// Dispatches an action, up to the point where the state changed and its synchronous effect ran.
/// </summary>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkDotNet.Configs.BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class DispatchBenchmarks
{
    private ServiceProvider _provider = null!;
    private IDuxDispatcher _dux = null!;
    private IDispatcher _fluxor = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _provider = new ServiceCollection()
            .AddDux()
            .AddFluxor(static options => options.ScanAssemblies(typeof(DispatchBenchmarks).Assembly))
            .BuildServiceProvider();
        _dux = _provider.GetRequiredService<IDuxDispatcher>();
        _fluxor = _provider.GetRequiredService<IDispatcher>();
        await _provider.GetRequiredService<IStore>().InitializeAsync();
    }

    [GlobalCleanup]
    public ValueTask Cleanup() => _provider.DisposeAsync();

    [Benchmark(Baseline = true, Description = "Fluxor"), BenchmarkCategory("Reducer")]
    public void FluxorReducer() => _fluxor.Dispatch(new FluxorIncrement());

    [Benchmark(Description = "Dux"), BenchmarkCategory("Reducer")]
    public void DuxReducer() => _dux.Dispatch(new DuxIncrement());

    [Benchmark(Baseline = true, Description = "Fluxor"), BenchmarkCategory("Reducer and effect")]
    public void FluxorEffect() => _fluxor.Dispatch(new FluxorIncrementWithEffect());

    [Benchmark(Description = "Dux"), BenchmarkCategory("Reducer and effect")]
    public void DuxEffect() => _dux.Dispatch(new DuxIncrementWithEffect());
}
