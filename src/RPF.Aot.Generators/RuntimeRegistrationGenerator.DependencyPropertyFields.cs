// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers explicitly named XAML writer field owners.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The framework field registry metadata name.</summary>
    private const string DependencyPropertyFieldRegistryName = "RPF.XamlDependencyPropertyFieldRegistry";

    /// <summary>The writer settings root property name.</summary>
    private const string WriterRootPropertyName = "RootObjectInstance";

    /// <summary>Initializes direct schema type discovery.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeDependencyPropertyFieldRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax
            {
                ArgumentList.Arguments.Count: 1,
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or MemberBindingExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or IdentifierNameSyntax { Identifier.ValueText: SchemaLookupMethod },
            },
            FindDependencyPropertyFieldOwner)
            .Where(static candidate => candidate is not null).Collect();
        var roots = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: WriterRootPropertyName } or
                MemberAccessExpressionSyntax { Name.Identifier.ValueText: WriterRootPropertyName } },
            FindDependencyPropertyWriterRoot)
            .Where(static candidate => candidate is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates).Combine(roots), static (output, input) =>
            GenerateDependencyPropertyFieldRegistrations(output, input.Left.Left, input.Left.Right.AddRange(input.Right)));
    }

    /// <summary>Finds a constructed root assigned to the framework writer settings.</summary>
    /// <param name="syntax">The candidate assignment and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The constructed root type and location, when known.</returns>
    private static StaticMemberOwner? FindDependencyPropertyWriterRoot(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        FindRegisteredWriterRoot(syntax, DependencyPropertyFieldRegistryName, cancellationToken);

    /// <summary>Finds a constructed writer root for the specified paired registry.</summary>
    /// <param name="syntax">The candidate assignment and semantic model.</param>
    /// <param name="registryName">The required registry metadata name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The constructed root type and location, when known.</returns>
    private static StaticMemberOwner? FindRegisteredWriterRoot(GeneratorSyntaxContext syntax, string registryName, System.Threading.CancellationToken cancellationToken)
    {
        var model = syntax.SemanticModel;
        var compilation = model.Compilation;
        var settings = compilation.GetTypeByMetadataName("System.Xaml.XamlObjectWriterSettings");
        var registry = compilation.GetTypeByMetadataName(registryName);
        return settings is not null && registry is not null && IsReaderRegistry(compilation, settings, registry) &&
            model.GetOperation(syntax.Node, cancellationToken) is ISimpleAssignmentOperation
            {
                Target: IPropertyReferenceOperation { Property: { Name: WriterRootPropertyName, IsStatic: false } property },
            } assignment && property.DeclaredAccessibility == Accessibility.Public && property.Type.SpecialType == SpecialType.System_Object &&
            SymbolEqualityComparer.Default.Equals(property.ContainingType, settings) &&
            UnwrapDictionaryArgument(assignment.Value) is { } input ? FindReaderRootConstruction(model, input, cancellationToken) : null;
    }

    /// <summary>Finds exact types passed directly to the framework schema overload.</summary>
    /// <param name="syntax">The invocation and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The named type and source location, when supported.</returns>
    private static StaticMemberOwner? FindDependencyPropertyFieldOwner(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        FindRegisteredSchemaType(syntax, DependencyPropertyFieldRegistryName, cancellationToken);

    /// <summary>Finds a direct schema type for the specified paired registry.</summary>
    /// <param name="syntax">The invocation and semantic model.</param>
    /// <param name="registryName">The required registry metadata name.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The named type and source location, when supported.</returns>
    private static StaticMemberOwner? FindRegisteredSchemaType(GeneratorSyntaxContext syntax, string registryName, System.Threading.CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)syntax.Node;
        var model = syntax.SemanticModel;
        var compilation = model.Compilation;
        var schema = compilation.GetTypeByMetadataName("System.Xaml.XamlSchemaContext");
        var registry = compilation.GetTypeByMetadataName(registryName);
        if (schema is null || registry is null || !IsReaderRegistry(compilation, schema, registry) ||
            FindSchemaTypeOf(model, invocation.ArgumentList.Arguments[0].Expression, cancellationToken) is not { } typeOf ||
            model.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation ||
            !IsSchemaTypeMethod(compilation, schema, operation.TargetMethod))
        {
            return null;
        }

        return model.GetTypeInfo(typeOf.Type, cancellationToken).Type is INamedTypeSymbol { TypeKind: not TypeKind.Error } type
            ? new(type, typeOf.GetLocation())
            : null;
    }

    /// <summary>Emits independently guarded field metadata registrations.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The explicitly named schema types.</param>
    private static void GenerateDependencyPropertyFieldRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsDefaultOrEmpty || compilation.GetTypeByMetadataName(DependencyPropertyFieldRegistryName) is not { } registry)
        {
            return;
        }

        var resolved = ResolveRegistrationTypes(compilation, [registry]);
        if (resolved.Count != 1 || resolved[0] is not { } rebound || !SameRuntimeType(registry, rebound))
        {
            ReportFieldRegistryIdentityFailure(context, candidates);
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedDependencyPropertyFieldRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlDependencyPropertyFieldRegistry.ReflectionFallbackEnabled)\n        {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("            global::RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfDependencyPropertyFieldRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Reports that generated code cannot safely bind to the registry.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="candidates">The discovered owner types.</param>
    private static void ReportFieldRegistryIdentityFailure(in SourceProductionContext context, ImmutableArray<StaticMemberOwner?> candidates)
    {
        foreach (var candidate in candidates)
        {
            if (candidate is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ExplicitRegistrationRequired,
                    candidate.Location,
                    candidate.Type.ToDisplayString(),
                    "RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(T))"));
                return;
            }
        }
    }
}
