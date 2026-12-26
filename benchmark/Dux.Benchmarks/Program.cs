using BenchmarkDotNet.Running;
using Dux.Benchmarks;

BenchmarkSwitcher.FromTypes([typeof(DispatchBenchmarks), typeof(StartupBenchmarks)]).Run(args);
