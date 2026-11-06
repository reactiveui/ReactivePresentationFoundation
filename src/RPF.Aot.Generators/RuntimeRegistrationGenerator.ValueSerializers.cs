// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Preserves types named by source value serializer attributes.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>Finds a genuine value serializer attribute and its directly named types.</summary>
    /// <param name="syntax">The candidate attribute and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The value and serializer types, if this is a supported attribute.</returns>
    private static SerializerAttributeCandidate? FindValueSerializerAttribute(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var attribute = (AttributeSyntax)syntax.Node;
        if (attribute.Parent is not AttributeListSyntax list ||
            syntax.SemanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol constructor ||
            !IsValueSerializerAttribute(syntax.SemanticModel.Compilation, constructor))
        {
            return null;
        }

        var valueType = list.Parent switch
        {
            BaseTypeDeclarationSyntax declaration => syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) as ITypeSymbol,
            DelegateDeclarationSyntax declaration => syntax.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) as ITypeSymbol,
            _ => null,
        };
        return new(valueType is null ? null : new(valueType, attribute.GetLocation()), FindSerializerType(attribute, constructor, syntax.SemanticModel, cancellationToken));
    }

    /// <summary>Verifies the genuine attribute and the matching serializer registry.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="constructor">The selected attribute constructor.</param>
    /// <returns>Whether the expected contracts are available.</returns>
    private static bool IsValueSerializerAttribute(Compilation compilation, IMethodSymbol constructor)
    {
        var expected = compilation.GetTypeByMetadataName("System.Windows.Markup.ValueSerializerAttribute");
        var componentAttribute = compilation.GetTypeByMetadataName("System.ComponentModel.TypeConverterAttribute");
        var serializer = compilation.GetTypeByMetadataName("System.Windows.Markup.ValueSerializer");
        var registry = compilation.GetTypeByMetadataName("RPF.XamlValueSerializerRegistry");
        return expected is not null && componentAttribute is not null && serializer is not null && registry is not null &&
            SymbolEqualityComparer.Default.Equals(expected.ContainingAssembly, componentAttribute.ContainingAssembly) &&
            SymbolEqualityComparer.Default.Equals(serializer.ContainingAssembly, registry.ContainingAssembly) &&
            HasSerializerSwitch(registry) &&
            HasSerializerRegistration(registry, "RegisterValueType") && HasSerializerRegistration(registry, "RegisterSerializerType") &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, expected);
    }

    /// <summary>Checks the public feature switch used by generated initializers.</summary>
    /// <param name="registry">The registry type.</param>
    /// <returns>Whether the switch has the expected shape.</returns>
    private static bool HasSerializerSwitch(INamedTypeSymbol registry)
    {
        foreach (var member in registry.GetMembers("ReflectionFallbackEnabled"))
        {
            if (member is IPropertySymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public } property &&
                property.Type.SpecialType == SpecialType.System_Boolean)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds a serializer directly named by a typeof attribute argument.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The named serializer, if known.</returns>
    private static StaticMemberOwner? FindSerializerType(AttributeSyntax attribute, IMethodSymbol constructor, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        if (constructor.Parameters.Length != 1 || constructor.Parameters[0].Type.ToDisplayString() != "System.Type" ||
            attribute.ArgumentList?.Arguments.FirstOrDefault() is not { } argument ||
            UnwrapParentheses(argument.Expression) is not TypeOfExpressionSyntax typeOf)
        {
            return null;
        }

        var serializerType = model.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return serializerType is null || serializerType.TypeKind == TypeKind.Error ? null : new(serializerType, typeOf.GetLocation());
    }

    /// <summary>Checks the registry method's callable public shape.</summary>
    /// <param name="registry">The registry type.</param>
    /// <param name="name">The registration method name.</param>
    /// <returns>Whether a matching method exists.</returns>
    private static bool HasSerializerRegistration(INamedTypeSymbol registry, string name)
    {
        foreach (var member in registry.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public } method &&
                method.Arity == 0 && method.Parameters.Length == 1 && method.Parameters[0].RefKind == RefKind.None &&
                method.Parameters[0].Type.ToDisplayString() == "System.Type")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Emits the independently guarded registrations needed by source attributes.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The discovered attributes.</param>
    private static void GenerateValueSerializerRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<SerializerAttributeCandidate?> candidates)
    {
        if (candidates.IsDefaultOrEmpty)
        {
            return;
        }

        var values = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var serializers = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var candidate in candidates)
        {
            if (candidate?.ValueType is { } value)
            {
                values.Add(value);
            }

            if (candidate?.SerializerType is { } serializer)
            {
                serializers.Add(serializer);
            }
        }

        var valueNames = CollectStaticMemberRegistrations(context, compilation, values.ToImmutable(), "RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(T))");
        var serializerNames = CollectStaticMemberRegistrations(context, compilation, serializers.ToImmutable(), "RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(T))");
        if (valueNames.Count == 0 && serializerNames.Count == 0)
        {
            return;
        }

        var className = new StringBuilder("RpfGeneratedValueSerializerRegistrations");
        while (HasGlobalMember(compilation, className.ToString()))
        {
            _ = className.Append('_');
        }

        var source = new StringBuilder("// <auto-generated/>\n#nullable enable\ninternal static class ").Append(className).Append("\n{\n")
            .Append("    [global::System.Runtime.CompilerServices.ModuleInitializer]\n    internal static void Initialize()\n    {\n")
            .Append("        if (!global::RPF.XamlValueSerializerRegistry.ReflectionFallbackEnabled)\n")
            .Append("        {\n");
        AppendSerializerRegistrations(source, "RegisterValueType", valueNames);
        AppendSerializerRegistrations(source, "RegisterSerializerType", serializerNames);
        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfValueSerializerRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Writes one kind of serializer registration.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="method">The registry method.</param>
    /// <param name="types">The generated type names.</param>
    private static void AppendSerializerRegistrations(StringBuilder source, string method, List<string> types)
    {
        foreach (var type in types)
        {
            _ = source.Append("            global::RPF.XamlValueSerializerRegistry.").Append(method).Append("(typeof(").Append(type).Append("));\n");
        }
    }

    /// <summary>Records the type and serializer selected by a source attribute.</summary>
    /// <param name="valueType">The attributed value type, if any.</param>
    /// <param name="serializerType">The directly named serializer type, if any.</param>
    private sealed class SerializerAttributeCandidate(StaticMemberOwner? valueType, StaticMemberOwner? serializerType)
    {
        /// <summary>Gets the attributed value type.</summary>
        internal StaticMemberOwner? ValueType { get; } = valueType;

        /// <summary>Gets the directly named serializer type.</summary>
        internal StaticMemberOwner? SerializerType { get; } = serializerType;
    }
}
