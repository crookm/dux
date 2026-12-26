using System.Text;
using Dux.Generator.Models;
using Microsoft.CodeAnalysis.Text;
using Scriban;
using Scriban.Runtime;

namespace Dux.Generator;

/// <summary>
/// Renders the embedded Scriban templates.
/// </summary>
internal static class TemplateRenderer
{
    private static readonly Lazy<Template> ModuleTemplate = new(static () => Load("DuxModule.scriban"));
    private static readonly Lazy<Template> ServiceCollectionExtensionsTemplate = new(static () => Load("DuxServiceCollectionExtensions.scriban"));

    public static SourceText RenderModule(CompilationModel compilation, EquatableArray<TypeModel> types)
        => Render(ModuleTemplate.Value, new ScriptObject
        {
            ["module_name"] = compilation.ModuleName,
            ["states"] = types.SelectMany(static type => type.States).Distinct().ToArray(),
            ["handlers"] = types.Where(static type => type.NeedsInstance).Select(static type => type.Name).ToArray(),
            ["reducers"] = types.SelectMany(static type => type.Reducers).Select(static reducer => new ScriptObject
            {
                ["target"] = GetTarget(reducer.Target, reducer.IsStatic),
                ["method"] = reducer.Method,
                ["state"] = reducer.State,
                ["action"] = reducer.Action
            }).ToArray(),
            ["effects"] = types.SelectMany(static type => type.Effects).Select(static effect => new ScriptObject
            {
                ["target"] = GetTarget(effect.Target, effect.IsStatic),
                ["method"] = effect.Method,
                ["action"] = effect.Action,
                ["accepts_token"] = effect.AcceptsToken,
                ["result"] = effect.Result.ToString()
            }).ToArray()
        });

    public static SourceText RenderServiceCollectionExtensions(CompilationModel compilation, bool hasModule)
        => Render(ServiceCollectionExtensionsTemplate.Value, new ScriptObject
        {
            ["modules"] = (hasModule ? compilation.ReferencedModules.Append($"global::Dux.Generated.{compilation.ModuleName}") : compilation.ReferencedModules).ToArray(),
            ["define_embedded_attribute"] = !compilation.HasEmbeddedAttribute
        });

    private static string GetTarget(string type, bool isStatic) => isStatic ? type : $"services.GetRequiredService<{type}>()";

    private static SourceText Render(Template template, ScriptObject model)
    {
        var context = new TemplateContext { StrictVariables = true, LoopLimit = 0, LimitToString = 0, NewLine = "\n" };
        context.PushGlobal(model);
        return SourceText.From(template.Render(context), Encoding.UTF8);
    }

    private static Template Load(string name)
    {
        using var stream = typeof(TemplateRenderer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Template '{name}' is missing.");
        using var reader = new StreamReader(stream);

        var template = Template.Parse(reader.ReadToEnd().Replace("\r\n", "\n"), name);
        return template.HasErrors ? throw new InvalidOperationException(template.Messages.ToString()) : template;
    }
}
