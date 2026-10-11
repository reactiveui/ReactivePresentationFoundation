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

    /// <summary>The opt-in marker that leaves value metadata to an explicit reader.</summary>
    private const string ReaderOnlyAttributeName = "RPF.XamlValueSerializerReaderOnlyAttribute";

    /// <summary>The value serializer registry metadata name.</summary>
    private const string ValueSerializerRegistryName = "RPF.XamlValueSerializerRegistry";

    /// <summary>The serializer type registration method name.</summary>
    private const string SerializerRegistrationName = "RegisterSerializerType";

    /// <summary>The WindowsBase typed converter registration contract.</summary>
    private const string RuntimeConverterContract = "RPF.RuntimeTypeRegistration";

    /// <summary>The start of a generated dynamic-code guard.</summary>
    private const string DynamicCodeGuardStart = "            if (global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)\n            {\n";

    /// <summary>The end of a generated dynamic-code guard.</summary>
    private const string DynamicCodeGuardEnd = "            }\n";

    /// <summary>The WPF serializer metadata name.</summary>
    private const string ValueSerializerTypeName = "System.Windows.Markup.ValueSerializer";

    /// <summary>The value serializer attribute metadata name.</summary>
    private const string SerializerAttributeTypeName = "System.Windows.Markup.ValueSerializerAttribute";

    /// <summary>The component-model converter attribute metadata name.</summary>
    private const string ConverterAttributeTypeName = "System.ComponentModel.TypeConverterAttribute";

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
                var location = typeOf.GetLocation();
                return new(
                    new(type, location),
                    null,
                    FindDeclaredSerializerTypes(type, syntax.SemanticModel.Compilation, location),
                    FindDeclaredConverterType(type, syntax.SemanticModel.Compilation, location));
            }
        }

        return null;
    }

    /// <summary>Finds a direct value type whose static metadata can select a type converter.</summary>
    /// <param name="type">The exact value type.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="location">The discovery call.</param>
    /// <returns>The converter target if supported, otherwise null.</returns>
    private static StaticMemberOwner? FindDeclaredConverterType(ITypeSymbol type, Compilation compilation, Location location)
    {
        if (type is not INamedTypeSymbol { IsRefLikeType: false } named || GetConverterAttribute(compilation) is not { } attribute)
        {
            return null;
        }

        for (var current = named; current is not null; current = current.BaseType)
        {
            if (TryGetDeclaredConverter(current, attribute, out var hasConverter))
            {
                return hasConverter ? new(type, location) : null;
            }
        }

        foreach (var interfaceType in named.AllInterfaces)
        {
            if (interfaceType.DeclaredAccessibility == Accessibility.Public && TryGetDeclaredConverter(interfaceType, attribute, out var hasConverter) && hasConverter)
            {
                return new(type, location);
            }
        }

        return null;
    }

    /// <summary>Finds the component-model converter attribute from the expected framework assembly.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The genuine attribute, or null when unavailable or shadowed.</returns>
    private static INamedTypeSymbol? GetConverterAttribute(Compilation compilation)
    {
        var attribute = compilation.GetTypeByMetadataName(ConverterAttributeTypeName);
        var serializerAttribute = compilation.GetTypeByMetadataName(SerializerAttributeTypeName);
        return attribute is not null && serializerAttribute is not null &&
            SymbolEqualityComparer.Default.Equals(attribute.ContainingAssembly, serializerAttribute.ContainingAssembly) ? attribute : null;
    }

    /// <summary>Checks for type converter metadata declared on one type.</summary>
    /// <param name="type">The type whose metadata is inspected.</param>
    /// <param name="attribute">The genuine converter attribute type.</param>
    /// <param name="hasConverter">Whether the declaration can select a converter.</param>
    /// <returns>Whether the type declares the attribute, including an empty declaration.</returns>
    private static bool TryGetDeclaredConverter(ITypeSymbol type, INamedTypeSymbol attribute, out bool hasConverter)
    {
        foreach (var declaration in type.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(declaration.AttributeClass, attribute))
            {
                hasConverter = declaration.ConstructorArguments.Length == 1 && declaration.ConstructorArguments[0].Value is ITypeSymbol or string { Length: > 0 };
                return true;
            }
        }

        hasConverter = false;
        return false;
    }

    /// <summary>Checks that a call targets the framework's type-based serializer API.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="method">The called method.</param>
    /// <returns>Whether the supported type overload and registry are available.</returns>
    private static bool IsValueSerializerTypeDiscovery(Compilation compilation, IMethodSymbol method)
    {
        var serializer = compilation.GetTypeByMetadataName(ValueSerializerTypeName);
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
        var registry = compilation.GetTypeByMetadataName(ValueSerializerRegistryName);
        return registry is not null && SymbolEqualityComparer.Default.Equals(serializer.ContainingAssembly, registry.ContainingAssembly) &&
            HasBooleanProperty(registry, "ReflectionFallbackEnabled") && HasSerializerRegistration(registry, ValueRegistrationName) && HasSerializerRegistration(registry, SerializerRegistrationName);
    }

    /// <summary>Finds serializer types declared on the selected type, its base classes and interfaces.</summary>
    /// <param name="type">The exact type passed to discovery.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="location">The discovery call used for any diagnostic.</param>
    /// <returns>Statically known serializer types, without selecting runtime provider metadata.</returns>
    private static ImmutableArray<StaticMemberOwner?> FindDeclaredSerializerTypes(ITypeSymbol type, Compilation compilation, Location location)
    {
        if (type is not INamedTypeSymbol named || compilation.GetTypeByMetadataName(SerializerAttributeTypeName) is not { } attribute ||
            compilation.GetTypeByMetadataName(ConverterAttributeTypeName) is not { } componentAttribute ||
            !SymbolEqualityComparer.Default.Equals(attribute.ContainingAssembly, componentAttribute.ContainingAssembly))
        {
            return [];
        }

        var candidates = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        for (var current = named; current is not null; current = current.BaseType)
        {
            AppendDeclaredSerializerTypes(candidates, current, attribute, compilation, location);
        }

        foreach (var interfaceType in named.AllInterfaces)
        {
            if (interfaceType.DeclaredAccessibility == Accessibility.Public)
            {
                AppendDeclaredSerializerTypes(candidates, interfaceType, attribute, compilation, location);
            }
        }

        return candidates.ToImmutable();
    }

    /// <summary>Adds statically identifiable serializer types from declared attributes.</summary>
    /// <param name="candidates">The destination candidates.</param>
    /// <param name="type">The type whose declared metadata is inspected.</param>
    /// <param name="attribute">The genuine attribute type.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="location">The discovery call used for any diagnostic.</param>
    private static void AppendDeclaredSerializerTypes(ImmutableArray<StaticMemberOwner?>.Builder candidates, ITypeSymbol type, INamedTypeSymbol attribute, Compilation compilation, Location location)
    {
        foreach (var declaration in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(declaration.AttributeClass, attribute) || declaration.ConstructorArguments.Length != 1)
            {
                continue;
            }

            var argument = declaration.ConstructorArguments[0];
            ITypeSymbol? serializer = argument.Kind == TypedConstantKind.Type ? argument.Value as ITypeSymbol : null;
            if (serializer is null && argument.Value is string name)
            {
                serializer = FindNamedSerializer(compilation, name);
            }

            if (serializer is not null)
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
        var expected = compilation.GetTypeByMetadataName(SerializerAttributeTypeName);
        var componentAttribute = compilation.GetTypeByMetadataName(ConverterAttributeTypeName);
        var serializer = compilation.GetTypeByMetadataName(ValueSerializerTypeName);
        return expected is not null && componentAttribute is not null && serializer is not null &&
            SymbolEqualityComparer.Default.Equals(expected.ContainingAssembly, componentAttribute.ContainingAssembly) &&
            HasValueSerializerRegistry(compilation, serializer) &&
            SymbolEqualityComparer.Default.Equals(constructor.ContainingType, expected);
    }

    /// <summary>Checks a public feature switch used by generated initializers.</summary>
    /// <param name="registry">The registry type.</param>
    /// <param name="name">The switch property name.</param>
    /// <returns>Whether the switch has the expected shape.</returns>
    private static bool HasBooleanProperty(INamedTypeSymbol registry, string name)
    {
        foreach (var member in registry.GetMembers(name))
        {
            if (member is IPropertySymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, GetMethod.DeclaredAccessibility: Accessibility.Public } property &&
                property.Type.SpecialType == SpecialType.System_Boolean)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds a serializer directly named by an attribute argument.</summary>
    /// <param name="attribute">The source attribute.</param>
    /// <param name="constructor">The selected constructor.</param>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The named serializer, if known.</returns>
    private static StaticMemberOwner? FindSerializerType(AttributeSyntax attribute, IMethodSymbol constructor, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        if (constructor.Parameters.Length != 1 || attribute.ArgumentList?.Arguments.FirstOrDefault() is not { } argument)
        {
            return null;
        }

        if (constructor.Parameters[0].Type.SpecialType == SpecialType.System_String)
        {
            return FindStringSerializer(argument, model, cancellationToken);
        }

        if (constructor.Parameters[0].Type.ToDisplayString() != SystemTypeName ||
            UnwrapParentheses(argument.Expression) is not TypeOfExpressionSyntax typeOf)
        {
            return null;
        }

        var serializerType = model.GetTypeInfo(typeOf.Type, cancellationToken).Type;
        return serializerType is null || serializerType.TypeKind == TypeKind.Error ? null : new(serializerType, typeOf.GetLocation());
    }

    /// <summary>Resolves a constant string-valued attribute argument.</summary>
    /// <param name="argument">The attribute argument.</param>
    /// <param name="model">The consumer semantic model.</param>
    /// <param name="cancellationToken">The generator cancellation token.</param>
    /// <returns>The named serializer, when statically resolvable.</returns>
    private static StaticMemberOwner? FindStringSerializer(AttributeArgumentSyntax argument, SemanticModel model, System.Threading.CancellationToken cancellationToken)
    {
        var value = model.GetConstantValue(argument.Expression, cancellationToken);
        return value.HasValue && value.Value is string name && FindNamedSerializer(model.Compilation, name) is { } named
            ? new(named, argument.GetLocation())
            : null;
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
        var enumValues = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var serializers = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var converters = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var enumConverters = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        CollectValueSerializerCandidates(candidates, values, enumValues, serializers, converters, enumConverters);

        var readerOnly = FindReaderOnlyTypes(compilation);
        var retainedValues = ExcludeReaderOnlyTypes(values, readerOnly);
        var retainedEnumValues = ExcludeReaderOnlyTypes(enumValues, readerOnly);
        var reflectionValues = TakeReflectionMetadataTypes(compilation, retainedValues);
        var valueNames = CollectStaticMemberRegistrations(context, compilation, retainedValues.ToImmutable(), "RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(T))");
        var enumValueNames = CollectStaticMemberRegistrations(context, compilation, retainedEnumValues.ToImmutable(), "RPF.XamlValueSerializerRegistry.RegisterValueType(typeof(T))");
        ReportEnumSerializerLimitations(context, retainedEnumValues);
        var serializerNames = CollectStaticMemberRegistrations(context, compilation, serializers.ToImmutable(), "RPF.XamlValueSerializerRegistry.RegisterSerializerType(typeof(T))");
        var converterContract = FindStandaloneConverterRegistrationContract(compilation);
        var converterNames = converterContract is null ? [] : CollectStaticMemberRegistrations(context, compilation, converters.ToImmutable(), $"{converterContract}<T>.RegisterConverter()");
        var enumNames = converterContract is null ? [] : CollectStaticMemberRegistrations(context, compilation, enumConverters.ToImmutable(), $"{converterContract}<T>.RegisterConverter()");
        var readerNames = CollectStaticMemberRegistrations(
            context,
            compilation,
            reflectionValues.ToImmutable(),
            "RPF.XamlValueSerializerRegistry.RegisterValueTypeAttributeReader(typeof(T), reader)");
        if (AllEmpty(valueNames, enumValueNames, serializerNames, converterNames, enumNames, readerNames))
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
        AppendAttributeReaderRegistrations(source, readerNames, BuildAttributeReaders(reflectionValues));
        AppendSerializerRegistrations(source, SerializerRegistrationName, serializerNames);
        AppendEnumValueRegistrations(source, enumValueNames);
        _ = source.Append("        }\n");
        AppendConverterRegistrations(source, converterContract, converterNames, enumNames);

        _ = source.Append("    }\n}\n");
        context.AddSource("RpfValueSerializerRegistrations.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>Finds exact types explicitly managed by attribute readers in the consumer assembly.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The explicitly opted-out types.</returns>
    private static HashSet<ITypeSymbol> FindReaderOnlyTypes(Compilation compilation)
    {
        var types = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        var registry = compilation.GetTypeByMetadataName(ValueSerializerRegistryName);
        var marker = registry?.ContainingAssembly.GetTypeByMetadataName(ReaderOnlyAttributeName);
        if (marker is null)
        {
            return types;
        }

        foreach (var attribute in compilation.Assembly.GetAttributes())
        {
            if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, marker) &&
                attribute.ConstructorArguments.Length == 1 &&
                attribute.ConstructorArguments[0].Value is ITypeSymbol { TypeKind: not TypeKind.Error } type)
            {
                _ = types.Add(type);
            }
        }

        return types;
    }

    /// <summary>Leaves explicitly managed types out of generated broad value metadata.</summary>
    /// <param name="candidates">The discovered value types.</param>
    /// <param name="readerOnly">The exact types managed by explicit readers.</param>
    /// <returns>The remaining candidates in their original order.</returns>
    private static ImmutableArray<StaticMemberOwner?>.Builder ExcludeReaderOnlyTypes(
        ImmutableArray<StaticMemberOwner?>.Builder candidates,
        HashSet<ITypeSymbol> readerOnly)
    {
        var retained = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        foreach (var candidate in candidates)
        {
            if (candidate is null || !readerOnly.Contains(candidate.Type))
            {
                retained.Add(candidate);
            }
        }

        return retained;
    }

    /// <summary>Finds the standalone contract when WindowsBase does not own converter registration.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The standalone contract, if available.</returns>
    private static string? FindStandaloneConverterRegistrationContract(Compilation compilation)
    {
        var contract = FindConverterRegistrationContract(compilation);
        return contract == RuntimeConverterContract ? null : contract;
    }

    /// <summary>Adds direct-call converter targets to the existing WindowsBase registration batch.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The serializer candidates.</param>
    /// <param name="converters">The existing converter registrations.</param>
    /// <param name="enumConverters">New enum registrations requiring dynamic code.</param>
    private static void CollectSerializerRuntimeConverters(
        in SourceProductionContext context,
        Compilation compilation,
        ImmutableArray<ValueSerializerCandidate?> candidates,
        Dictionary<INamedTypeSymbol, Location> converters,
        Dictionary<INamedTypeSymbol, Location> enumConverters)
    {
        if (FindConverterRegistrationContract(compilation) != RuntimeConverterContract)
        {
            return;
        }

        foreach (var candidate in candidates)
        {
            if (candidate?.ConverterType is not { Type: INamedTypeSymbol type } converter || converters.ContainsKey(type))
            {
                continue;
            }

            if (ContainsDiagnosticReference(type))
            {
                context.ReportDiagnostic(Diagnostic.Create(ExplicitRegistrationRequired, converter.Location, type.ToDisplayString(), "RPF.RuntimeTypeRegistration<T>.RegisterConverter()"));
                continue;
            }

            var destination = type.TypeKind == TypeKind.Enum ? enumConverters : converters;
            if (!destination.ContainsKey(type))
            {
                destination.Add(type, converter.Location);
            }
        }
    }

    /// <summary>Writes new enum converter registrations only when dynamic code is available.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="source">The generated source.</param>
    /// <param name="types">The enum converter candidates.</param>
    private static void AppendDynamicEnumRuntimeConverters(in SourceProductionContext context, Compilation compilation, StringBuilder source, Dictionary<INamedTypeSymbol, Location> types)
    {
        if (types.Count == 0)
        {
            return;
        }

        _ = source.Append(DynamicCodeGuardStart);
        AppendRegistrations(context, compilation, source, types, initializer: false);
        _ = source.Append(DynamicCodeGuardEnd);
    }

    /// <summary>Writes enum value registrations only for dynamic-code runtimes.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="types">The enum types.</param>
    private static void AppendEnumValueRegistrations(StringBuilder source, List<string> types)
    {
        if (types.Count == 0)
        {
            return;
        }

        _ = source.Append(DynamicCodeGuardStart);
        AppendSerializerRegistrations(source, ValueRegistrationName, types, "                ");
        _ = source.Append(DynamicCodeGuardEnd);
    }

    /// <summary>Separates value, serializer and converter type candidates.</summary>
    /// <param name="candidates">The source candidates.</param>
    /// <param name="values">The value types.</param>
    /// <param name="enumValues">The enum value types.</param>
    /// <param name="serializers">The serializer types.</param>
    /// <param name="converters">The converter target types.</param>
    /// <param name="enumConverters">The enum converter target types.</param>
    private static void CollectValueSerializerCandidates(
        ImmutableArray<ValueSerializerCandidate?> candidates,
        ImmutableArray<StaticMemberOwner?>.Builder values,
        ImmutableArray<StaticMemberOwner?>.Builder enumValues,
        ImmutableArray<StaticMemberOwner?>.Builder serializers,
        ImmutableArray<StaticMemberOwner?>.Builder converters,
        ImmutableArray<StaticMemberOwner?>.Builder enumConverters)
    {
        foreach (var candidate in candidates)
        {
            if (candidate?.ValueType is { } value)
            {
                (value.Type.TypeKind == TypeKind.Enum ? enumValues : values).Add(value);
            }

            if (candidate?.SerializerType is { } serializer)
            {
                serializers.Add(serializer);
            }

            if (candidate?.ConverterType is { } converter)
            {
                (converter.Type.TypeKind == TypeKind.Enum ? enumConverters : converters).Add(converter);
            }

            AddDeclaredSerializerTypes(serializers, candidate);
        }
    }

    /// <summary>Reports that enum metadata registration cannot currently be generated for Native AOT.</summary>
    /// <param name="context">The generator output sink.</param>
    /// <param name="values">The enum value candidates.</param>
    private static void ReportEnumSerializerLimitations(in SourceProductionContext context, ImmutableArray<StaticMemberOwner?>.Builder values)
    {
        var reported = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var value in values)
        {
            if (value is not null && reported.Add(value.Type))
            {
                context.ReportDiagnostic(Diagnostic.Create(EnumSerializerAotUnsupported, value.Location, value.Type.ToDisplayString()));
            }
        }
    }

    /// <summary>Writes converter registration under the converter feature switch.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="contract">The selected registration contract.</param>
    /// <param name="types">The non-enum converter targets.</param>
    /// <param name="enumTypes">The enum converter targets supported when dynamic code is available.</param>
    private static void AppendConverterRegistrations(StringBuilder source, string? contract, List<string> types, List<string> enumTypes)
    {
        if (types.Count == 0 && enumTypes.Count == 0)
        {
            return;
        }

        _ = source.Append("        if (!global::RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled)\n        {\n");
        AppendConverterTypeNames(source, contract!, types, "            ");
        if (enumTypes.Count != 0)
        {
            _ = source.Append("            if (global::System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)\n            {\n");
            AppendConverterTypeNames(source, contract!, enumTypes, "                ");
            _ = source.Append("            }\n");
        }

        _ = source.Append("        }\n");
    }

    /// <summary>Writes typed converter registration calls.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="contract">The selected registration contract.</param>
    /// <param name="types">The converter targets.</param>
    /// <param name="indent">The indentation for each call.</param>
    private static void AppendConverterTypeNames(StringBuilder source, string contract, List<string> types, string indent)
    {
        foreach (var type in types)
        {
            _ = source.Append(indent).Append("global::").Append(contract).Append('<').Append(type).Append(">.RegisterConverter();\n");
        }
    }

    /// <summary>Chooses an available typed registration contract for converter discovery.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The registration type name, or null if the required contracts are absent.</returns>
    private static string? FindConverterRegistrationContract(Compilation compilation)
    {
        var registry = compilation.GetTypeByMetadataName(ValueSerializerRegistryName);
        var serializer = compilation.GetTypeByMetadataName(ValueSerializerTypeName);
        var standalone = compilation.GetTypeByMetadataName("RPF.XamlValueSerializerRegistration`1");
        return registry is not null && serializer is not null && standalone is not null &&
            SymbolEqualityComparer.Default.Equals(serializer.ContainingAssembly, standalone.ContainingAssembly) &&
            HasBooleanProperty(registry, "ConverterReflectionFallbackEnabled") && HasConverterRegistrationMethod(standalone)
            ? FindRuntimeConverterRegistrationContract(compilation) ?? "RPF.XamlValueSerializerRegistration"
            : null;
    }

    /// <summary>Finds the WindowsBase converter registration contract when available.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <returns>The runtime registration type name, or null.</returns>
    private static string? FindRuntimeConverterRegistrationContract(Compilation compilation)
    {
        var runtime = compilation.GetTypeByMetadataName("RPF.RuntimeTypeRegistry");
        var runtimeRegistration = compilation.GetTypeByMetadataName("RPF.RuntimeTypeRegistration`1");
        return runtime is not null && runtimeRegistration is not null &&
            SymbolEqualityComparer.Default.Equals(runtime.ContainingAssembly, runtimeRegistration.ContainingAssembly) &&
            HasConverterRegistrationMethod(runtimeRegistration)
            ? RuntimeConverterContract
            : null;
    }

    /// <summary>Checks the public non-generic registration method on a generic registration type.</summary>
    /// <param name="type">The generic registration type.</param>
    /// <returns>Whether it exposes the expected method.</returns>
    private static bool HasConverterRegistrationMethod(INamedTypeSymbol type)
    {
        if (!type.IsStatic || type.DeclaredAccessibility != Accessibility.Public || type.Arity != 1 || HasTypeParameterConstraints(type.TypeParameters[0]))
        {
            return false;
        }

        foreach (var member in type.GetMembers("RegisterConverter"))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0 } method && method.Parameters.IsEmpty)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks constraints that would make the generated closed registration invalid.</summary>
    /// <param name="parameter">The generic type parameter.</param>
    /// <returns>Whether the type has a restrictive generic constraint.</returns>
    private static bool HasTypeParameterConstraints(ITypeParameterSymbol parameter) =>
        parameter.HasReferenceTypeConstraint || parameter.HasValueTypeConstraint || parameter.HasUnmanagedTypeConstraint ||
        parameter.HasConstructorConstraint || parameter.HasNotNullConstraint || !parameter.ConstraintTypes.IsEmpty;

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
    /// <param name="indent">The indentation for each call.</param>
    private static void AppendSerializerRegistrations(StringBuilder source, string method, List<string> types, string indent = "            ")
    {
        foreach (var type in types)
        {
            _ = source.Append(indent).Append("global::RPF.XamlValueSerializerRegistry.").Append(method).Append("(typeof(").Append(type).Append("));\n");
        }
    }

    /// <summary>Records the value and serializer types selected by a source candidate.</summary>
    /// <param name="valueType">The attributed value type, if any.</param>
    /// <param name="serializerType">The directly named serializer type, if any.</param>
    /// <param name="declaredSerializerTypes">Serializer types from the value type's static hierarchy.</param>
    /// <param name="converterType">The value type requiring converter registration, if known.</param>
    private sealed class ValueSerializerCandidate(
        StaticMemberOwner? valueType,
        StaticMemberOwner? serializerType,
        ImmutableArray<StaticMemberOwner?> declaredSerializerTypes = default,
        StaticMemberOwner? converterType = null)
    {
        /// <summary>Gets the attributed value type.</summary>
        internal StaticMemberOwner? ValueType { get; } = valueType;

        /// <summary>Gets the directly named serializer type.</summary>
        internal StaticMemberOwner? SerializerType { get; } = serializerType;

        /// <summary>Gets statically declared serializer types for a discovery call.</summary>
        internal ImmutableArray<StaticMemberOwner?> DeclaredSerializerTypes { get; } = declaredSerializerTypes;

        /// <summary>Gets a value type whose declared metadata can select a converter.</summary>
        internal StaticMemberOwner? ConverterType { get; } = converterType;
    }
}
