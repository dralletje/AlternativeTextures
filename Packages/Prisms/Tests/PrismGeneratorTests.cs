using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Prisms;

namespace Tests;

static class GeneratorHarness
{
    public static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview);

    static readonly ImmutableArray<MetadataReference> References =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path)),
    ];

    public static CSharpCompilation CreateCompilation(string source, params MetadataReference[] extraReferences) =>
        CSharpCompilation.Create(
            $"Input{Guid.NewGuid():N}",
            [CSharpSyntaxTree.ParseText(source, ParseOptions, path: "Input.cs")],
            [.. References, .. extraReferences],
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );

    public static GeneratorDriver CreateDriver(bool trackSteps = false) =>
        CSharpGeneratorDriver.Create(
            [new PrismGenerator().AsSourceGenerator()],
            parseOptions: ParseOptions,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: trackSteps)
        );

    public static (Compilation Output, ImmutableArray<Diagnostic> GeneratorDiagnostics, GeneratorRunResult Result) Run(
        Compilation compilation
    )
    {
        var driver = CreateDriver().RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        return (output, diagnostics, driver.GetRunResult().Results.Single());
    }

    public static void AssertNoErrors(IEnumerable<Diagnostic> diagnostics)
    {
        var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors));
    }

    /// Emit, load and call the static string method <c>Probe.Run()</c> of the compilation
    public static string? RunProbe(Compilation compilation)
    {
        using var stream = new MemoryStream();
        var emit = compilation.Emit(stream);
        AssertNoErrors(emit.Diagnostics);
        stream.Position = 0;

        var context = new AssemblyLoadContext(null, isCollectible: true);
        try
        {
            var assembly = context.LoadFromStream(stream);
            var probe = assembly.GetTypes().Single(t => t.Name == "Probe");
            return (string?)probe.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null);
        }
        finally
        {
            context.Unload();
        }
    }
}

public class PrismGeneratorTests
{
    /// Mirrors how the mod uses the generator in GridMenu.cs: a [Prism] record nested in a
    /// record nested in an internal class, wrapping an enum from somewhere else.
    const string NestedSource = """
        namespace MyNamespace.Nested;

        public class VerticalScrollbar
        {
            public enum FocusElement { UpArrow, Thumb, DownArrow }
        }

        internal class GridMenu
        {
            public abstract record FocusElement
            {
                [Dral.Optics.Generate.Prism]
                public record InScrollbar(VerticalScrollbar.FocusElement focusElement) : FocusElement { }

                public record InGrid((int column, int row) Element) : FocusElement;
            }
        }

        public static class Probe
        {
            public static string Run()
            {
                Dral.Optics.IPrism<GridMenu.FocusElement, VerticalScrollbar.FocusElement> prism =
                    GridMenu.FocusElement.InScrollbar.Prism;

                var outer = prism.Upcast(VerticalScrollbar.FocusElement.Thumb);
                if (outer is not GridMenu.FocusElement.InScrollbar)
                    return "Upcast produced " + outer;
                if (!prism.TryDowncast(outer, out var inner) || inner != VerticalScrollbar.FocusElement.Thumb)
                    return "Round trip failed: " + inner;
                if (prism.TryDowncast(new GridMenu.FocusElement.InGrid((1, 2)), out _))
                    return "Downcast of another variant succeeded";
                return "ok";
            }
        }
        """;

    [Fact]
    public void NestedRecord_GeneratesCompilingCode()
    {
        var (output, generatorDiagnostics, result) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(NestedSource));

        Assert.Empty(generatorDiagnostics);
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));

        var generated = result.GeneratedSources.Single(s => s.HintName.Contains("InScrollbar")).SourceText.ToString();
        Assert.Contains("#nullable enable", generated);
        Assert.Contains("namespace MyNamespace.Nested;", generated);
        Assert.Contains("internal static class GridMenu_FocusElement_InScrollbar_PrismExtensions", generated);
        Assert.Contains("[global::System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out", generated);
        Assert.DoesNotContain("OpticsExtensions2", generated);
    }

    [Fact]
    public void NestedRecord_RoundTrips()
    {
        var (output, _, _) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(NestedSource));
        Assert.Equal("ok", GeneratorHarness.RunProbe(output));
    }

    [Fact]
    public void GlobalNamespace_IsSupported()
    {
        var source = """
            public abstract record Shape
            {
                [Dral.Optics.Generate.Prism]
                public record Circle(float Radius) : Shape;

                public record Square(float Side) : Shape;
            }

            public static class Probe
            {
                public static string Run()
                {
                    var prism = Shape.Circle.Prism;
                    return prism.TryDowncast(prism.Upcast(2f), out var radius) && radius == 2f
                        && !prism.TryDowncast(new Shape.Square(1f), out _)
                        ? "ok"
                        : "fail";
                }
            }
            """;
        var (output, generatorDiagnostics, result) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(source));

        Assert.Empty(generatorDiagnostics);
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));
        var generated = result.GeneratedSources.Single(s => s.HintName.Contains("Circle")).SourceText.ToString();
        Assert.DoesNotContain("namespace", generated);
        Assert.Equal("ok", GeneratorHarness.RunProbe(output));
    }

    [Theory]
    [InlineData("@P public record struct Target(int Value);", "Target")]
    [InlineData("public record Base; @P public record Target<T>(T Value) : Base;", "Target<T>")]
    [InlineData(
        "public class Base; @P public class Target(int Value) : Base { public void Deconstruct(out int value) => value = Value; }",
        "Target"
    )]
    [InlineData("@P public record Target(int Value);", "Target")]
    [InlineData("public abstract record Base; @P public abstract record Target(int Value) : Base;", "Target")]
    [InlineData("public record Base; @P public record Target(int A, int B) : Base;", "Target")]
    [InlineData("public class Outer { private record Base; @P private record Target(int Value) : Base; }", "Outer.Target")]
    public void UnsupportedTargets_ReportDiagnosticInsteadOfCode(string declaration, string name)
    {
        var source = $$"""
            namespace Unsupported;
            {{declaration.Replace("@P", "[Dral.Optics.Generate.Prism]")}}
            """;
        var (output, generatorDiagnostics, result) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(source));

        var diagnostic = Assert.Single(generatorDiagnostics);
        Assert.Equal("PRISM001", diagnostic.Id);
        Assert.Contains($"{name}'", diagnostic.GetMessage());
        Assert.Equal("Input.cs", diagnostic.Location.GetLineSpan().Path);
        Assert.Equal(1, diagnostic.Location.GetLineSpan().StartLinePosition.Line);

        Assert.DoesNotContain(result.GeneratedSources, s => s.HintName.Contains("Target"));
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void TwoAssembliesUsingTheGenerator_DoNotConflict()
    {
        var (library, libraryDiagnostics, _) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                """
                namespace Library;
                public abstract record Result
                {
                    [Dral.Optics.Generate.Prism]
                    public record Ok(int Value) : Result;
                }
                """
            )
        );
        Assert.Empty(libraryDiagnostics);
        GeneratorHarness.AssertNoErrors(library.GetDiagnostics(TestContext.Current.CancellationToken));

        var (consumer, consumerDiagnostics, _) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(NestedSource, library.ToMetadataReference())
        );
        Assert.Empty(consumerDiagnostics);
        GeneratorHarness.AssertNoErrors(consumer.GetDiagnostics(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void UnrelatedEdit_IsCached()
    {
        var compilation = GeneratorHarness.CreateCompilation(NestedSource)
            .AddSyntaxTrees(CSharpSyntaxTree.ParseText("class Unrelated { }", GeneratorHarness.ParseOptions, path: "Unrelated.cs"));

        var driver = GeneratorHarness.CreateDriver(trackSteps: true).RunGenerators(compilation, TestContext.Current.CancellationToken);

        var unrelated = compilation.SyntaxTrees.Single(t => t.FilePath == "Unrelated.cs");
        var edited = compilation.ReplaceSyntaxTree(
            unrelated,
            CSharpSyntaxTree.ParseText("class Unrelated { int x; }", GeneratorHarness.ParseOptions, path: "Unrelated.cs")
        );
        driver = driver.RunGenerators(edited, TestContext.Current.CancellationToken);

        var result = driver.GetRunResult().Results.Single();
        var outputs = result.TrackedSteps[PrismGenerator.TrackingName].SelectMany(step => step.Outputs).ToList();
        Assert.NotEmpty(outputs);
        Assert.All(
            outputs,
            output => Assert.True(
                output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                $"Expected the model to be cached, was {output.Reason}"
            )
        );

        var sourceOutputs = result.TrackedOutputSteps.SelectMany(kv => kv.Value).SelectMany(step => step.Outputs).ToList();
        Assert.All(sourceOutputs, output => Assert.Equal(IncrementalStepRunReason.Cached, output.Reason));
    }

    [Fact]
    public void EditToTheTarget_IsNotCached()
    {
        var compilation = GeneratorHarness.CreateCompilation(NestedSource);
        var driver = GeneratorHarness.CreateDriver(trackSteps: true).RunGenerators(compilation, TestContext.Current.CancellationToken);

        var tree = compilation.SyntaxTrees.Single();
        var edited = compilation.ReplaceSyntaxTree(
            tree,
            CSharpSyntaxTree.ParseText(
                NestedSource.Replace("InScrollbar(VerticalScrollbar.FocusElement focusElement)", "InScrollbar(int focusElement)")
                    .Replace("VerticalScrollbar.FocusElement> prism", "int> prism")
                    .Replace("prism.Upcast(VerticalScrollbar.FocusElement.Thumb)", "prism.Upcast(1)")
                    .Replace("inner != VerticalScrollbar.FocusElement.Thumb", "inner != 1"),
                GeneratorHarness.ParseOptions,
                path: "Input.cs"
            )
        );
        driver = driver.RunGenerators(edited, TestContext.Current.CancellationToken);

        var result = driver.GetRunResult().Results.Single();
        var outputs = result.TrackedSteps[PrismGenerator.TrackingName].SelectMany(step => step.Outputs).ToList();
        Assert.Contains(outputs, output => output.Reason == IncrementalStepRunReason.Modified);
        Assert.Contains(
            "global::Dral.Optics.IPrism<global::MyNamespace.Nested.GridMenu.FocusElement, int>",
            result.GeneratedSources.Single(s => s.HintName.Contains("InScrollbar")).SourceText.ToString()
        );
    }

    /// What the Dral.Optics package provides
    static MetadataReference PublicPrismInterface()
    {
        var compilation = GeneratorHarness.CreateCompilation(
            """
            namespace Dral.Optics;
            public interface IPrism<Outer, Inner>
            {
                bool TryDowncast(Outer outer, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out Inner inner);
                Outer Upcast(Inner inner);
            }
            """
        );
        GeneratorHarness.AssertNoErrors(compilation.GetDiagnostics(TestContext.Current.CancellationToken));
        return compilation.ToMetadataReference();
    }

    [Fact]
    public void WithoutThePackage_EmitsItsOwnInternalIPrism()
    {
        var (output, diagnostics, result) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(NestedSource));
        Assert.Empty(diagnostics);
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));

        Assert.Contains(result.GeneratedSources, s => s.HintName == "Dral.Optics.IPrism.g.cs");
        var prism = output.GetTypeByMetadataName(PrismGenerator.PrismInterfaceMetadataName)!;
        Assert.Equal(Accessibility.Internal, prism.DeclaredAccessibility);
    }

    [Fact]
    public void WithThePackage_UsesItsPublicIPrism()
    {
        var package = PublicPrismInterface();
        var (output, diagnostics, result) = GeneratorHarness.Run(GeneratorHarness.CreateCompilation(NestedSource, package));
        Assert.Empty(diagnostics);
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));

        Assert.DoesNotContain(result.GeneratedSources, s => s.HintName == "Dral.Optics.IPrism.g.cs");

        /// The generated prism implements the package's interface, not some local copy
        var prismType = output
            .GetSymbolsWithName("PrismImpl", SymbolFilter.Type, TestContext.Current.CancellationToken)
            .OfType<INamedTypeSymbol>()
            .Single();
        var implemented = prismType.AllInterfaces.Single(i => i.Name == "IPrism");
        Assert.Equal("Dral.Optics.IPrism<Outer, Inner>", implemented.OriginalDefinition.ToDisplayString());
        Assert.False(SymbolEqualityComparer.Default.Equals(implemented.ContainingAssembly, output.Assembly));
    }

    [Fact]
    public void WithThePackage_PrismsFromTwoAssembliesShareOneInterface()
    {
        var package = PublicPrismInterface();
        var (library, libraryDiagnostics, _) = GeneratorHarness.Run(
            GeneratorHarness.CreateCompilation(
                """
                namespace Library;
                public abstract record Result
                {
                    [Dral.Optics.Generate.Prism]
                    public record Ok(int Value) : Result;
                }
                public static class Prisms
                {
                    public static Dral.Optics.IPrism<Result, int> Ok => Result.Ok.Prism;
                }
                """,
                package
            )
        );
        Assert.Empty(libraryDiagnostics);
        GeneratorHarness.AssertNoErrors(library.GetDiagnostics(TestContext.Current.CancellationToken));

        /// The consumer can use the library's prism through the shared interface
        var consumer = GeneratorHarness.CreateCompilation(
            """
            public static class Consumer
            {
                public static bool IsOk(Library.Result result) =>
                    Library.Prisms.Ok.TryDowncast(result, out _);
            }
            """,
            package,
            library.ToMetadataReference()
        );
        var (output, diagnostics, _) = GeneratorHarness.Run(consumer);
        Assert.Empty(diagnostics);
        GeneratorHarness.AssertNoErrors(output.GetDiagnostics(TestContext.Current.CancellationToken));
    }
}
