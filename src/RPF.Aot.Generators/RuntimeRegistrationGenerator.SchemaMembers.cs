// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers statically known XAML schema member owners.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The paired schema member registry metadata name.</summary>
    private const string SchemaMemberRegistryName = "RPF.XamlSchemaMemberRegistry";

    /// <summary>Initializes schema member registration discovery.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeSchemaMemberRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var readers = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            static (syntax, token) => FindRegisteredReaderRoot(syntax, SchemaMemberRegistryName, token))
            .Where(static candidate => candidate is not null).Collect();
        var nested = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax,
            static (syntax, token) => FindNestedRegisteredReaderOwner(syntax, SchemaMemberRegistryName, token))
            .Where(static candidate => candidate is not null).Collect();
        var lookups = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax
            {
                ArgumentList.Arguments.Count: 1,
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or MemberBindingExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or IdentifierNameSyntax { Identifier.ValueText: SchemaLookupMethod },
            },
            static (syntax, token) => FindRegisteredSchemaType(syntax, SchemaMemberRegistryName, token))
            .Where(static candidate => candidate is not null).Collect();
        var writers = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is AssignmentExpressionSyntax { Left: IdentifierNameSyntax { Identifier.ValueText: WriterRootPropertyName } or
                MemberAccessExpressionSyntax { Name.Identifier.ValueText: WriterRootPropertyName } },
            static (syntax, token) => FindRegisteredWriterRoot(syntax, SchemaMemberRegistryName, token))
            .Where(static candidate => candidate is not null).Collect();
        var constructors = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => IsPotentialSchemaConstructor(node),
            FindHandlerConstructorOwner)
            .Where(static candidate => candidate is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(readers).Combine(nested).Combine(lookups).Combine(writers).Combine(constructors), static (output, input) =>
            GenerateSchemaMemberRegistrations(
                output,
                input.Left.Left.Left.Left.Left,
                input.Left.Left.Left.Left.Right.AddRange(input.Left.Left.Left.Right).AddRange(input.Left.Left.Right).AddRange(input.Left.Right),
                input.Right));
    }

    /// <summary>Finds a directly named handler owner passed to a paired XamlType constructor.</summary>
    /// <param name="syntax">The candidate and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The exact named owner, when supported.</returns>
    private static StaticMemberOwner? FindHandlerConstructorOwner(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var schema = compilation.GetTypeByMetadataName("System.Xaml.XamlSchemaContext");
        var registry = compilation.GetTypeByMetadataName(SchemaMemberRegistryName);
        return schema is not null && registry is not null && IsReaderRegistry(compilation, schema, registry)
            ? FindSchemaConstructorOwner(syntax, schema, cancellationToken)
            : null;
    }

    /// <summary>Emits guarded registrations for known exact schema member types.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered exact types.</param>
    /// <param name="constructors">Owners directly named in XamlType constructors.</param>
    private static void GenerateSchemaMemberRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<StaticMemberOwner?> candidates,
        ImmutableArray<StaticMemberOwner?> constructors)
    {
        if ((candidates.IsDefaultOrEmpty && constructors.IsDefaultOrEmpty) || compilation.GetTypeByMetadataName(SchemaMemberRegistryName) is not { } registry)
        {
            return;
        }

        var resolved = ResolveRegistrationTypes(compilation, [registry]);
        if (resolved.Count != 1 || resolved[0] is not { } rebound || !SameRuntimeType(registry, rebound))
        {
            ReportSchemaMemberRegistryIdentityFailure(context, candidates.AddRange(constructors));
            return;
        }

        var memberless = CollectStaticMemberRegistrations(
            context,
            compilation,
            ExtractReflectionMetadataTypes(registry, MemberlessRegistrationName, ref candidates),
            "RPF.XamlSchemaMemberRegistry.RegisterMemberless(typeof(T))");
        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlSchemaMemberRegistry.Register(typeof(T))");
        var handlers = CollectHandlerRegistrations(context, compilation, registry, candidates.AddRange(constructors));
        if (AllEmpty(registrations, handlers, memberless))
        {
            return;
        }

        EmitSchemaMemberRegistrations(context, compilation, registrations, handlers, memberless);
    }

    /// <summary>Emits the guarded module initializer.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registrations">The schema member owners.</param>
    /// <param name="handlers">The handler owners.</param>
    /// <param name="memberless">The reflection types recorded without members.</param>
    private static void EmitSchemaMemberRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        System.Collections.Generic.List<string> registrations,
        System.Collections.Generic.List<string> handlers,
        System.Collections.Generic.List<string> memberless)
    {
        var className = new StringBuilder("RpfGeneratedSchemaMemberRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlSchemaMemberRegistry.ReflectionFallbackEnabled)\n        {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("            global::RPF.XamlSchemaMemberRegistry.Register(typeof(").Append(type).Append("));\n");
        }

        foreach (var type in handlers)
        {
            _ = source.Append("            global::RPF.XamlSchemaMemberRegistry.RegisterHandlerType(typeof(").Append(type).Append("));\n");
        }

        foreach (var type in memberless)
        {
            _ = source.Append("            global::RPF.XamlSchemaMemberRegistry.RegisterMemberless(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfSchemaMemberRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Collects handler metadata only for statically attributed schema owners.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registry">The paired schema registry.</param>
    /// <param name="candidates">The discovered exact types.</param>
    /// <returns>The distinct registration type names.</returns>
    private static System.Collections.Generic.List<string> CollectHandlerRegistrations(
        in SourceProductionContext context,
        Compilation compilation,
        INamedTypeSymbol registry,
        ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (!HasHandlerRegistration(compilation, registry))
        {
            return [];
        }

        var handlerCandidates = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var candidate in candidates)
        {
            if (candidate is not null && HasDeclaredHandlerAttribute(registry.ContainingAssembly, candidate.Type))
            {
                handlerCandidates.Add(candidate);
            }
        }

        return CollectStaticMemberRegistrations(context, compilation, handlerCandidates.ToImmutable(), "RPF.XamlSchemaMemberRegistry.RegisterHandlerType(typeof(T))");
    }

    /// <summary>Checks that the paired runtime supports handler registration.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="registry">The resolved runtime registry.</param>
    /// <returns>Whether the public registration method is available.</returns>
    private static bool HasHandlerRegistration(Compilation compilation, INamedTypeSymbol registry)
    {
        var systemType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        foreach (var member in registry.GetMembers("RegisterHandlerType"))
        {
            if (member is IMethodSymbol { IsStatic: true, ReturnsVoid: true, Arity: 0, DeclaredAccessibility: Accessibility.Public, Parameters.Length: 1 } method &&
                method.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, systemType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds inherited statically declared WPF assignment handler attributes.</summary>
    /// <param name="assembly">The paired framework assembly.</param>
    /// <param name="type">The exact schema type.</param>
    /// <returns>Whether a recognized attribute occurs on the type or a base class.</returns>
    private static bool HasDeclaredHandlerAttribute(IAssemblySymbol assembly, ITypeSymbol type)
    {
        var markup = assembly.GetTypeByMetadataName("System.Windows.Markup.XamlSetMarkupExtensionAttribute") ??
            assembly.ResolveForwardedType("System.Windows.Markup.XamlSetMarkupExtensionAttribute");
        var converter = assembly.GetTypeByMetadataName("System.Windows.Markup.XamlSetTypeConverterAttribute") ??
            assembly.ResolveForwardedType("System.Windows.Markup.XamlSetTypeConverterAttribute");
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                if (attribute.AttributeClass is { } attributeType &&
                    ((markup is not null && SymbolEqualityComparer.Default.Equals(attributeType, markup)) ||
                     (converter is not null && SymbolEqualityComparer.Default.Equals(attributeType, converter))))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Reports an unsafe registry binding.</summary>
    /// <param name="context">The output sink.</param>
    /// <param name="candidates">The discovered types.</param>
    private static void ReportSchemaMemberRegistryIdentityFailure(in SourceProductionContext context, ImmutableArray<StaticMemberOwner?> candidates)
    {
        foreach (var candidate in candidates)
        {
            if (candidate is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ExplicitRegistrationRequired,
                    candidate.Location,
                    candidate.Type.ToDisplayString(),
                    "RPF.XamlSchemaMemberRegistry.Register(typeof(T))"));
                return;
            }
        }
    }
}
