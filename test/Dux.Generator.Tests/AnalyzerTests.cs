namespace Dux.Generator.Tests;

public class AnalyzerTests
{
    private const string Usings = "using System.Threading; using System.Threading.Tasks; using Dux;\n";

    [Theory]
    [InlineData("public record State(int Value) : IDuxState;")]
    [InlineData("public record State : IDuxState { public required int Value { get; init; } }")]
    [InlineData("public record State : IDuxState { private State() { } }")]
    [InlineData("public abstract record Base { public required int Value { get; init; } } public record State : Base, IDuxState;")]
    public async Task StateWithoutInitialValue_IsAnError(string source)
        => Assert.Equal(
            ["DUX001: State 'State' needs an accessible parameterless constructor and no required members, so that its initial value can be created"],
            await Compiler.Analyze(Usings + source));

    [Theory]
    [InlineData("public record struct State : IDuxState;", "State", "it is not a class")]
    [InlineData("file record State : IDuxState;", "State", "it is local to a file")]
    [InlineData("public class Outer { private record State : IDuxState; }", "Outer.State", "it is not public or internal")]
    [InlineData("public class Reducer<T> : IDuxReducer;", "Reducer<T>", "it is generic; make it abstract and derive a class with concrete type arguments")]
    [InlineData("public class Outer<T> { public class Effect : IDuxEffect; }", "Outer<T>.Effect", "it is generic; make it abstract and derive a class with concrete type arguments")]
    public async Task UnusableType_IsReported(string source, string name, string reason)
        => Assert.Equal([$"DUX002: '{name}' is ignored by Dux because {reason}"], await Compiler.Analyze(Usings + source));

    [Theory]
    [InlineData("State On(State state, Go action) => state;", "it is not public or internal")]
    [InlineData("public State On(State state, string action) => state;", "it does not have exactly two parameters, a state and an IDuxAction")]
    [InlineData("public State On(State state) => state;", "it does not have exactly two parameters, a state and an IDuxAction")]
    [InlineData("public State On(State state, Go action, int more) => state;", "it does not have exactly two parameters, a state and an IDuxAction")]
    [InlineData("public void On(State state, Go action) { }", "it does not return 'State'")]
    [InlineData("public State On<T>(State state, T action) where T : IDuxAction => state;", "it is generic")]
    [InlineData("public State On(State state, in Go action) => state;", "it has parameters passed by reference")]
    public async Task UnusableReducer_IsReported(string method, string reason)
    {
        var diagnostic = Assert.Single(await Compiler.Analyze(
            Usings + $"public record State : IDuxState; public record Go : IDuxAction; public class Reducer : IDuxReducer {{ {method} }}"));

        Assert.StartsWith("DUX003: 'Reducer.On", diagnostic);
        Assert.EndsWith($"looks like a reducer but is ignored because {reason}", diagnostic);
    }

    [Theory]
    [InlineData("Task On(Go action) => Task.CompletedTask;", "it is not public or internal")]
    [InlineData("public async void On(Go action) => await Task.Yield();", "it is async void, which loses exceptions; return a Task instead")]
    [InlineData("public int On(Go action) => 1;", "it does not return Task, ValueTask or void")]
    [InlineData("public Task On(Go action, string more) => Task.CompletedTask;", "its only parameters may be an action and a CancellationToken")]
    [InlineData("public Task On(Go action, CancellationToken token, int more) => Task.CompletedTask;", "its only parameters may be an action and a CancellationToken")]
    [InlineData("public Task On<T>(T action) where T : IDuxAction => Task.CompletedTask;", "it is generic")]
    public async Task UnusableEffect_IsReported(string method, string reason)
    {
        var diagnostic = Assert.Single(await Compiler.Analyze(
            Usings + $"public record Go : IDuxAction; public class Effect : IDuxEffect {{ {method} }}"));

        Assert.StartsWith("DUX004: 'Effect.On", diagnostic);
        Assert.EndsWith($"looks like an effect but is ignored because {reason}", diagnostic);
    }

    [Fact]
    public async Task ValidTypesAndHelpers_AreNotReported()
        => Assert.Empty(await Compiler.Analyze(
            Compiler.Counter,
            Usings +
            """
            namespace Sample;
            public abstract record BaseState : IDuxState;
            public abstract class BaseReducer<T> : IDuxReducer;
            public interface ISpecialAction : IDuxAction;
            public class Reducer : IDuxReducer
            {
                public static CounterState On(CounterState state, ISpecialAction action) => Apply(state, 1);
                private static CounterState Apply(CounterState state, int amount) => state;
                internal static bool IsEmpty(CounterState state) => state.Value == 0;
            }
            public class Effect : IDuxEffect
            {
                public Task On(ISpecialAction action, CancellationToken token) => Task.CompletedTask;
                private static string Describe(Increment action) => "";
                private void Log(Increment action, string message) { }
            }
            """));

    [Fact]
    public void GeneratorAndAnalyzer_OnlyDependOnWhatEveryCompilerProvides()
    {
        var references = typeof(DuxGenerator).Assembly.GetReferencedAssemblies().Select(static reference => reference.Name).Order();

        Assert.Equal(
            [
                "Microsoft.CSharp",
                "Microsoft.CodeAnalysis",
                "Microsoft.CodeAnalysis.CSharp",
                "System.Collections.Immutable",
                "System.Memory",
                "System.Threading.Tasks.Extensions",
                "netstandard"
            ],
            references.Order(StringComparer.Ordinal));
    }
}
