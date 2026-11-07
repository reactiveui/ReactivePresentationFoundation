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

/// <summary>Preserves converter types directly named in XAML converter descriptors.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The minimum number of descriptor constructor parameters.</summary>
    private const int XamlConverterParameterCount = 2;

    /// <summary>The number of parameters in the named descriptor constructor.</summary>
    private const int NamedXamlConverterParameterCount = 3;

    /// <summary>Registers the XAML converter discovery pipeline.</summary>
    /// <param name="context">The generator initialization context.</param>
    private static void InitializeXamlConverterRegistrations(in IncrementalGeneratorInitializationContext context)
    {
        var candidates = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax or ConstructorInitializerSyntax,
            FindXamlConverterType)
            .Where(static candidate => candidate is not null)
            .Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(candidates), static (output, input) =>
            GenerateXamlConverterRegistrations(output, input.Left, input.Right));
    }

    /// <summary>Finds a direct converter type argument to a framework descriptor constructor.</summary>
    /// <param name="syntax">The candidate constructor and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The statically named converter type, if known.</returns>
    private static StaticMemberOwner? FindXamlConverterType(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var descriptor = FindXamlConverterContract(compilation);
        if (descriptor is null)
        {
            return null;
        }

        return syntax.Node is ConstructorInitializerSyntax initializer
            ? FindXamlConverterInitializer(syntax, initializer, descriptor, cancellationToken)
            : FindXamlConverterCreation(syntax, descriptor, cancellationToken);
    }

    /// <summary>Finds a descriptor paired with its registration contract.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The descriptor definition when the contract is available.</returns>
    private static INamedTypeSymbol? FindXamlConverterContract(Compilation compilation)
    {
        var descriptor = compilation.GetTypeByMetadataName("System.Xaml.Schema.XamlValueConverter`1");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlValueConverterRegistry");
        return descriptor is not null && registry is not null && registry.DeclaredAccessibility == Accessibility.Public &&
            SymbolEqualityComparer.Default.Equals(descriptor.ContainingAssembly, registry.ContainingAssembly) &&
            HasBooleanProperty(registry, "ReflectionFallbackEnabled") && HasStaticMemberRegistration(registry) ? descriptor : null;
    }

    /// <summary>Finds a direct converter argument in a constructor initializer.</summary>
    /// <param name="syntax">The candidate and semantic model.</param>
    /// <param name="initializer">The constructor initializer.</param>
    /// <param name="descriptor">The descriptor definition.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The statically named converter type, if known.</returns>
    private static StaticMemberOwner? FindXamlConverterInitializer(
        GeneratorSyntaxContext syntax,
        ConstructorInitializerSyntax initializer,
        INamedTypeSymbol descriptor,
        System.Threading.CancellationToken cancellationToken)
    {
        return syntax.SemanticModel.GetSymbolInfo(initializer, cancellationToken).Symbol is IMethodSymbol constructor &&
            IsXamlConverterConstructor(syntax.SemanticModel.Compilation, descriptor, constructor)
            ? FindXamlConverterArgument(syntax.SemanticModel, initializer.ArgumentList, constructor, cancellationToken)
            : null;
    }

    /// <summary>Finds a direct converter argument in an object creation.</summary>
    /// <param name="syntax">The candidate and semantic model.</param>
    /// <param name="descriptor">The descriptor definition.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The statically named converter type, if known.</returns>
    private static StaticMemberOwner? FindXamlConverterCreation(GeneratorSyntaxContext syntax, INamedTypeSymbol descriptor, System.Threading.CancellationToken cancellationToken)
    {
        if (syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is not IObjectCreationOperation creation ||
            creation.Constructor is not { } selected || !IsXamlConverterConstructor(syntax.SemanticModel.Compilation, descriptor, selected))
        {
            return null;
        }

        var arguments = syntax.Node switch
        {
            ObjectCreationExpressionSyntax explicitCreation => explicitCreation.ArgumentList,
            ImplicitObjectCreationExpressionSyntax implicitCreation => implicitCreation.ArgumentList,
            _ => null,
        };

        return arguments is null ? null : FindXamlConverterArgument(syntax.SemanticModel, arguments, selected, cancellationToken);
    }

    /// <summary>Checks the exact framework constructor and its supported signature.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="descriptor">The framework descriptor definition.</param>
    /// <param name="constructor">The selected constructor.</param>
    /// <returns>Whether the selected constructor is a supported descriptor constructor.</returns>
    private static bool IsXamlConverterConstructor(Compilation compilation, INamedTypeSymbol descriptor, IMethodSymbol constructor)
    {
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        var xamlType = compilation.GetTypeByMetadataName("System.Xaml.XamlType");
        return constructor.MethodKind == MethodKind.Constructor &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType.OriginalDefinition, descriptor) &&
            HasXamlConverterParameters(constructor, runtimeType, xamlType);
    }

    /// <summary>Checks the descriptor constructor parameter types.</summary>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="runtimeType">The system type symbol.</param>
    /// <param name="xamlType">The XAML type symbol.</param>
    /// <returns>Whether the parameters match the supported contract.</returns>
    private static bool HasXamlConverterParameters(IMethodSymbol constructor, INamedTypeSymbol? runtimeType, INamedTypeSymbol? xamlType) =>
            constructor.Parameters.Length is XamlConverterParameterCount or NamedXamlConverterParameterCount && constructor.Parameters[0].RefKind == RefKind.None &&
            SymbolEqualityComparer.Default.Equals(constructor.Parameters[0].Type, runtimeType) && xamlType is not null &&
            constructor.Parameters[1].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(constructor.Parameters[1].Type, xamlType) &&
            (constructor.Parameters.Length == XamlConverterParameterCount ||
                (constructor.Parameters[2].RefKind == RefKind.None && constructor.Parameters[2].Type.SpecialType == SpecialType.System_String));

    /// <summary>Extracts only a direct typeof expression, preserving its exact type identity.</summary>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="arguments">The source argument list.</param>
    /// <param name="constructor">The bound descriptor constructor.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <param name="allowSchemaIdentityCasts">Whether to unwrap identity casts to the runtime Type.</param>
    /// <returns>The named converter, if known.</returns>
    private static StaticMemberOwner? FindXamlConverterArgument(
        SemanticModel model,
        ArgumentListSyntax arguments,
        IMethodSymbol constructor,
        System.Threading.CancellationToken cancellationToken,
        bool allowSchemaIdentityCasts = false)
    {
        for (var index = 0; index < arguments.Arguments.Count; index++)
        {
            var argument = arguments.Arguments[index];
            if (argument.NameColon?.Name.Identifier.ValueText != constructor.Parameters[0].Name && (index != 0 || argument.NameColon is not null))
            {
                continue;
            }

            var typeOf = allowSchemaIdentityCasts
                ? FindSchemaTypeOf(model, argument.Expression, cancellationToken)
                : UnwrapParentheses(argument.Expression) as TypeOfExpressionSyntax;
            if (typeOf is not null)
            {
                var type = model.GetTypeInfo(typeOf.Type, cancellationToken).Type;
                return type is null || type.TypeKind == TypeKind.Error ? null : new(type, typeOf.GetLocation());
            }
        }

        return null;
    }

    /// <summary>Emits guarded registrations for directly named converter types.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered converter types.</param>
    private static void GenerateXamlConverterRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        var registrations = CollectStaticMemberRegistrations(context, compilation, candidates, "RPF.XamlValueConverterRegistry.Register(typeof(T))");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedXamlValueConverterRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlValueConverterRegistry.ReflectionFallbackEnabled)\n        {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("            global::RPF.XamlValueConverterRegistry.Register(typeof(").Append(type).Append("));\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfXamlValueConverterRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }
}
