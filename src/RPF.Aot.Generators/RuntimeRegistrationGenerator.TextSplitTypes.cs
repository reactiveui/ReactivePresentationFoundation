// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers exact types whose constructors can be used by text splitting.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Registers discovery of declared and directly constructed text element subtypes.</summary>
    /// <param name="context">The generator initialization context.</param>
    /// <param name="types">Source-declared type symbols.</param>
    private static void InitializeTextSplitTypeRegistrations(
        in IncrementalGeneratorInitializationContext context,
        IncrementalValueProvider<ImmutableArray<INamedTypeSymbol?>> types)
    {
        var constructions = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            FindTextSplitConstruction)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(types).Combine(constructions), static (output, input) =>
            GenerateTextSplitRegistrations(output, input.Left.Left, input.Left.Right, input.Right));
    }

    /// <summary>Finds a directly constructed exact text element subtype.</summary>
    /// <param name="syntax">The syntax and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The exact constructed type and location, if relevant.</returns>
    private static StaticMemberOwner? FindTextSplitConstruction(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        return compilation.GetTypeByMetadataName("RPF.TextElementSplitTypeRegistry") is not null &&
            syntax.SemanticModel.GetTypeInfo(syntax.Node, cancellationToken).Type is INamedTypeSymbol type &&
            IsTextSplitSubtype(compilation, type) ? new(type, syntax.Node.GetLocation()) : null;
    }

    /// <summary>Tests a concrete class against the framework's actual run and span contracts.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="type">The candidate subtype.</param>
    /// <returns>Whether the type can be an exact split runtime type.</returns>
    private static bool IsTextSplitSubtype(Compilation compilation, INamedTypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Class || type.IsAbstract ||
            compilation.GetTypeByMetadataName("System.Windows.Documents.Run") is not { } run ||
            compilation.GetTypeByMetadataName("System.Windows.Documents.Span") is not { } span)
        {
            return false;
        }

        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, run) || SymbolEqualityComparer.Default.Equals(current, span))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits safe exact-type registrations for source declarations and direct constructions.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="types">The declared source types.</param>
    /// <param name="constructions">The directly constructed exact types.</param>
    private static void GenerateTextSplitRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<INamedTypeSymbol?> types,
        ImmutableArray<StaticMemberOwner?> constructions)
    {
        var registry = FindTextSplitRegistry(compilation);
        if (registry is null)
        {
            return;
        }

        var candidates = CollectTextSplitCandidates(compilation, types, constructions);
        if (candidates.IsDefaultOrEmpty)
        {
            return;
        }

        var resolvedRegistry = ResolveRegistrationTypes(compilation, [registry]);
        if (resolvedRegistry.Count != 1 || resolvedRegistry[0] is not { } resolved || !SameRuntimeType(registry, resolved))
        {
            context.ReportDiagnostic(Diagnostic.Create(ExplicitRegistrationRequired, candidates[0]!.Location, registry.ToDisplayString(), "RPF.TextElementSplitTypeRegistry.Register(typeof(T))"));
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.TextElementSplitTypeRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        AppendTextSplitSource(context, compilation, registrations);
    }

    /// <summary>Finds the matching framework registry and text element contracts.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The registry, or null if the contracts are unavailable.</returns>
    private static INamedTypeSymbol? FindTextSplitRegistry(Compilation compilation)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.TextElementSplitTypeRegistry");
        var run = compilation.GetTypeByMetadataName("System.Windows.Documents.Run");
        var span = compilation.GetTypeByMetadataName("System.Windows.Documents.Span");
        return registry is { IsStatic: true, DeclaredAccessibility: Accessibility.Public } && run is not null && span is not null &&
            SymbolEqualityComparer.Default.Equals(registry.ContainingAssembly, run.ContainingAssembly) &&
            SymbolEqualityComparer.Default.Equals(registry.ContainingAssembly, span.ContainingAssembly) && HasStaticMemberRegistration(registry)
            ? registry
            : null;
    }

    /// <summary>Combines declared subtypes with direct construction sites.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="types">The declared source types.</param>
    /// <param name="constructions">The directly constructed exact types.</param>
    /// <returns>The candidate types and locations.</returns>
    private static ImmutableArray<StaticMemberOwner?> CollectTextSplitCandidates(
        Compilation compilation,
        ImmutableArray<INamedTypeSymbol?> types,
        ImmutableArray<StaticMemberOwner?> constructions)
    {
        var candidates = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var type in types)
        {
            if (type is not null && IsTextSplitSubtype(compilation, type))
            {
                foreach (var location in type.Locations)
                {
                    if (location.IsInSource)
                    {
                        candidates.Add(new(type, location));
                        break;
                    }
                }
            }
        }

        candidates.AddRange(constructions);
        return candidates.ToImmutable();
    }

    /// <summary>Writes a module initializer for the resolved split types.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registrations">The resolved type names.</param>
    private static void AppendTextSplitSource(in SourceProductionContext context, Compilation compilation, System.Collections.Generic.List<string> registrations)
    {
        var className = new StringBuilder("RpfGeneratedTextSplitRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        foreach (var name in registrations)
        {
            _ = source.Append("        global::RPF.TextElementSplitTypeRegistry.Register(typeof(").Append(name).Append("));\n");
        }

        _ = source.Append("    }\n}\n");
        context.AddSource("RpfTextSplitRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }
}
