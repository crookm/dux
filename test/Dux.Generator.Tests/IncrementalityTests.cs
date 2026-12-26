using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Dux.Generator.Tests;

public class IncrementalityTests
{
    [Theory]
    [InlineData("namespace Sample; public class Unrelated { public int Edited; }")]
    [InlineData("namespace Sample; public class Unrelated : System.IDisposable { public void Dispose() { } }")]
    [InlineData("namespace Sample; public class Unrelated; // Comment")]
    public void UnrelatedEdit_ReusesAllOutput(string edited)
        => Assert.All(EditAndGetOutputReasons("namespace Sample; public class Unrelated;", edited), static reason => Assert.Equal(IncrementalStepRunReason.Cached, reason));

    [Fact]
    public void EditingTheBodyOfAReducer_ReusesAllOutput()
        => Assert.All(
            EditAndGetOutputReasons(Reducer("state"), "// Moves everything down\n" + Reducer("new State()")),
            static reason => Assert.Equal(IncrementalStepRunReason.Cached, reason));

    [Fact]
    public void AddingAReducer_UpdatesTheOutput()
        => Assert.Contains(IncrementalStepRunReason.Modified, EditAndGetOutputReasons("", Reducer("state")));

    private static string Reducer(string body)
        => $"public record State : Dux.IDuxState; public class Reducer : Dux.IDuxReducer {{ public static State On(State state, Sample.Increment action) => {body}; }}";

    private static IncrementalStepRunReason[] EditAndGetOutputReasons(string before, string after)
    {
        var compilation = Compiler.CreateCompilation([Compiler.Counter, before]);
        var driver = Compiler.CreateDriver().RunGenerators(compilation, TestContext.Current.CancellationToken);

        var edited = compilation.ReplaceSyntaxTree(
            compilation.SyntaxTrees[1],
            CSharpSyntaxTree.ParseText(after, (CSharpParseOptions)compilation.SyntaxTrees[1].Options, compilation.SyntaxTrees[1].FilePath, cancellationToken: TestContext.Current.CancellationToken));
        var result = driver.RunGenerators(edited, TestContext.Current.CancellationToken).GetRunResult().Results.Single();

        Assert.Null(result.Exception);
        return [.. result.TrackedOutputSteps.SelectMany(static step => step.Value).SelectMany(static step => step.Outputs).Select(static output => output.Reason)];
    }
}
