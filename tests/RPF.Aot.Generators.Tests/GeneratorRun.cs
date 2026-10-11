// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Aot.Generators.Tests;

/// <summary>Runs the production generator against minimal framework contracts and compiles its output.</summary>
internal static class GeneratorRun
{
    /// <summary>The trusted platform assemblies data key.</summary>
    private const string TrustedAssemblies = "TRUSTED_PLATFORM_ASSEMBLIES";

    /// <summary>The name of the consumer assembly.</summary>
    private const string ConsumerName = "GeneratorConsumer";

    /// <summary>The name of the contracts assembly.</summary>
    private const string ContractsName = "GeneratorContracts";

    /// <summary>Runs the generator and compiles the generated source together with the consumer source.</summary>
    /// <param name="source">The application declarations.</param>
    /// <param name="contractSource">The framework contracts the consumer compiles against.</param>
    /// <returns>The generated source and the compilation errors.</returns>
    internal static Result Generate(string source, string contractSource)
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(CreateContractsReference(contractSource, references));
        var compilation = CSharpCompilation.Create(
            ConsumerName,
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new RuntimeRegistrationGenerator().AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);
        List<string> trees = [];
        foreach (var tree in driver.GetRunResult().GeneratedTrees)
        {
            trees.Add(tree.ToString());
        }

        List<string> errors = [];
        AddErrors(errors, output.GetDiagnostics());
        AddErrors(errors, diagnostics);
        return new(string.Join(Environment.NewLine, trees), string.Join(Environment.NewLine, errors));
    }

    /// <summary>Compiles the framework contracts into an in-memory reference.</summary>
    /// <param name="source">The contract declarations.</param>
    /// <param name="references">The platform references.</param>
    /// <returns>A metadata reference to the contracts.</returns>
    private static PortableExecutableReference CreateContractsReference(string source, List<MetadataReference> references)
    {
        var contracts = CSharpCompilation.Create(
            ContractsName,
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        using var stream = new MemoryStream();
        var result = contracts.Emit(stream);
        return result.Success
            ? MetadataReference.CreateFromImage(stream.ToArray())
            : throw new InvalidOperationException(string.Join(Environment.NewLine, result.Diagnostics));
    }

    /// <summary>Adds the error diagnostics to the list.</summary>
    /// <param name="errors">The collected messages.</param>
    /// <param name="diagnostics">The diagnostics to scan.</param>
    private static void AddErrors(List<string> errors, IEnumerable<Diagnostic> diagnostics)
    {
        foreach (var diagnostic in diagnostics)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errors.Add(diagnostic.ToString());
            }
        }
    }

    /// <summary>The generated source and the errors found while compiling it.</summary>
    /// <param name="Source">The generated source files joined together.</param>
    /// <param name="Errors">The compilation errors joined together, or an empty string.</param>
    internal readonly record struct Result(string Source, string Errors);
}
