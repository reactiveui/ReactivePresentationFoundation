// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Discovers exact element types for registered XAML arrays.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Filters constructor arguments before semantic analysis.</summary>
    /// <param name="expression">The constructor argument.</param>
    /// <returns>Whether the argument can directly identify an element type.</returns>
    private static bool IsPotentialArrayArgument(ExpressionSyntax expression) =>
        UnwrapParentheses(expression) is TypeOfExpressionSyntax or ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax;

    /// <summary>Finds direct element type assignments and constructor arguments.</summary>
    /// <param name="syntax">The candidate syntax and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The exact element type and source location, if statically known.</returns>
    private static StaticMemberOwner? FindArrayElement(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var compilation = syntax.SemanticModel.Compilation;
        var extension = FindArrayExtensionContract(compilation);
        if (extension is null)
        {
            return null;
        }

        if (syntax.Node is AssignmentExpressionSyntax assignment)
        {
            return FindArrayAssignment(syntax, assignment, extension, cancellationToken);
        }

        if (syntax.Node is ConstructorInitializerSyntax initializer)
        {
            return FindArrayBaseConstructor(syntax, initializer, extension, cancellationToken);
        }

        return syntax.SemanticModel.GetOperation(syntax.Node, cancellationToken) is IObjectCreationOperation creation
            ? FindArrayConstructor(creation, extension)
            : null;
    }

    /// <summary>Finds a direct typeof assignment to the actual framework Type property.</summary>
    /// <param name="syntax">The candidate semantic model.</param>
    /// <param name="assignment">The assignment syntax.</param>
    /// <param name="extension">The actual framework extension.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The assigned type when statically known.</returns>
    private static StaticMemberOwner? FindArrayAssignment(
        GeneratorSyntaxContext syntax,
        AssignmentExpressionSyntax assignment,
        INamedTypeSymbol extension,
        System.Threading.CancellationToken cancellationToken)
    {
        if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) ||
            UnwrapParentheses(assignment.Right) is not TypeOfExpressionSyntax typeOf ||
            syntax.SemanticModel.GetSymbolInfo(assignment.Left, cancellationToken).Symbol is not IPropertySymbol property ||
            property.Name != "Type" || property.IsStatic || property.Type.ToDisplayString() != SystemTypeName ||
            !SymbolEqualityComparer.Default.Equals(property.ContainingType, extension))
        {
            return null;
        }

        var type = syntax.SemanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return type is null || type.TypeKind == TypeKind.Error ? null : new(type, typeOf.GetLocation());
    }

    /// <summary>Finds a direct framework constructor with a statically known element type.</summary>
    /// <param name="creation">The bound construction.</param>
    /// <param name="extension">The actual framework extension.</param>
    /// <returns>The constructor's exact element type, if known.</returns>
    private static StaticMemberOwner? FindArrayConstructor(IObjectCreationOperation creation, INamedTypeSymbol extension)
    {
        return creation.Constructor is { Parameters.Length: 1 } constructor && creation.Arguments.Length == 1 &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, extension)
            ? FindArrayArgument(constructor.Parameters[0].Type, creation.Arguments[0].Value)
            : null;
    }

    /// <summary>Finds an exact framework base-constructor argument.</summary>
    /// <param name="syntax">The candidate semantic model.</param>
    /// <param name="initializer">The constructor initializer.</param>
    /// <param name="extension">The actual framework extension.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The initializer's element type, if statically known.</returns>
    private static StaticMemberOwner? FindArrayBaseConstructor(
        GeneratorSyntaxContext syntax,
        ConstructorInitializerSyntax initializer,
        INamedTypeSymbol extension,
        System.Threading.CancellationToken cancellationToken)
    {
        if (initializer.ArgumentList.Arguments.Count != 1 ||
            syntax.SemanticModel.GetSymbolInfo(initializer, cancellationToken).Symbol is not IMethodSymbol { Parameters.Length: 1 } constructor ||
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, extension))
        {
            return null;
        }

        var expression = UnwrapParentheses(initializer.ArgumentList.Arguments[0].Expression);
        return syntax.SemanticModel.GetOperation(expression, cancellationToken) is { } argument
            ? FindArrayArgument(constructor.Parameters[0].Type, argument)
            : null;
    }

    /// <summary>Identifies an exact element type from a supported direct argument.</summary>
    /// <param name="parameterType">The selected constructor parameter type.</param>
    /// <param name="value">The argument operation.</param>
    /// <returns>The exact element type, if known.</returns>
    private static StaticMemberOwner? FindArrayArgument(ITypeSymbol parameterType, IOperation value)
    {
        var argument = UnwrapImplicitArrayConversions(value);

        if (parameterType.ToDisplayString() == SystemTypeName && argument is ITypeOfOperation typeOf)
        {
            return new(typeOf.TypeOperand, typeOf.Syntax.GetLocation());
        }

        return parameterType.SpecialType == SpecialType.System_Array &&
            argument is IArrayCreationOperation { Type: IArrayTypeSymbol array } &&
            argument.Syntax is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax
            ? new(array.ElementType, argument.Syntax.GetLocation())
            : null;
    }

    /// <summary>Unwraps only conversions that do not change the constructed array identity.</summary>
    /// <param name="argument">The original argument operation.</param>
    /// <returns>The underlying operation.</returns>
    private static IOperation UnwrapImplicitArrayConversions(IOperation argument)
    {
        while (argument is IConversionOperation { IsImplicit: true } conversion)
        {
            argument = conversion.Operand;
        }

        return argument;
    }

    /// <summary>Finds the framework extension only when its matching array registration APIs are available.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The framework extension or null when the contract is unavailable.</returns>
    private static INamedTypeSymbol? FindArrayExtensionContract(Compilation compilation)
    {
        var extension = compilation.GetTypeByMetadataName("System.Windows.Markup.ArrayExtension");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlArrayRegistry");
        var registration = compilation.GetTypeByMetadataName("RPF.XamlArrayRegistration`1");
        return extension is not null && registry is not null && registration is not null &&
            registry.DeclaredAccessibility == Accessibility.Public &&
            SymbolEqualityComparer.Default.Equals(extension.ContainingAssembly, registry.ContainingAssembly) &&
            SymbolEqualityComparer.Default.Equals(extension.ContainingAssembly, registration.ContainingAssembly) &&
            HasBooleanProperty(registry, "DynamicCodeFallbackEnabled") && HasArrayRegistrationMethod(registration)
            ? extension
            : null;
    }

    /// <summary>Checks the generic array registration contract used in generated code.</summary>
    /// <param name="registration">The candidate generic registration type.</param>
    /// <returns>Whether it exposes a usable registration method.</returns>
    private static bool HasArrayRegistrationMethod(INamedTypeSymbol registration)
    {
        if (!registration.IsStatic || registration.DeclaredAccessibility != Accessibility.Public || registration.Arity != 1 ||
            HasTypeParameterConstraints(registration.TypeParameters[0]))
        {
            return false;
        }

        foreach (var member in registration.GetMembers("Register"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0, ReturnsVoid: true } method && method.Parameters.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits independently guarded array factory registrations.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered element types.</param>
    private static void GenerateArrayRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<StaticMemberOwner?> candidates)
    {
        var eligible = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var candidate in candidates)
        {
            if (candidate is null)
            {
                continue;
            }

            if (CannotRegisterArrayElement(candidate.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(ArrayElementRegistrationUnsupported, candidate.Location, candidate.Type.ToDisplayString()));
                continue;
            }

            eligible.Add(candidate);
        }

        var registrations = CollectStaticMemberRegistrations(context, compilation, eligible.ToImmutable(), "RPF.XamlArrayRegistration<T>.Register()");
        if (registrations.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedArrayRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className)
            .Append("\n{\n    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlArrayRegistry.DynamicCodeFallbackEnabled)\n        {\n");
        foreach (var type in registrations)
        {
            _ = source.Append("            global::RPF.XamlArrayRegistration<").Append(type).Append(">.Register();\n");
        }

        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfArrayRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Rejects types forbidden as generic type arguments even if their names are accessible.</summary>
    /// <param name="type">The discovered array element type.</param>
    /// <returns>Whether generic registration is impossible for this type.</returns>
    private static bool CannotRegisterArrayElement(ITypeSymbol type) => type switch
    {
        IPointerTypeSymbol or IFunctionPointerTypeSymbol => true,
        IArrayTypeSymbol array => CannotRegisterArrayElement(array.ElementType),
        INamedTypeSymbol named => named.SpecialType == SpecialType.System_Void || named.IsRefLikeType || named.IsStatic || named.IsUnboundGenericType,
        _ => false,
    };
}
