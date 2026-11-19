// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Reactive.Generators;

/// <summary>
/// Generates a typed observable for every public dependency property, attached property, event and attached event of the WPF assemblies the
/// compilation references, built on ReactiveUI.Primitives and without reflection.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ObservableMembersGenerator : IIncrementalGenerator
{
    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var sources = context.CompilationProvider.Select(ObservableModelBuilder.Build);
        context.RegisterSourceOutput(sources, AddSources);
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
