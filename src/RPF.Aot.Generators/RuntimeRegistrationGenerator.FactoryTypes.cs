// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers statically named template factory element types.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Registers the factory type discovery pipeline.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeFactoryTypeRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node switch
            {
                AssignmentExpressionSyntax assignment => UnwrapParentheses(assignment.Right) is TypeOfExpressionSyntax,
                ObjectCreationExpressionSyntax { ArgumentList: { } arguments } => HasFactoryTypeArgument(arguments),
                ImplicitObjectCreationExpressionSyntax creation => HasFactoryTypeArgument(creation.ArgumentList),
                ConstructorInitializerSyntax initializer => HasFactoryTypeArgument(initializer.ArgumentList),
                _ => false,
            },
            FindFactoryType)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates), static (output, input) =>
            GenerateFactoryTypeRegistrations(output, input.Left, input.Right));
    }

    /// <summary>Filters syntax that cannot directly name an element type.</summary>
    /// <param name="arguments">The constructor arguments.</param>
    /// <returns>Whether an argument is a direct typeof expression.</returns>
    private static bool HasFactoryTypeArgument(ArgumentListSyntax arguments)
    {
        foreach (var argument in arguments.Arguments)
        {
            if (UnwrapParentheses(argument.Expression) is TypeOfExpressionSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds direct typeof values assigned to the real factory API.</summary>
    /// <param name="syntax">The candidate syntax and semantic model.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The named type and its location when statically known.</returns>
    private static StaticMemberOwner? FindFactoryType(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var factory = FindFactoryContract(syntax.SemanticModel.Compilation);
        return factory is null ? null : syntax.Node switch
        {
            AssignmentExpressionSyntax assignment => FindFactoryAssignment(syntax, assignment, factory, cancellationToken),
            ConstructorInitializerSyntax initializer => FindFactoryInitializer(syntax, initializer, factory, cancellationToken),
            _ => FindFactoryCreation(syntax, factory, cancellationToken),
        };
    }

    /// <summary>Finds the factory and its supported registration contract.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The factory type, or null.</returns>
    private static INamedTypeSymbol? FindFactoryContract(Compilation compilation)
    {
        var factory = compilation.GetTypeByMetadataName("System.Windows.FrameworkElementFactory");
        var registry = compilation.GetTypeByMetadataName("RPF.FrameworkElementFactoryTypeRegistry");
        return factory is not null && registry?.IsStatic == true &&
            registry.DeclaredAccessibility == Accessibility.Public &&
            SymbolEqualityComparer.Default.Equals(factory.ContainingAssembly, registry.ContainingAssembly) &&
            HasStaticMemberRegistration(registry) ? factory : null;
    }

    /// <summary>Finds a direct assignment to the actual factory property.</summary>
    /// <param name="syntax">The semantic context.</param>
    /// <param name="assignment">The assignment.</param>
    /// <param name="factory">The factory type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The assigned type, or null.</returns>
    private static StaticMemberOwner? FindFactoryAssignment(
        GeneratorSyntaxContext syntax,
        AssignmentExpressionSyntax assignment,
        INamedTypeSymbol factory,
        System.Threading.CancellationToken cancellationToken)
    {
        if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
            UnwrapParentheses(assignment.Right) is not TypeOfExpressionSyntax typeOf ||
            syntax.SemanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is not IPropertySymbol property ||
            property.Name != "Type" || property.IsStatic || property.Type.ToDisplayString() != SystemTypeName ||
            !SymbolEqualityComparer.Default.Equals(property.ContainingType, factory))
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return type is null || type.TypeKind == TypeKind.Error ? null : new(type, typeOf.GetLocation());
    }

    /// <summary>Finds a direct factory base-constructor type.</summary>
    /// <param name="syntax">The semantic context.</param>
    /// <param name="initializer">The constructor initializer.</param>
    /// <param name="factory">The factory type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The argument type, or null.</returns>
    private static StaticMemberOwner? FindFactoryInitializer(
        GeneratorSyntaxContext syntax,
        ConstructorInitializerSyntax initializer,
        INamedTypeSymbol factory,
        System.Threading.CancellationToken cancellationToken)
    {
        if (syntax.SemanticModel.GetSymbolInfo(initializer, cancellationToken).Symbol is not IMethodSymbol constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, factory))
        {
            return null;
        }

        foreach (var argument in initializer.ArgumentList.Arguments)
        {
            if (syntax.SemanticModel.GetOperation(argument, cancellationToken) is IArgumentOperation operation &&
                FindFactoryArgument(operation) is { } candidate)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Finds a direct construction of the factory.</summary>
    /// <param name="syntax">The semantic context.</param>
    /// <param name="factory">The factory type.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The argument type, or null.</returns>
    private static StaticMemberOwner? FindFactoryCreation(GeneratorSyntaxContext syntax, INamedTypeSymbol factory, System.Threading.CancellationToken cancellationToken)
    {
        if (syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is not IObjectCreationOperation creation ||
            !SymbolEqualityComparer.Default.Equals(creation.Constructor?.ContainingType, factory))
        {
            return null;
        }

        foreach (var argument in creation.Arguments)
        {
            if (FindFactoryArgument(argument) is { } candidate)
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Identifies a direct typeof supplied to the constructor's type parameter.</summary>
    /// <param name="argument">The bound argument.</param>
    /// <returns>The type and location, or null.</returns>
    private static StaticMemberOwner? FindFactoryArgument(IArgumentOperation argument) =>
        argument.Parameter?.Ordinal == 0 && argument.Parameter.Type.ToDisplayString() == SystemTypeName &&
        UnwrapImplicitArrayConversions(argument.Value) is ITypeOfOperation typeOf
            ? new(typeOf.TypeOperand, typeOf.Syntax.GetLocation())
            : null;

    /// <summary>Emits exact-type constructor registrations.</summary>
    /// <param name="context">The source output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered types.</param>
    private static void GenerateFactoryTypeRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (!CanReferenceFactoryRegistry(context, compilation, candidates))
        {
            return;
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedFactoryTypeRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("        global::RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("    }\n}\n");
        context.AddSource("RpfFactoryTypeRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Checks that the emitted global reference binds to the intended registry.</summary>
    /// <param name="context">The source output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered types.</param>
    /// <returns>Whether generated registration is safe.</returns>
    private static bool CanReferenceFactoryRegistry(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsDefaultOrEmpty)
        {
            return false;
        }

        var registry = compilation.GetTypeByMetadataName("RPF.FrameworkElementFactoryTypeRegistry");
        if (registry is not null)
        {
            var resolved = ResolveRegistrationTypes(compilation, [registry]);
            if (resolved.Count == 1 && resolved[0] is { } resolvedRegistry && SameRuntimeType(registry, resolvedRegistry))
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
                    "RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(T))"));
                break;
            }
        }

        return false;
    }
}
