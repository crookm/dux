using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Dux.Generator;

/// <summary>
/// Reports what the generator cannot use, and would otherwise silently skip.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DuxAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
        DuxDiagnostics.StateNotConstructible,
        DuxDiagnostics.TypeIgnored,
        DuxDiagnostics.ReducerIgnored,
        DuxDiagnostics.EffectIgnored);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(
            static context => TypeParser.Parse((INamedTypeSymbol)context.Symbol, context.Compilation, context.ReportDiagnostic),
            SymbolKind.NamedType);
    }
}
