using Dux.Generator.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Dux.Generator;

/// <summary>
/// Turns a type into its model. Shared by the generator, which uses the model, and the analyzer, which uses the
/// diagnostics.
/// </summary>
internal sealed class TypeParser
{
    private readonly Compilation _compilation;
    private readonly Action<Diagnostic>? _report;

    private readonly List<string> _states = [];
    private readonly List<ReducerModel> _reducers = [];
    private readonly List<EffectModel> _effects = [];

    private TypeParser(Compilation compilation, Action<Diagnostic>? report)
    {
        _compilation = compilation;
        _report = report;
    }

    /// <summary>
    /// Creates the model of a type, or returns <see langword="null"/> if it contributes nothing.
    /// </summary>
    public static TypeModel? Parse(INamedTypeSymbol type, Compilation compilation, Action<Diagnostic>? report = null)
    {
        var isState = Implements(type, "IDuxState");
        var isReducer = Implements(type, "IDuxReducer");
        var isEffect = Implements(type, "IDuxEffect");
        if (!isState && !isReducer && !isEffect) return null;
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.IsAbstract) return null;

        var parser = new TypeParser(compilation, report);
        return parser.ParseCore(type, isState, isReducer, isEffect);
    }

    private TypeModel? ParseCore(INamedTypeSymbol type, bool isState, bool isReducer, bool isEffect)
    {
        if (GetReasonToIgnore(type) is { } reason)
        {
            Report(DuxDiagnostics.TypeIgnored, type, reason);
            return null;
        }

        if (isState)
        {
            if (IsConstructible(type)) _states.Add(GetName(type));
            else Report(DuxDiagnostics.StateNotConstructible, type);
        }

        if (isReducer || isEffect)
        {
            foreach (var method in GetHandlerCandidates(type))
            {
                if (isReducer) ParseReducer(type, method);
                if (isEffect) ParseEffect(type, method);
            }
        }

        if (_states.Count + _reducers.Count + _effects.Count == 0) return null;

        return new TypeModel(
            GetName(type),
            _reducers.Any(static reducer => !reducer.IsStatic) || _effects.Any(static effect => !effect.IsStatic),
            new EquatableArray<string>(_states.Distinct()),
            new EquatableArray<ReducerModel>(_reducers),
            new EquatableArray<EffectModel>(_effects));
    }

    private void ParseReducer(INamedTypeSymbol type, IMethodSymbol method)
    {
        if (method.Parameters is not [var stateParameter, ..] || !Implements(stateParameter.Type, "IDuxState")) return;

        var returnsState = _compilation.ClassifyConversion(method.ReturnType, stateParameter.Type) is { IsImplicit: true };
        var takesAction = method.Parameters.Length == 2 && IsAction(method.Parameters[1].Type);

        if (!returnsState && !takesAction) return;

        var isAccessible = _compilation.IsSymbolAccessibleWithin(method, _compilation.Assembly);
        if (!takesAction && !isAccessible) return;

        var reason =
            !isAccessible ? "it is not public or internal"
            : method.IsGenericMethod ? "it is generic"
            : method.Parameters.Any(static parameter => parameter.RefKind != RefKind.None) ? "it has parameters passed by reference"
            : !takesAction ? "it does not have exactly two parameters, a state and an IDuxAction"
            : !returnsState ? $"it does not return '{stateParameter.Type.Name}'"
            : stateParameter.Type is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: false } ? "its state is not a concrete class"
            : null;

        if (reason is not null)
        {
            Report(DuxDiagnostics.ReducerIgnored, method, reason);
            return;
        }

        var state = (INamedTypeSymbol)stateParameter.Type;

        if (!SymbolEqualityComparer.Default.Equals(state.ContainingAssembly, _compilation.Assembly))
        {
            if (!IsConstructible(state))
            {
                Report(DuxDiagnostics.ReducerIgnored, method, $"'{state.Name}' has no accessible parameterless constructor, or has required members");
                return;
            }

            _states.Add(GetName(state));
        }

        _reducers.Add(new ReducerModel(GetName(type), GetName(method), method.IsStatic, GetName(state), GetName(method.Parameters[1].Type)));
    }

    private void ParseEffect(INamedTypeSymbol type, IMethodSymbol method)
    {
        if (method.Parameters is not [var actionParameter, ..] || !IsAction(actionParameter.Type)) return;

        var acceptsToken = method.Parameters.Length == 2 && IsCancellationToken(method.Parameters[1].Type);
        var hasValidParameters = method.Parameters.Length == 1 || acceptsToken;
        var result = GetEffectResult(method);

        var isAccessible = _compilation.IsSymbolAccessibleWithin(method, _compilation.Assembly);
        if (!isAccessible && !(hasValidParameters && result is EffectResult.Task or EffectResult.ValueTask)) return;

        var reason =
            !isAccessible ? "it is not public or internal"
            : method.IsGenericMethod ? "it is generic"
            : method.Parameters.Any(static parameter => parameter.RefKind != RefKind.None) ? "it has parameters passed by reference"
            : !hasValidParameters ? "its only parameters may be an action and a CancellationToken"
            : method is { IsAsync: true, ReturnsVoid: true } ? "it is async void, which loses exceptions; return a Task instead"
            : result is null ? "it does not return Task, ValueTask or void"
            : null;

        if (reason is not null)
        {
            Report(DuxDiagnostics.EffectIgnored, method, reason);
            return;
        }

        _effects.Add(new EffectModel(GetName(type), GetName(method), method.IsStatic, GetName(actionParameter.Type), acceptsToken, result!.Value));
    }

    /// <summary>
    /// Gets the methods of a type, base classes first. Methods of a base class that is registered in its own right are
    /// not repeated, nor are inherited static methods, as those would run once per derived class.
    /// </summary>
    private IEnumerable<IMethodSymbol> GetHandlerCandidates(INamedTypeSymbol type)
    {
        var levels = new Stack<IMethodSymbol[]>();
        var overridden = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

        for (var current = type; current is { SpecialType: SpecialType.None }; current = current.BaseType)
        {
            var isInherited = !ReferenceEquals(current, type);
            if (isInherited && !current.IsAbstract && (Implements(current, "IDuxReducer") || Implements(current, "IDuxEffect"))) break;

            levels.Push(
            [
                .. current.GetMembers()
                    .OfType<IMethodSymbol>()
                    .Where(method => method is { MethodKind: MethodKind.Ordinary, IsImplicitlyDeclared: false })
                    .Where(method => !(isInherited && method.IsStatic))
            ]);

            foreach (var method in levels.Peek())
            {
                if (method.OverriddenMethod is { } baseMethod) overridden.Add(baseMethod);
            }
        }

        return levels.SelectMany(static methods => methods).Where(method => !overridden.Contains(method));
    }

    private string? GetReasonToIgnore(INamedTypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Struct) return "it is not a class";

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.IsFileLocal) return "it is local to a file";
            if (current.TypeParameters.Length > 0) return "it is generic; make it abstract and derive a class with concrete type arguments";
        }

        return _compilation.IsSymbolAccessibleWithin(type, _compilation.Assembly) ? null : "it is not public or internal";
    }

    private bool IsConstructible(INamedTypeSymbol type)
    {
        var constructor = type.InstanceConstructors
            .Where(constructor => _compilation.IsSymbolAccessibleWithin(constructor, _compilation.Assembly))
            .Where(static constructor => constructor.Parameters.All(static parameter => parameter.IsOptional || parameter.IsParams))
            .OrderBy(static constructor => constructor.Parameters.Length)
            .FirstOrDefault();

        if (constructor is null) return false;
        if (constructor.GetAttributes().Any(static attribute => attribute.AttributeClass?.Name == "SetsRequiredMembersAttribute")) return true;

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers().Any(static member => member is IPropertySymbol { IsRequired: true } or IFieldSymbol { IsRequired: true })) return false;
        }

        return true;
    }

    private static EffectResult? GetEffectResult(IMethodSymbol method)
    {
        if (method.ReturnsVoid) return EffectResult.Void;
        if (!IsInNamespace(method.ReturnType, "Tasks", "Threading", "System")) return null;

        return method.ReturnType switch
        {
            { Name: "Task" } => EffectResult.Task,
            INamedTypeSymbol { Name: "ValueTask", IsGenericType: false } => EffectResult.ValueTask,
            INamedTypeSymbol { Name: "ValueTask", IsGenericType: true } => EffectResult.GenericValueTask,
            _ => null
        };
    }

    private static bool IsAction(ITypeSymbol type)
        => IsDuxInterface(type, "IDuxAction")
           || Implements(type, "IDuxAction")
           || (type is ITypeParameterSymbol parameter && parameter.ConstraintTypes.Any(IsAction));

    private static bool IsCancellationToken(ITypeSymbol type)
        => type.Name == "CancellationToken" && IsInNamespace(type, "Threading", "System");

    private static bool Implements(ITypeSymbol type, string name)
    {
        foreach (var candidate in type.AllInterfaces)
        {
            if (IsDuxInterface(candidate, name)) return true;
        }

        return false;
    }

    private static bool IsDuxInterface(ITypeSymbol type, string name) => type.Name == name && IsInNamespace(type, "Dux");

    /// <param name="type">The type to check.</param>
    /// <param name="names">The parts of the namespace, innermost first.</param>
    private static bool IsInNamespace(ITypeSymbol type, params string[] names)
    {
        var current = type.ContainingNamespace;
        foreach (var name in names)
        {
            if (current?.Name != name) return false;
            current = current.ContainingNamespace;
        }

        return current is { IsGlobalNamespace: true };
    }

    private static string GetName(ITypeSymbol type) => type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static string GetName(IMethodSymbol method)
        => SyntaxFacts.GetKeywordKind(method.Name) == SyntaxKind.None ? method.Name : $"@{method.Name}";

    private void Report(DiagnosticDescriptor descriptor, ISymbol symbol, string? reason = null)
        => _report?.Invoke(Diagnostic.Create(
            descriptor,
            symbol.Locations.FirstOrDefault(),
            symbol.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat),
            reason));
}