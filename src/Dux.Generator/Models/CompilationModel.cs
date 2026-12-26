using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Dux.Generator.Models;

/// <summary>
/// What the generator needs to know about the compilation as a whole.
/// </summary>
/// <param name="ModuleName">The name of the module class to generate.</param>
/// <param name="ReferencedModules">The fully qualified names of modules in referenced assemblies.</param>
/// <param name="HasEmbeddedAttribute">Whether something else already defines the attribute.</param>
internal sealed record CompilationModel(
    string ModuleName,
    EquatableArray<string> ReferencedModules,
    bool HasEmbeddedAttribute)
{
    /// <summary>
    /// Creates the model, or returns <see langword="null"/> if the Dux package itself is not referenced.
    /// </summary>
    public static CompilationModel? Create(Compilation compilation, CancellationToken cancellationToken)
    {
        if (compilation.GetTypeByMetadataName("Dux.Infrastructure.DuxModuleAttribute") is not { } moduleAttribute) return null;

        var modules = new List<string>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Avoids decoding the attributes of the whole framework.
            if (!assembly.Modules.Any(static module => module.ReferencedAssemblies.Any(static reference => reference.Name == "Dux"))) continue;

            foreach (var attribute in assembly.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, moduleAttribute) &&
                    attribute.ConstructorArguments is [{ Value: INamedTypeSymbol module }])
                {
                    modules.Add(module.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
                }
            }
        }

        modules.Sort(StringComparer.Ordinal);

        return new CompilationModel(
            GetModuleName(compilation.AssemblyName),
            new EquatableArray<string>(modules),
            compilation.Assembly.GetTypeByMetadataName("Microsoft.CodeAnalysis.EmbeddedAttribute") is not null);
    }

    private static string GetModuleName(string? assemblyName)
    {
        var identifier = string.Concat((assemblyName ?? "").Select(static c => SyntaxFacts.IsIdentifierPartCharacter(c) ? c : '_'));
        return $"DuxModule_{identifier}";
    }
}
