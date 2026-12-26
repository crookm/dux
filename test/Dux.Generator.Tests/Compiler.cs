using System.Collections.Immutable;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dux.Generator.Tests;

/// <summary>
/// Compiles source with the generator, the way the SDK does.
/// </summary>
internal static class Compiler
{
    /// <summary>
    /// A counter with one of everything, for tests that are about something else.
    /// </summary>
    public const string Counter =
        """
        namespace Sample;

        public record CounterState(int Value = 0) : Dux.IDuxState;
        public record Increment(int Amount) : Dux.IDuxAction;

        public class CounterReducer : Dux.IDuxReducer
        {
            public static CounterState OnIncrement(CounterState state, Increment action) => new(state.Value + action.Amount);
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(static path => Path.GetFileName(path) is not ("Dux.Generator.dll" or "Dux.Generator.Tests.dll"))
            .Select(static path => MetadataReference.CreateFromFile(path))
    ];

    public static CSharpCompilation CreateCompilation(
        string[] sources,
        string assemblyName = "Sample.App",
        IEnumerable<MetadataReference>? references = null,
        LanguageVersion languageVersion = LanguageVersion.Latest)
        => CSharpCompilation.Create(
            assemblyName,
            sources.Select((source, index) => CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(languageVersion), $"File{index}.cs")),
            [.. References, .. references ?? []],
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                generalDiagnosticOption: ReportDiagnostic.Error,
                // Libraries built against an older framework. The SDK always suppresses this one.
                specificDiagnosticOptions: [new("CS1701", ReportDiagnostic.Suppress)],
                nullableContextOptions: NullableContextOptions.Enable));

    public static GeneratorDriver CreateDriver(LanguageVersion languageVersion = LanguageVersion.Latest)
        => CSharpGeneratorDriver.Create(
            [new DuxGenerator().AsSourceGenerator()],
            parseOptions: new CSharpParseOptions(languageVersion),
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

    /// <summary>
    /// Runs the generator, and fails if it did, or if the result does not compile without a single warning.
    /// </summary>
    public static Compilation Generate(CSharpCompilation compilation, LanguageVersion languageVersion = LanguageVersion.Latest)
    {
        var driver = CreateDriver(languageVersion).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics, TestContext.Current.CancellationToken);

        Assert.Null(driver.GetRunResult().Results.Single().Exception);
        Assert.Empty(diagnostics);
        Assert.Empty(output.GetDiagnostics(TestContext.Current.CancellationToken).Where(static diagnostic => diagnostic.Severity > DiagnosticSeverity.Hidden));
        return output;
    }

    public static Compilation Generate(params string[] sources) => Generate(CreateCompilation(sources));

    /// <summary>
    /// Gets a generated file, or <see langword="null"/> if it was not generated.
    /// </summary>
    public static string? GetGenerated(Compilation output, string fileName)
        => output.SyntaxTrees.SingleOrDefault(tree => Path.GetFileName(tree.FilePath) == fileName && tree.FilePath != fileName)?.ToString();

    /// <summary>
    /// Runs the generator, loads the resulting assembly, and calls the static method <c>Test.Run</c> in it.
    /// </summary>
    public static object? Run(params string[] sources) => Run(Generate(sources));

    /// <param name="output">The compilation to load.</param>
    /// <param name="libraries">Assemblies that the compilation references.</param>
    public static object? Run(Compilation output, params byte[][] libraries)
    {
        var context = new AssemblyLoadContext(name: null, isCollectible: true);
        try
        {
            foreach (var library in libraries) context.LoadFromStream(new MemoryStream(library));

            var assembly = context.LoadFromStream(new MemoryStream(Emit(output)));
            return assembly.GetType("Test", throwOnError: true)!.GetMethod("Run")!.Invoke(null, null);
        }
        finally
        {
            context.Unload();
        }
    }

    public static byte[] Emit(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        return stream.ToArray();
    }

    /// <summary>
    /// Runs the analyzer, and formats what it found as <c>ID: message</c>.
    /// </summary>
    public static async Task<string[]> Analyze(params string[] sources)
    {
        var diagnostics = await CreateCompilation(sources)
            .WithOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable))
            .WithAnalyzers([new DuxAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);

        return [.. diagnostics.OrderBy(static x => x.Location.SourceSpan.Start).Select(static x => $"{x.Id}: {x.GetMessage()}")];
    }
}
