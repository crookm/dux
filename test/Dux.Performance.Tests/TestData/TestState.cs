using System.Collections.Immutable;

namespace Dux.Performance.Tests.TestData;

public record TestState : IDuxState
{
    public int Counter { get; init; }
    public ImmutableList<string> Items { get; init; } = ImmutableList<string>.Empty;
}