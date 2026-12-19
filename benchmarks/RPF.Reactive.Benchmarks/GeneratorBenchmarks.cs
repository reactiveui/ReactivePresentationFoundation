// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RPF.Reactive.Generators;

namespace RPF.Reactive.Benchmarks;

/// <summary>
/// Measures the observable generator over the WPF assemblies of this process (WindowsBase, PresentationCore, PresentationFramework and the
/// assemblies they reference): a first run, and a run after an edit of the project's own source.
/// </summary>
public class GeneratorBenchmarks
{
    /// <summary>The trusted platform assemblies data key.</summary>
    private const string TrustedAssemblies = "TRUSTED_PLATFORM_ASSEMBLIES";

    /// <summary>The project compilation before the edit.</summary>
    private CSharpCompilation _first = null!;

    /// <summary>The project compilation after the edit.</summary>
    private CSharpCompilation _second = null!;

    /// <summary>The driver that has already run on one of the compilations.</summary>
    private GeneratorDriver _driver = null!;

    /// <summary>Whether the next incremental run uses the second compilation.</summary>
    private bool _useSecond;

    /// <summary>Builds the two compilations and warms a driver up on the first.</summary>
    [GlobalSetup]
    public void Setup()
    {
        List<MetadataReference> references = [];
        foreach (var path in ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        _first = CSharpCompilation.Create("Consumer", [CSharpSyntaxTree.ParseText("internal sealed class First;")], references, new(OutputKind.DynamicallyLinkedLibrary));
        _second = _first.AddSyntaxTrees(CSharpSyntaxTree.ParseText("internal sealed class Second;"));
        _driver = CreateDriver().RunGenerators(_first);
        if (_driver.GetRunResult().GeneratedTrees.IsEmpty)
        {
            throw new InvalidOperationException("The generator found no WPF types.");
        }
    }

    /// <summary>Runs the generator on a new driver, as a first build does.</summary>
    /// <returns>The number of generated files.</returns>
    [Benchmark]
    public int FirstRun() => CreateDriver().RunGenerators(_first).GetRunResult().GeneratedTrees.Length;

    /// <summary>Runs the generator again after an edit of the project's source, which keeps the references.</summary>
    /// <returns>The number of generated files.</returns>
    [Benchmark]
    public int RunAfterSourceEdit()
    {
        _useSecond = !_useSecond;
        _driver = _driver.RunGenerators(_useSecond ? _second : _first);
        return _driver.GetRunResult().GeneratedTrees.Length;
    }

    /// <summary>Creates a driver for the observable generator.</summary>
    /// <returns>The driver.</returns>
    private static CSharpGeneratorDriver CreateDriver() => CSharpGeneratorDriver.Create(new ObservableMembersGenerator());
}
