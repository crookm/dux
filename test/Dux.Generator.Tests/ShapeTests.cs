using Microsoft.CodeAnalysis.CSharp;

namespace Dux.Generator.Tests;

/// <summary>
/// Compiles and runs all the different ways in which stores can be written.
/// </summary>
public class ShapeTests
{
    /// <summary>
    /// Dispatches an <c>Increment</c>, and returns the resulting <c>State.Value</c>.
    /// </summary>
    private const string DispatchIncrement =
        """
        using Dux;
        using Microsoft.Extensions.DependencyInjection;

        public static class Test
        {
            public static object Run()
            {
                using var provider = new ServiceCollection().AddDux().BuildServiceProvider(validateScopes: true);
                using var scope = provider.CreateScope();
                scope.ServiceProvider.GetRequiredService<IDuxDispatcher>().DispatchAsync(new Increment()).GetAwaiter().GetResult();
                return scope.ServiceProvider.GetRequiredService<IDuxStore<State>>().Value.Value;
            }
        }
        """;

    [Theory]
    [InlineData(
        "global namespace, everything internal",
        """
        internal record State(int Value = 0) : Dux.IDuxState;
        internal record Increment : Dux.IDuxAction;
        internal class Reducer : Dux.IDuxReducer { internal State On(State state, Increment action) => new(state.Value + 1); }
        """)]
    [InlineData(
        "partial types with several base lists",
        """
        public partial record State : Dux.IDuxState { public int Value { get; init; } }
        public partial record State : System.IDisposable { public void Dispose() { } }
        public record Increment : Dux.IDuxAction;
        public partial class Reducer : Dux.IDuxReducer;
        public partial class Reducer : System.IDisposable { public void Dispose() { } }
        public partial class Reducer { public static State On(State state, Increment action) => new() { Value = state.Value + 1 }; }
        """)]
    [InlineData(
        "constructor with an optional parameter, and required members that it sets",
        """
        public class State : Dux.IDuxState
        {
            [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
            public State(int value = 0) => Value = value;
            public required int Value { get; init; }
        }
        public record Increment : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer { public static State On(State state, Increment action) => new(state.Value + 1); }
        """)]
    [InlineData(
        "handlers in an abstract generic base class, one of them overridden",
        """
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public abstract class Base<TAction> : Dux.IDuxReducer where TAction : Dux.IDuxAction
        {
            public State Inherited(State state, TAction action) => new(state.Value * 10 + 1);
            public virtual State Overridden(State state, TAction action) => throw new System.InvalidOperationException();
        }
        public class Reducer : Base<Increment>
        {
            public override State Overridden(State state, Increment action) => new(state.Value - 10);
        }
        public class Setup : Dux.IDuxReducer { public static State On(State state, Increment action) => new(state.Value + 10); }
        """)]
    [InlineData(
        "derived from a class that is registered itself",
        """
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer { public State On(State state, Increment action) => new(state.Value + 1); }
        public class Derived : Reducer { }
        """)]
    [InlineData(
        "reducers and effects in one class, with dependencies",
        """
        using System.Threading.Tasks;
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public record Set(int Value) : Dux.IDuxAction;
        public class Handler(Dux.IDuxDispatcher dispatcher, Dux.IDuxStore<State> store) : Dux.IDuxReducer, Dux.IDuxEffect
        {
            public State On(State state, Set action) => new(action.Value);
            public async Task On(Increment action) { await Task.Yield(); await dispatcher.DispatchAsync(new Set(store.Value.Value + 1)); }
        }
        """)]
    [InlineData(
        "keywords as names, obsolete and experimental types",
        """
        namespace @namespace
        {
            [System.Obsolete("Old", error: false)]
            public record @class(int Value = 0) : Dux.IDuxState;
            public record @event : Dux.IDuxAction;
        #pragma warning disable
            [System.Obsolete("Old", error: false)]
            public class @void : Dux.IDuxReducer { public static @class @return(@class state, @event action) => state; }
        #pragma warning restore
        }
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer { public static State @new(State state, Increment action) => new(state.Value + 1); }
        """)]
    [InlineData(
        "namespaces that hide the ones used by generated code",
        """
        namespace Dux.Generated.System { public record Hidden : global::Dux.IDuxState; }
        namespace Dux.Generated.Microsoft { public record Hidden : global::Dux.IDuxState; }
        namespace Dux.Generated.Dux { public record Hidden : global::Dux.IDuxState; }
        namespace Dux.System { public record Hidden : global::Dux.IDuxState; }
        namespace My.Dux.Store { public record Hidden : global::Dux.IDuxState; }
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer { public State On(State state, Increment action) => new(state.Value + 1); }
        """)]
    [InlineData(
        "same name in different places",
        """
        public static class First { public record State : Dux.IDuxState; public record Loaded : Dux.IDuxAction; }
        public static class Second { public record State : Dux.IDuxState; public record Loaded : Dux.IDuxAction; }
        public class FirstReducer : Dux.IDuxReducer { public static First.State On(First.State state, First.Loaded action) => state; }
        public class SecondReducer : Dux.IDuxReducer { public static Second.State On(Second.State state, Second.Loaded action) => state; }
        public record State(int Value = 0) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer { public static State On(State state, Increment action) => new(state.Value + 1); }
        """)]
    [InlineData(
        "generic and struct actions",
        """
        public record State(int Value = 0) : Dux.IDuxState;
        public record struct Increment : Dux.IDuxAction;
        public record Loaded<T>(T Value) : Dux.IDuxAction;
        public class Reducer : Dux.IDuxReducer
        {
            public static State On(State state, Increment action) => new(state.Value + 1);
            public static State On(State state, Loaded<int?> action) => state;
            public static State On(State state, Loaded<System.Collections.Generic.List<string>> action) => state;
        }
        """)]
    public void Store_CompilesAndRuns(string description, string source)
        => Assert.True(Compiler.Run(source, DispatchIncrement) is 1, description);

    [Fact]
    public void AllKindsOfEffects_Run()
    {
        var result = Compiler.Run(
            """
            using System.Collections.Generic;
            using System.Threading;
            using System.Threading.Tasks;
            using Dux;
            using Microsoft.Extensions.DependencyInjection;

            public record Go : IDuxAction;

            public class Effects : IDuxEffect
            {
                public static List<string> Ran { get; } = [];

                public async Task A(Go action) { await Task.Yield(); Ran.Add("task"); }
                public async Task<int> B(Go action, CancellationToken token) { await Task.Yield(); Ran.Add("task of int"); return 1; }
                public async ValueTask C(Go action, CancellationToken token) { await Task.Yield(); Ran.Add("value task"); }
                public async ValueTask<int> D(Go action) { await Task.Yield(); Ran.Add("value task of int"); return 1; }
                public void E(Go action) => Ran.Add("void");
                public static Task F(Go action) { Ran.Add("static"); return Task.CompletedTask; }
            }

            public static class Test
            {
                public static object Run()
                {
                    using var provider = new ServiceCollection().AddDux().BuildServiceProvider();
                    provider.GetRequiredService<IDuxDispatcher>().DispatchAsync(new Go()).GetAwaiter().GetResult();
                    lock (Effects.Ran) { Effects.Ran.Sort(); return string.Join(", ", Effects.Ran); }
                }
            }
            """.Replace("Ran.Add(", "Add(").Replace("public static List<string> Ran { get; } = [];", "public static List<string> Ran { get; } = []; static void Add(string value) { lock (Ran) Ran.Add(value); }"));

        Assert.Equal("static, task, task of int, value task, value task of int, void", result);
    }

    [Fact]
    public void GeneratedCode_CompilesWithCSharp9()
    {
        // The default of .NET 5. Being conservative here keeps generated code independent of language changes.
        var compilation = Compiler.CreateCompilation(
            [
                """
                namespace Sample
                {
                    public record State : Dux.IDuxState;
                    public record Go : Dux.IDuxAction;
                    public class Handler : Dux.IDuxReducer, Dux.IDuxEffect
                    {
                        public State On(State state, Go action) => state;
                        public void On(Go action) { }
                    }
                }
                """
            ],
            languageVersion: LanguageVersion.CSharp9);

        Compiler.Generate(compilation, LanguageVersion.CSharp9);
    }
}
