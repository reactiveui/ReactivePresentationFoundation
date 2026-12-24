// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RPF.Reactive.Generators;

namespace RPF.Reactive.Tests;

/// <summary>Runs the observable generator directly to check its incremental behavior and the handler shapes it writes.</summary>
public sealed class ObservableGeneratorTests
{
    /// <summary>The trusted platform assemblies data key.</summary>
    private const string TrustedAssemblies = "TRUSTED_PLATFORM_ASSEMBLIES";

    /// <summary>The tracking name of the step that builds the generated sources.</summary>
    private const string SourcesStep = "RPFObservableSources";

    /// <summary>Fewer generated files than this means the generator did not find the WPF types.</summary>
    private const int MinimumFiles = 20;

    /// <summary>The contracts of the shape tests, compiled into an assembly that the generator observes by default.</summary>
    private const string ShapeContracts = """
        namespace System.Windows
        {
            public class DependencyObject { }
            public sealed class DependencyProperty { }
        }

        namespace Shapes
        {
            public delegate void ReferenceHandler(ref int value, ref bool handled);
            public delegate System.IntPtr HookHandler(System.IntPtr hwnd, int msg, ref bool handled);
            public delegate void ThreeHandler(int first, string second, double third);
            public delegate void SpanHandler(System.ReadOnlySpan<int> values);
            public delegate void OutHandler(out int value);
            public unsafe delegate void PointerHandler(int* value);

            public interface ISource
            {
                event System.EventHandler Changed;
            }

            public class Source
            {
                public event ReferenceHandler Reference { add { } remove { } }
                public event HookHandler Hook { add { } remove { } }
                public event ThreeHandler Three { add { } remove { } }
                public event SpanHandler Span { add { } remove { } }
                public event OutHandler Out { add { } remove { } }
                public event PointerHandler Pointer { add { } remove { } }
            }
        }
        """;

    /// <summary>Stand-ins for the RPF.Reactive helpers that the generated members call.</summary>
    private const string Helpers = """
        namespace RPF.Reactive
        {
            internal static class ObservableEvents
            {
                internal static System.IObservable<TArgs> Create<TSource, THandler, TArgs>(
                    TSource source, System.Func<System.IObserver<TArgs>, THandler> create, System.Action<TSource, THandler> add, System.Action<TSource, THandler> remove)
                    where TSource : class
                    where THandler : System.Delegate => throw null!;

                internal static System.IObservable<TArgs> CreateStatic<THandler, TArgs>(
                    System.Func<System.IObserver<TArgs>, THandler> create, System.Action<THandler> add, System.Action<THandler> remove)
                    where THandler : System.Delegate => throw null!;
            }

            internal static class ObservableProperties
            {
                internal static System.IObservable<T> Observe<T>(System.Windows.DependencyObject source, System.Windows.DependencyProperty property) => throw null!;
            }
        }

        namespace ReactiveUI.Primitives
        {
            public readonly struct RxVoid
            {
                public static RxVoid Default => default;
            }
        }
        """;

    /// <summary>An edit of the project's own source neither rebuilds nor changes the generated sources.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EditingTheProjectSourceReusesTheGeneratedSources()
    {
        var compilation = CSharpCompilation.Create("Consumer", [CSharpSyntaxTree.ParseText("internal sealed class First;")], PlatformReferences(), new(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ObservableMembersGenerator().AsSourceGenerator()],
            driverOptions: new(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));
        driver = driver.RunGenerators(compilation);
        var files = driver.GetRunResult().GeneratedTrees.Length;
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("internal sealed class Second;")));
        var result = driver.GetRunResult().Results[0];
        List<IncrementalStepRunReason> reasons = [];
        foreach (var step in result.TrackedSteps[SourcesStep])
        {
            foreach (var output in step.Outputs)
            {
                reasons.Add(output.Reason);
            }
        }

        await Assert.That(files).IsGreaterThan(MinimumFiles);
        await Assert.That(result.GeneratedSources.Length).IsEqualTo(files);
        await Assert.That(reasons).IsNotEmpty();
        await Assert.That(reasons.FindAll(static reason => reason != IncrementalStepRunReason.Cached)).IsEmpty();
    }

    /// <summary>Handlers that take arguments by reference, return a value or take more than two arguments are observed as tuples; interface events are observed through the interface.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GeneralHandlersAndInterfacesAreObserved()
    {
        var (text, errors) = Generate();

        await Assert.That(errors).IsEmpty();
        await Assert.That(text).Contains("global::System.IObservable<(int Value, bool Handled)> ObserveReference()");
        await Assert.That(text).Contains("static o => (ref int a0, ref bool a1) => o.OnNext((a0, a1))");
        await Assert.That(text).Contains("global::System.IObservable<(nint Hwnd, int Msg, bool Handled)> ObserveHook()");
        await Assert.That(text).Contains("{ o.OnNext((a0, a1, a2)); return default!; }");
        await Assert.That(text).Contains("global::System.IObservable<(int First, string Second, double Third)> ObserveThree()");
        await Assert.That(text).Contains("public static partial class ISourceObservables");
        await Assert.That(text).Contains("global::System.IObservable<global::System.EventArgs> ObserveChanged()");
    }

    /// <summary>Handlers whose values cannot be type arguments, or that must assign an <c>out</c> argument, have no observable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task UncarriableHandlersAreSkipped()
    {
        var (text, errors) = Generate();

        await Assert.That(errors).IsEmpty();
        await Assert.That(text).DoesNotContain("ObserveSpan");
        await Assert.That(text).DoesNotContain("ObserveOut");
        await Assert.That(text).DoesNotContain("ObservePointer");
    }

    /// <summary>Runs the generator over the shape contracts and compiles its output.</summary>
    /// <returns>The generated text and the compilation errors.</returns>
    private static (string Text, List<string> Errors) Generate()
    {
        // Only the runtime's own assemblies, without its WindowsBase facade, so that the contracts are the only WPF-shaped assembly.
        var runtime = Path.GetDirectoryName(typeof(object).Assembly.Location);
        List<MetadataReference> references = [];
        foreach (var path in ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator))
        {
            if (Path.GetDirectoryName(path) == runtime && Path.GetFileNameWithoutExtension(path) != "WindowsBase")
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }
        }

        var contracts = CSharpCompilation.Create(
            "WindowsBase",
            [CSharpSyntaxTree.ParseText(ShapeContracts)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
        using var image = new MemoryStream();
        var emitted = contracts.Emit(image);
        if (!emitted.Success)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, emitted.Diagnostics));
        }

        references.Add(MetadataReference.CreateFromImage(image.ToArray()));
        var consumer = CSharpCompilation.Create(
            "Consumer",
            [CSharpSyntaxTree.ParseText(Helpers, new(LanguageVersion.Preview))],
            references,
            new(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            [new ObservableMembersGenerator().AsSourceGenerator()],
            parseOptions: new(LanguageVersion.Preview));
        driver = driver.RunGeneratorsAndUpdateCompilation(consumer, out var output, out var diagnostics);
        List<string> trees = [];
        foreach (var tree in driver.GetRunResult().GeneratedTrees)
        {
            trees.Add(tree.ToString());
        }

        List<string> errors = [];
        foreach (var diagnostic in diagnostics)
        {
            errors.Add(diagnostic.ToString());
        }

        foreach (var diagnostic in output.GetDiagnostics())
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errors.Add(diagnostic.ToString());
            }
        }

        return (string.Join(Environment.NewLine, trees), errors);
    }

    /// <summary>Lists the assemblies of this process, which include the WPF assemblies the tests run on.</summary>
    /// <returns>The references.</returns>
    private static List<MetadataReference> PlatformReferences()
    {
        List<MetadataReference> references = [];
        foreach (var path in ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        return references;
    }
}
