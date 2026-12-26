using Microsoft.CodeAnalysis;

namespace Dux.Generator.Tests;

public class MultipleAssembliesTests
{
    private const string App =
        """
        using Dux;
        using Microsoft.Extensions.DependencyInjection;

        public class AppReducer : IDuxReducer
        {
            public static Library.LibraryState On(Library.LibraryState state, Library.Increment action) => new(state.Value * 10);
        }

        public static class Test
        {
            public static object Run()
            {
                using var provider = new ServiceCollection().AddDux().BuildServiceProvider();
                provider.GetRequiredService<IDuxDispatcher>().Dispatch(new Library.Increment());
                return provider.GetRequiredService<IDuxStore<Library.LibraryState>>().Value.Value;
            }
        }
        """;

    private const string Contracts =
        """
        namespace Library;
        public record LibraryState(int Value = 1) : Dux.IDuxState;
        public record Increment : Dux.IDuxAction;
        """;

    private const string InternalReducer =
        """
        namespace Library;
        internal class LibraryReducer : Dux.IDuxReducer
        {
            internal static LibraryState On(LibraryState state, Increment action) => new(state.Value + 1);
        }
        """;

    [Fact]
    public void ReferencedModules_AreAdded()
    {
        var library = Compiler.Emit(Compiler.Generate(Compiler.CreateCompilation([Contracts, InternalReducer], "Library")));

        var output = Compiler.Generate(Compiler.CreateCompilation([App], references: [MetadataReference.CreateFromImage(library)]));

        // Both the reducer of the library and that of the app ran, in that order.
        Assert.Equal(20, Compiler.Run(output, library));
    }

    [Fact]
    public void StatesOfAssembliesWithoutTheGenerator_AreAddedByTheirReducers()
    {
        var library = Compiler.Emit(Compiler.CreateCompilation([Contracts], "Library"));

        var output = Compiler.Generate(Compiler.CreateCompilation([App], references: [MetadataReference.CreateFromImage(library)]));

        Assert.Equal(10, Compiler.Run(output, library));
    }

    [Fact]
    public void AddDux_IsNotAmbiguous_WhenInternalsOfAnotherAssemblyAreVisible()
    {
        const string visible = """[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Sample.App")]""";
        var library = Compiler.Emit(Compiler.Generate(Compiler.CreateCompilation([visible, Contracts, InternalReducer], "Library")));

        var output = Compiler.Generate(Compiler.CreateCompilation([App], references: [MetadataReference.CreateFromImage(library)]));

        Assert.Equal(20, Compiler.Run(output, library));
    }

    [Fact]
    public void ExistingEmbeddedAttribute_IsReused()
        => Compiler.Generate(
            Compiler.Counter,
            "namespace Microsoft.CodeAnalysis { internal sealed class EmbeddedAttribute : System.Attribute; }");
}
