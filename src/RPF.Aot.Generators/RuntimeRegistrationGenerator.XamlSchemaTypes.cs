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

/// <summary>Discovers directly requested constructed XAML schema type identities.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The framework schema lookup method name.</summary>
    private const string SchemaLookupMethod = "GetXamlType";

    /// <summary>Registers the schema lookup discovery pipeline.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeSchemaTypeRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        InitializeDependencyPropertyFieldRegistrations(context);
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is InvocationExpressionSyntax
            {
                ArgumentList.Arguments.Count: 1,
                Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or MemberBindingExpressionSyntax { Name.Identifier.ValueText: SchemaLookupMethod }
                    or IdentifierNameSyntax { Identifier.ValueText: SchemaLookupMethod },
            },
            FindSchemaTypeCandidate)
            .Where(static candidate => candidate is not null)
            .Collect();
        var constructors = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => IsPotentialSchemaConstructor(node),
            FindSchemaConstructorCandidate)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates).Combine(constructors), static (output, input) =>
            GenerateSchemaTypeRegistrations(output, input.Left.Left, input.Left.Right.AddRange(input.Right)));
    }

    /// <summary>Finds a direct typeof argument to the framework schema type overload.</summary>
    /// <param name="syntax">The invocation and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The constructed type and source location, when statically known.</returns>
    private static StaticMemberOwner? FindSchemaTypeCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)syntax.Node;
        if (FindSchemaTypeOf(syntax.SemanticModel, invocation.ArgumentList.Arguments[0].Expression, cancellationToken) is not { } typeOf)
        {
            return null;
        }

        var compilation = syntax.SemanticModel.Compilation;
        var schema = FindSchemaTypeContract(compilation);
        if (schema is null ||
            syntax.SemanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation ||
            !IsSchemaTypeMethod(compilation, schema, operation.TargetMethod))
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return type is null || type.TypeKind == TypeKind.Error || !IsSchemaConstructedType(type)
            ? null
            : new(type, typeOf.GetLocation());
    }

    /// <summary>Unwraps only identity casts to the actual runtime Type around a typeof expression.</summary>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="expression">The candidate argument.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The direct typeof expression, or null for other conversions.</returns>
    private static TypeOfExpressionSyntax? FindSchemaTypeOf(SemanticModel model, ExpressionSyntax expression, System.Threading.CancellationToken cancellationToken)
    {
        var runtimeType = model.Compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        expression = UnwrapParentheses(expression);
        while (expression is CastExpressionSyntax cast)
        {
            if (runtimeType is null || !SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(cast.Type, cancellationToken).Type, runtimeType))
            {
                return null;
            }

            expression = UnwrapParentheses(cast.Expression);
        }

        return expression as TypeOfExpressionSyntax;
    }

    /// <summary>Finds the schema contract paired with a compatible registration API.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The schema type, or null when its registry is unavailable.</returns>
    private static INamedTypeSymbol? FindSchemaTypeContract(Compilation compilation)
    {
        var schema = compilation.GetTypeByMetadataName("System.Xaml.XamlSchemaContext");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlSchemaTypeRegistry");
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        if (schema is null || registry is null || runtimeType is null || !IsSchemaRegistry(schema, registry))
        {
            return null;
        }

        foreach (var member in registry.GetMembers("Register"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0, ReturnsVoid: true } method &&
                method.Parameters.Length == 1 && method.Parameters[0].RefKind == RefKind.None &&
                SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, runtimeType))
            {
                return schema;
            }
        }

        return null;
    }

    /// <summary>Checks the registry's type identity and feature switch.</summary>
    /// <param name="schema">The framework schema context.</param>
    /// <param name="registry">The proposed registration API.</param>
    /// <returns>Whether generated code can reference the registry.</returns>
    private static bool IsSchemaRegistry(INamedTypeSymbol schema, INamedTypeSymbol registry) =>
        registry.IsStatic && registry.DeclaredAccessibility == Accessibility.Public &&
        SymbolEqualityComparer.Default.Equals(schema.ContainingAssembly, registry.ContainingAssembly) &&
        HasBooleanProperty(registry, "DynamicCodeFallbackEnabled");

    /// <summary>Checks the selected overload or its overridden framework definition.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="schema">The actual schema context type.</param>
    /// <param name="method">The selected invocation target.</param>
    /// <returns>Whether it overrides the framework's Type overload.</returns>
    private static bool IsSchemaTypeMethod(Compilation compilation, INamedTypeSymbol schema, IMethodSymbol method)
    {
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        var xamlType = compilation.GetTypeByMetadataName("System.Xaml.XamlType");
        if (runtimeType is null || xamlType is null || !SymbolEqualityComparer.Default.Equals(xamlType.ContainingAssembly, schema.ContainingAssembly))
        {
            return false;
        }

        for (var current = method; current is not null; current = current.OverriddenMethod)
        {
            if (IsCanonicalSchemaTypeMethod(current, schema, runtimeType, xamlType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks the framework's public instance Type overload.</summary>
    /// <param name="method">The method to inspect.</param>
    /// <param name="schema">The framework schema context.</param>
    /// <param name="runtimeType">The core library Type symbol.</param>
    /// <param name="xamlType">The framework XamlType symbol.</param>
    /// <returns>Whether the signature matches.</returns>
    private static bool IsCanonicalSchemaTypeMethod(IMethodSymbol method, INamedTypeSymbol schema, INamedTypeSymbol runtimeType, INamedTypeSymbol xamlType) =>
        method.Name == SchemaLookupMethod && !method.IsStatic && method.Arity == 0 && HasSchemaValueReturn(method, xamlType) &&
        method.DeclaredAccessibility == Accessibility.Public && method.Parameters.Length == 1 &&
        method.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(method.Parameters[0].Type, runtimeType) &&
        SymbolEqualityComparer.Default.Equals(method.ContainingType, schema);

    /// <summary>Rejects by-reference returns and checks the descriptor type.</summary>
    /// <param name="method">The candidate method.</param>
    /// <param name="xamlType">The framework descriptor type.</param>
    /// <returns>Whether the return contract matches.</returns>
    private static bool HasSchemaValueReturn(IMethodSymbol method, INamedTypeSymbol xamlType) =>
        !method.ReturnsByRef && !method.ReturnsByRefReadonly && SymbolEqualityComparer.Default.Equals(method.ReturnType, xamlType);

    /// <summary>Identifies arrays and constructed generics, including constructed containing types.</summary>
    /// <param name="type">The typeof operand.</param>
    /// <returns>Whether the operand has an identity requiring schema construction.</returns>
    private static bool IsSchemaConstructedType(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol)
        {
            return true;
        }

        for (var current = type as INamedTypeSymbol; current is not null; current = current.ContainingType)
        {
            if (current.IsUnboundGenericType)
            {
                return false;
            }

            if (current.IsGenericType)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits independently guarded constructed-type registrations.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The statically named types.</param>
    private static void GenerateSchemaTypeRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsDefaultOrEmpty || !CanReferenceSchemaRegistry(context, compilation, candidates))
        {
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlSchemaTypeRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedSchemaTypeRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlSchemaTypeRegistry.DynamicCodeFallbackEnabled)\n        {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("            global::RPF.XamlSchemaTypeRegistry.Register(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfSchemaTypeRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Checks that the generated registry reference binds to the framework type.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The schema types that need registration.</param>
    /// <returns>Whether the registry reference has the intended identity.</returns>
    private static bool CanReferenceSchemaRegistry(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.XamlSchemaTypeRegistry");
        if (registry is not null)
        {
            var resolved = ResolveRegistrationTypes(compilation, [registry]);
            if (resolved.Count == 1 && SymbolEqualityComparer.Default.Equals(registry, resolved[0]))
            {
                return true;
            }
        }

        foreach (var candidate in candidates)
        {
            if (candidate is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    ExplicitRegistrationRequired,
                    candidate.Location,
                    candidate.Type.ToDisplayString(),
                    "RPF.XamlSchemaTypeRegistry.Register(typeof(T))"));
                break;
            }
        }

        return false;
    }
}
