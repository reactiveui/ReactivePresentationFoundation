// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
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
/// without it the WPF assemblies other than the ribbon and the themes are observed.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class ObservableMembersGenerator : IIncrementalGenerator
{
    /// <summary>The name of the step that reads the references of the compilation, for incremental tracking.</summary>
    internal const string ReferencesStep = "RPFObservedReferences";

    /// <summary>The name of the step that builds the generated sources, for incremental tracking.</summary>
    internal const string SourcesStep = "RPFObservableSources";

    /// <summary>The analyzer configuration key of the observed assembly list.</summary>
    private const string AssembliesKey = "build_property.RPFObservedAssemblies";

    /// <summary>The assemblies observed when the project names none: the WPF assemblies that declare public properties or events, except the ribbon and the themes.</summary>
    private const string DefaultAssemblies = "WindowsBase;PresentationCore;PresentationFramework;System.Xaml;ReachFramework;System.Printing;System.Windows.Input.Manipulations";

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var assemblies = context.AnalyzerConfigOptionsProvider.Select(static (options, _) => ReadAssemblies(options));

        // Only the references decide the output, so an edit of the project's own source reuses the cached sources.
        var references = context.CompilationProvider.Select(static (compilation, _) => ReferenceSet.From(compilation)).WithTrackingName(ReferencesStep);
        var sources = references.Combine(assemblies).Select(ObservableModelBuilder.Build).WithTrackingName(SourcesStep);
        context.RegisterSourceOutput(sources, AddSources);
    }

    /// <summary>Splits an assembly list separated by semicolons.</summary>
    /// <param name="value">The list.</param>
    /// <returns>The assembly names.</returns>
    internal static HashSet<string> SplitAssemblies(string value)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in value.Split([';'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (name.Trim() is { Length: > 0 } trimmed)
            {
                _ = names.Add(trimmed);
            }
        }

        return names;
    }

    /// <summary>Reads the observed assembly list from the project, as text so that equal lists compare equal.</summary>
    /// <param name="options">The analyzer configuration.</param>
    /// <returns>The assembly names separated by semicolons.</returns>
    private static string ReadAssemblies(AnalyzerConfigOptionsProvider options) =>
        options.GlobalOptions.TryGetValue(AssembliesKey, out var value) && !string.IsNullOrWhiteSpace(value) ? value : DefaultAssemblies;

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
