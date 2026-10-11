// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace RPF.Aot.Generators;

/// <summary>Discovers directly named constructed types in XAML type descriptors.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The parameter count of the basic type descriptor constructor.</summary>
    private const int SchemaConstructorParameterCount = 2;

    /// <summary>The parameter count of the descriptor constructor with an invoker.</summary>
    private const int InvokerSchemaConstructorParameterCount = 3;

    /// <summary>Filters constructor syntax that can contain a direct type argument.</summary>
    /// <param name="node">The syntax to inspect.</param>
    /// <returns>Whether semantic constructor analysis may find a type.</returns>
    private static bool IsPotentialSchemaConstructor(SyntaxNode node)
    {
        var arguments = node switch
        {
            ObjectCreationExpressionSyntax creation => creation.ArgumentList,
            ImplicitObjectCreationExpressionSyntax creation => creation.ArgumentList,
            ConstructorInitializerSyntax initializer => initializer.ArgumentList,
            PrimaryConstructorBaseTypeSyntax initializer => initializer.ArgumentList,
            _ => null,
        };
        if (arguments is null || arguments.Arguments.Count is not (SchemaConstructorParameterCount or InvokerSchemaConstructorParameterCount))
        {
            return false;
        }

        foreach (var argument in arguments.Arguments)
        {
            if (UnwrapParentheses(argument.Expression) is TypeOfExpressionSyntax or CastExpressionSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds an exact constructed CLR type passed to a framework XamlType constructor.</summary>
    /// <param name="syntax">The candidate syntax and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The type and location, when statically known.</returns>
    private static StaticMemberOwner? FindSchemaConstructorCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var schema = FindSchemaTypeContract(compilation);
        if (schema is null)
        {
            return null;
        }

        var candidate = FindSchemaConstructorOwner(syntax, schema, cancellationToken);
        return candidate is not null && IsSchemaConstructedType(candidate.Type) ? candidate : null;
    }

    /// <summary>Finds an exact CLR type passed to a canonical schema type constructor.</summary>
    /// <param name="syntax">The candidate syntax and semantic model.</param>
    /// <param name="schema">The paired framework schema context.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The named type and location, when statically known.</returns>
    private static StaticMemberOwner? FindSchemaConstructorOwner(GeneratorSyntaxContext syntax, INamedTypeSymbol schema, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var arguments = syntax.Node switch
        {
            ObjectCreationExpressionSyntax creation => creation.ArgumentList,
            ImplicitObjectCreationExpressionSyntax creation => creation.ArgumentList,
            ConstructorInitializerSyntax initializer => initializer.ArgumentList,
            PrimaryConstructorBaseTypeSyntax initializer => initializer.ArgumentList,
            _ => null,
        };
        var constructor = syntax.Node is ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax
            ? syntax.SemanticModel.GetSymbolInfo(syntax.Node, cancellationToken).Symbol as IMethodSymbol
            : (syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) as IObjectCreationOperation)?.Constructor;
        return arguments is null || constructor is null || !IsSchemaTypeConstructor(compilation, schema, constructor)
            ? null
            : FindXamlConverterArgument(syntax.SemanticModel, arguments, constructor, cancellationToken, allowSchemaIdentityCasts: true);
    }

    /// <summary>Checks the two public Type-based framework XamlType constructors.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="schema">The framework schema context.</param>
    /// <param name="constructor">The selected constructor.</param>
    /// <returns>Whether the constructor has the framework signature.</returns>
    private static bool IsSchemaTypeConstructor(Compilation compilation, INamedTypeSymbol schema, IMethodSymbol constructor)
    {
        var xamlType = compilation.GetTypeByMetadataName("System.Xaml.XamlType");
        var invoker = compilation.GetTypeByMetadataName("System.Xaml.Schema.XamlTypeInvoker");
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        if (xamlType is null || runtimeType is null ||
            !SymbolEqualityComparer.Default.Equals(xamlType.ContainingAssembly, schema.ContainingAssembly) ||
            constructor.MethodKind != MethodKind.Constructor || constructor.DeclaredAccessibility != Accessibility.Public ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, xamlType))
        {
            return false;
        }

        return HasSchemaConstructorParameters(constructor, runtimeType, schema, invoker);
    }

    /// <summary>Checks the descriptor constructor's parameter identities and ref kinds.</summary>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="runtimeType">The core Type symbol.</param>
    /// <param name="schema">The schema context symbol.</param>
    /// <param name="invoker">The invoker symbol, when available.</param>
    /// <returns>Whether the parameter list matches a supported constructor.</returns>
    private static bool HasSchemaConstructorParameters(IMethodSymbol constructor, INamedTypeSymbol runtimeType, INamedTypeSymbol schema, INamedTypeSymbol? invoker)
    {
        if (!HasSchemaConstructorPrefix(constructor, runtimeType, schema))
        {
            return false;
        }

        return constructor.Parameters.Length == SchemaConstructorParameterCount ||
            (invoker is not null && SymbolEqualityComparer.Default.Equals(invoker.ContainingAssembly, schema.ContainingAssembly) &&
             constructor.Parameters[2].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(constructor.Parameters[2].Type, invoker));
    }

    /// <summary>Checks the required CLR type and schema context parameters.</summary>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="runtimeType">The core Type symbol.</param>
    /// <param name="schema">The schema context symbol.</param>
    /// <returns>Whether the supported parameter prefix is present.</returns>
    private static bool HasSchemaConstructorPrefix(IMethodSymbol constructor, INamedTypeSymbol runtimeType, INamedTypeSymbol schema) =>
        constructor.Parameters.Length is SchemaConstructorParameterCount or InvokerSchemaConstructorParameterCount &&
        constructor.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, runtimeType) &&
        constructor.Parameters[1].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(constructor.Parameters[1].Type, schema);
}
