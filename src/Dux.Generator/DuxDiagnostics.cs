using Microsoft.CodeAnalysis;

namespace Dux.Generator;

internal static class DuxDiagnostics
{
    private const string Category = "Dux";

    public static readonly DiagnosticDescriptor StateNotConstructible = new(
        "DUX001",
        "State cannot be created",
        "State '{0}' needs an accessible parameterless constructor and no required members, so that its initial value can be created",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor TypeIgnored = new(
        "DUX002",
        "Type is ignored by Dux",
        "'{0}' is ignored by Dux because {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor ReducerIgnored = new(
        "DUX003",
        "Method is not used as a reducer",
        "'{0}' looks like a reducer but is ignored because {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor EffectIgnored = new(
        "DUX004",
        "Method is not used as an effect",
        "'{0}' looks like an effect but is ignored because {1}",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
