using Dux.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Dux.Generator;

/// <summary>
/// Generates a module that registers the states, reducers and effects of the assembly, and the <c>AddDux</c> method that
/// adds it together with the modules of all referenced assemblies.
/// </summary>
/// <remarks>
/// Generated code only wires things up. All behavior lives in the Dux library, where it can be tested and fixed without
/// involving the compiler.
/// </remarks>
[Generator]
public sealed class DuxGenerator : IIncrementalGenerator
{
    internal const string TypesStep = "Types";
    internal const string ModuleStep = "Module";
    internal const string CompilationStep = "Compilation";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Models hold no symbols or syntax, so that they compare equal after unrelated edits, and output is reused.
        var types = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, _) => node is TypeDeclarationSyntax { BaseList: not null },
                static (context, cancellationToken) => ParseType(context, cancellationToken))
            .Where(static type => type is not null)
            .Select(static (type, _) => type!)
            .WithTrackingName(TypesStep);

        // Sorted, because the order of files differs between machines, and reducers of an action run in this order.
        var module = types
            .Collect()
            .Select(static (types, _) => new EquatableArray<TypeModel>(types.OrderBy(static type => type.Name, StringComparer.Ordinal)))
            .WithTrackingName(ModuleStep);

        var compilation = context.CompilationProvider
            .Select(static (compilation, cancellationToken) => CompilationModel.Create(compilation, cancellationToken))
            .WithTrackingName(CompilationStep);

        context.RegisterSourceOutput(module.Combine(compilation), static (context, source) =>
        {
            var (types, compilation) = source;
            if (compilation is null) return;

            if (types.Count > 0) context.AddSource("DuxModule.g.cs", TemplateRenderer.RenderModule(compilation, types));

            context.AddSource(
                "DuxServiceCollectionExtensions.g.cs",
                TemplateRenderer.RenderServiceCollectionExtensions(compilation, hasModule: types.Count > 0));
        });
    }

    private static TypeModel? ParseType(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol type) return null;

        // A partial type can have several declarations with a base list; only the first one counts.
        if (type.DeclaringSyntaxReferences.Length > 1)
        {
            var first = type.DeclaringSyntaxReferences
                .Select(reference => reference.GetSyntax(cancellationToken))
                .First(static node => node is TypeDeclarationSyntax { BaseList: not null });
            if (first != context.Node) return null;
        }

        return TypeParser.Parse(type, context.SemanticModel.Compilation);
    }
}
