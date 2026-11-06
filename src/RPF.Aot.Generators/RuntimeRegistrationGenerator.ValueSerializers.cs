// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;

namespace RPF.Aot.Generators;

/// <summary>Preserves types named by source value serializer attributes.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The serializer discovery method name.</summary>
    private const string SerializerDiscoveryName = "GetSerializerFor";

    /// <summary>The system type name used in registry contracts.</summary>
    private const string SystemTypeName = "System.Type";

    /// <summary>The value type registration method name.</summary>
    private const string ValueRegistrationName = "RegisterValueType";

    /// <summary>The serializer type registration method name.</summary>
    private const string SerializerRegistrationName = "RegisterSerializerType";

    /// <summary>The argument count for discovery with a context.</summary>
    private const int SerializerContextArity = 2;

    /// <summary>Finds serializer attributes and direct serializer discovery calls.</summary>
    /// <param name="syntax">The candidate source node and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The selected candidate, when supported.</returns>
    private static ValueSerializerCandidate? FindValueSerializerCandidate(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken) =>
        syntax.Node is AttributeSyntax ? FindValueSerializerAttribute(syntax, cancellationToken) : FindValueSerializerCall(syntax, cancellationToken);

    /// <summary>Finds a direct typeof argument to the WPF type discovery overload.</summary>
    /// <param name="syntax">The candidate invocation and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The exact value type, when statically known.</returns>
    private static ValueSerializerCandidate? FindValueSerializerCall(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
    {
        var invocation = (InvocationExpressionSyntax)syntax.Node;
        if (syntax.SemanticModel.GetOperation(invocation, cancellationToken) is not IInvocationOperation operation ||
            !IsValueSerializerTypeDiscovery(syntax.SemanticModel.Compilation, operation.TargetMethod))
        {
            return null;
        }

        foreach (var argument in operation.Arguments)
        {
            if (argument.Parameter?.Ordinal == 0 && argument.Syntax is ArgumentSyntax source &&
                UnwrapParentheses(source.Expression) is TypeOfExpressionSyntax typeOf &&
                syntax.SemanticModel.GetTypeInfo(typeOf.Type, cancellationToken).Type is { TypeKind: not TypeKind.Error } type)
            {
                return new(new(type, typeOf.GetLocation()), null, FindDeclaredSerializerTypes(type, syntax.SemanticModel.Compilation, typeOf.GetLocation()));
            }
        }

        return null;
    }

    /// <summary>Checks that a call targets the framework's type-based serializer API.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="method">The called method.</param>
    /// <returns>Whether the supported type overload and registry are available.</returns>
    private static bool IsValueSerializerTypeDiscovery(Compilation compilation, IMethodSymbol method)
    {
        var serializer = compilation.GetTypeByMetadataName("System.Windows.Markup.ValueSerializer");
        return serializer is not null && HasValueSerializerRegistry(compilation, serializer) && IsValueSerializerTypeSignature(compilation, method, serializer);
    }

    /// <summary>Checks the method's declaring type and exact discovery signature.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="method">The called method.</param>
    /// <param name="serializer">The genuine serializer type.</param>
    /// <returns>Whether this is a supported type overload.</returns>
    private static bool IsValueSerializerTypeSignature(Compilation compilation, IMethodSymbol method, INamedTypeSymbol serializer)
    {
        return SymbolEqualityComparer.Default.Equals(serializer, method.ContainingType) &&
            method.IsStatic && method.MethodKind == MethodKind.Ordinary && method.Name == SerializerDiscoveryName && method.Arity == 0 &&
            SymbolEqualityComparer.Default.Equals(serializer, method.ReturnType) && HasTypeDiscoveryParameters(compilation, method);
    }

    /// <summary>Checks the parameters of a type-based serializer discovery overload.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="method">The called method.</param>
    /// <returns>Whether its parameters match the WPF API.</returns>
    private static bool HasTypeDiscoveryParameters(Compilation compilation, IMethodSymbol method)
    {
        var runtimeType = compilation.GetSpecialType(SpecialType.System_Object).ContainingAssembly.GetTypeByMetadataName(SystemTypeName);
        var context = compilation.GetTypeByMetadataName("System.Windows.Markup.IValueSerializerContext");
        return method.Parameters.Length is 1 or SerializerContextArity &&
            method.Parameters[0].RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(runtimeType, method.Parameters[0].Type) &&
            (method.Parameters.Length == 1 || (context is not null && method.Parameters[1].RefKind == RefKind.None &&
                SymbolEqualityComparer.Default.Equals(context, method.Parameters[1].Type)));
    }

    /// <summary>Checks whether the serializer's assembly exposes the matching registration contract.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="serializer">The genuine serializer type.</param>
    /// <returns>Whether all required registry members are available.</returns>
    private static bool HasValueSerializerRegistry(Compilation compilation, INamedTypeSymbol serializer)
    {
        var registry = compilation.GetTypeByMetadataName("RPF.XamlValueSerializerRegistry");
        return registry is not null && SymbolEqualityComparer.Default.Equals(serializer.ContainingAssembly, registry.ContainingAssembly) &&
            HasSerializerSwitch(registry) && HasSerializerRegistration(registry, ValueRegistrationName) && HasSerializerRegistration(registry, SerializerRegistrationName);
    }

    /// <summary>Finds serializer types declared on the selected type, its base classes and interfaces.</summary>
    /// <param name="type">The exact type passed to discovery.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="location">The discovery call used for any diagnostic.</param>
    /// <returns>Statically known serializer types, without selecting runtime provider metadata.</returns>
    private static ImmutableArray<StaticMemberOwner?> FindDeclaredSerializerTypes(ITypeSymbol type, Compilation compilation, Location location)
    {
        if (type is not INamedTypeSymbol named || compilation.GetTypeByMetadataName("System.Windows.Markup.ValueSerializerAttribute") is not { } attribute ||
            compilation.GetTypeByMetadataName("System.ComponentModel.TypeConverterAttribute") is not { } componentAttribute ||
            !SymbolEqualityComparer.Default.Equals(attribute.ContainingAssembly, componentAttribute.ContainingAssembly))
        {
            return [];
        }

        var candidates = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        for (var current = named; current is not null; current = current.BaseType)
        {
            AppendDeclaredSerializerTypes(candidates, current, attribute, location);
        }

        foreach (var interfaceType in named.AllInterfaces)
        {
            AppendDeclaredSerializerTypes(candidates, interfaceType, attribute, location);
        }

        return candidates.ToImmutable();
    }

    /// <summary>Adds direct type-valued serializer attributes without resolving string names.</summary>
    /// <param name="candidates">The destination candidates.</param>
    /// <param name="type">The type whose declared metadata is inspected.</param>
    /// <param name="attribute">The genuine attribute type.</param>
    /// <param name="location">The discovery call used for any diagnostic.</param>
    private static void AppendDeclaredSerializerTypes(ImmutableArray<StaticMemberOwner?>.Builder candidates, ITypeSymbol type, INamedTypeSymbol attribute, Location location)
    {
        foreach (var declaration in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(declaration.AttributeClass, attribute) && declaration.ConstructorArguments.Length == 1 &&
                declaration.ConstructorArguments[0] is { Kind: TypedConstantKind.Type, Value: ITypeSymbol serializer })
            {
                candidates.Add(new(serializer, location));
            }
        }
    }

    /// <summary>Finds a genuine value serializer attribute and its directly named types.</summary>
    /// <param name="syntax">The candidate attribute and semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The value and serializer types, if this is a supported attribute.</returns>
    private static ValueSerializerCandidate? FindValueSerializerAttribute(GeneratorSyntaxContext syntax, System.Threading.CancellationToken cancellationToken)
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
        return expected is not null && componentAttribute is not null && serializer is not null &&
            SymbolEqualityComparer.Default.Equals(expected.ContainingAssembly, componentAttribute.ContainingAssembly) &&
            HasValueSerializerRegistry(compilation, serializer) &&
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
        if (constructor.Parameters.Length != 1 || constructor.Parameters[0].Type.ToDisplayString() != SystemTypeName ||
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
                method.Parameters[0].Type.ToDisplayString() == SystemTypeName)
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
    private static void GenerateValueSerializerRegistrations(in SourceProductionContext context, Compilation compilation, ImmutableArray<ValueSerializerCandidate?> candidates)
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

            AddDeclaredSerializerTypes(serializers, candidate);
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
        AppendSerializerRegistrations(source, ValueRegistrationName, valueNames);
        AppendSerializerRegistrations(source, SerializerRegistrationName, serializerNames);
        _ = source.Append("        }\n    }\n}\n");
        context.AddSource("RpfValueSerializerRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Adds statically declared serializer candidates from a discovery call.</summary>
    /// <param name="destination">The registration candidates.</param>
    /// <param name="candidate">The source candidate.</param>
    private static void AddDeclaredSerializerTypes(ImmutableArray<StaticMemberOwner?>.Builder destination, ValueSerializerCandidate? candidate)
    {
        if (candidate?.DeclaredSerializerTypes.IsDefaultOrEmpty != false)
        {
            return;
        }

        destination.AddRange(candidate.DeclaredSerializerTypes);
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

    /// <summary>Records the value and serializer types selected by a source candidate.</summary>
    /// <param name="valueType">The attributed value type, if any.</param>
    /// <param name="serializerType">The directly named serializer type, if any.</param>
    /// <param name="declaredSerializerTypes">Serializer types from the value type's static hierarchy.</param>
    private sealed class ValueSerializerCandidate(StaticMemberOwner? valueType, StaticMemberOwner? serializerType, ImmutableArray<StaticMemberOwner?> declaredSerializerTypes = default)
    {
        /// <summary>Gets the attributed value type.</summary>
        internal StaticMemberOwner? ValueType { get; } = valueType;

        /// <summary>Gets the directly named serializer type.</summary>
        internal StaticMemberOwner? SerializerType { get; } = serializerType;

        /// <summary>Gets statically declared serializer types for a discovery call.</summary>
        internal ImmutableArray<StaticMemberOwner?> DeclaredSerializerTypes { get; } = declaredSerializerTypes;
    }
}
