// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Reactive.Generators;

/// <summary>
/// Generates a typed observable for every public dependency property, attached property, event and attached event of the WPF assemblies the
/// compilation references, built on ReactiveUI.Primitives and without reflection.
/// </summary>
/// <remarks>
/// The MSBuild property <c>RPFObservedAssemblies</c>, made visible to the compiler, lists the observed assemblies separated by semicolons;
/// without it the core WPF assemblies are observed.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class ObservableMembersGenerator : IIncrementalGenerator
{
    /// <summary>The analyzer configuration key of the observed assembly list.</summary>
    private const string AssembliesKey = "build_property.RPFObservedAssemblies";

    /// <summary>The assemblies observed when the project names none.</summary>
    private static readonly ImmutableArray<string> DefaultAssemblies = ["WindowsBase", "PresentationCore", "PresentationFramework"];

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var assemblies = context.AnalyzerConfigOptionsProvider.Select(static (options, _) => ReadAssemblies(options));
        var sources = context.CompilationProvider.Combine(assemblies).Select(ObservableModelBuilder.Build);
        context.RegisterSourceOutput(sources, AddSources);
    }

    /// <summary>Reads the observed assembly list from the project.</summary>
    /// <param name="options">The analyzer configuration.</param>
    /// <returns>The assembly names.</returns>
    private static ImmutableArray<string> ReadAssemblies(AnalyzerConfigOptionsProvider options)
    {
        if (!options.GlobalOptions.TryGetValue(AssembliesKey, out var value) || string.IsNullOrWhiteSpace(value))
        {
            return DefaultAssemblies;
        }

        var builder = ImmutableArray.CreateBuilder<string>();
        foreach (var name in value.Split([';'], StringSplitOptions.RemoveEmptyEntries))
        {
            builder.Add(name.Trim());
        }

        return builder.ToImmutable();
    }

    /// <summary>Adds the generated files to the compilation.</summary>
    /// <param name="output">The output context.</param>
    /// <param name="generated">The generated files.</param>
    private static void AddSources(SourceProductionContext output, GeneratedSources generated)
    {
        foreach (var file in generated.Files)
        {
            output.AddSource(file.HintName, SourceText.From(file.Text, System.Text.Encoding.UTF8));
        }
    }
}
