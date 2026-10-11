// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Aot.Generators;

/// <summary>Keeps the reflection types of the base class library out of registrations that preserve all members.</summary>
public sealed partial class RuntimeRegistrationGenerator
{
    /// <summary>The namespace of <c>System.Type</c>.</summary>
    private const string SystemNamespaceName = "System";

    /// <summary>The namespace of the reflection metadata types.</summary>
    private const string ReflectionNamespaceName = "System.Reflection";

    /// <summary>The name of <c>System.Type</c>.</summary>
    private const string TypeName = "Type";

    /// <summary>The registry method that supplies the current attributes of a value type.</summary>
    private const string AttributeReaderRegistrationName = "RegisterValueTypeAttributeReader";

    /// <summary>The attribute that states which members of a type the annotated code needs.</summary>
    private const string MemberRequirementAttributeName = "System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembersAttribute";

    /// <summary>The reader that reports no attributes.</summary>
    private const string EmptyAttributeReader = "static () => global::System.ComponentModel.AttributeCollection.Empty";

    /// <summary>The number of parameters of the attribute reader registration.</summary>
    private const int AttributeReaderParameterCount = 2;

    /// <summary>The registry method that records a type whose schema members are not enumerated.</summary>
    private const string MemberlessRegistrationName = "RegisterMemberless";

    /// <summary>Checks whether a type is <c>System.Type</c> or one of the reflection metadata types of the base class library.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>Whether registering the type with all members would keep every annotated member of the reflection API.</returns>
    private static bool IsReflectionMetadataType(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (IsReflectionMetadataRoot(current))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a type must be recorded without metadata because keeping all its members would keep annotated reflection APIs.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>Whether it is a reflection metadata type, or has annotated public members.</returns>
    private static bool NeedsMetadataFreeRegistration(ITypeSymbol type) =>
        IsReflectionMetadataType(type) || (type is INamedTypeSymbol named && HasAnnotatedMemberRequirements(named));

    /// <summary>Checks the declared type against the reflection metadata roots.</summary>
    /// <param name="type">The declared type.</param>
    /// <returns>Whether it is one of the roots.</returns>
    private static bool IsReflectionMetadataRoot(INamedTypeSymbol type)
    {
        if (type.ContainingType is not null || type.ContainingNamespace is not { } containing)
        {
            return false;
        }

        var name = containing.ToDisplayString();
        return name == SystemNamespaceName
            ? type.Name == TypeName
            : name == ReflectionNamespaceName && type.Name is "MemberInfo" or "Assembly" or "Module" or "ParameterInfo";
    }

    /// <summary>Moves the reflection metadata types out of a candidate list when the paired registry can record them without metadata.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="candidates">The value type candidates. Reflection metadata types are removed.</param>
    /// <returns>The removed reflection metadata types.</returns>
    private static ImmutableArray<StaticMemberOwner?>.Builder TakeReflectionMetadataTypes(Compilation compilation, ImmutableArray<StaticMemberOwner?>.Builder candidates)
    {
        var taken = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        if (compilation.GetTypeByMetadataName(ValueSerializerRegistryName) is not { } registry || !HasRegistryMethod(registry, AttributeReaderRegistrationName, AttributeReaderParameterCount))
        {
            return taken;
        }

        for (var index = candidates.Count - 1; index >= 0; index--)
        {
            if (candidates[index] is { } candidate && (NeedsMetadataFreeRegistration(candidate.Type) || ReachesEnumMetadata(candidate.Type)))
            {
                taken.Add(candidate);
                candidates.RemoveAt(index);
            }
        }

        return taken;
    }

    /// <summary>Checks whether keeping all members of a type keeps an enum, whose inherited <c>Enum.GetValues(Type)</c> needs dynamic code.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>Whether the type or a base class declares an enum, directly or inside a nested type.</returns>
    private static bool ReachesEnumMetadata(ITypeSymbol type)
    {
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            if (DeclaresEnum(current))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether a type declares an enum, directly or inside a nested type.</summary>
    /// <param name="type">The declaring type.</param>
    /// <returns>Whether an enum is declared.</returns>
    private static bool DeclaresEnum(INamedTypeSymbol type)
    {
        foreach (var nested in type.GetTypeMembers())
        {
            if (nested.TypeKind == TypeKind.Enum || DeclaresEnum(nested))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether registering the type with its public members would keep annotated members of the type.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>Whether a public constructor or method of the type or of a base class has an annotated parameter or return value.</returns>
    private static bool HasAnnotatedMemberRequirements(INamedTypeSymbol type)
    {
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IMethodSymbol { DeclaredAccessibility: Accessibility.Public } method && HasAnnotatedSignature(method))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks the return value and parameters of a method for member requirements.</summary>
    /// <param name="method">The method or constructor.</param>
    /// <returns>Whether any of them carries the member requirements attribute.</returns>
    private static bool HasAnnotatedSignature(IMethodSymbol method)
    {
        foreach (var attribute in method.GetReturnTypeAttributes())
        {
            if (IsMemberRequirement(attribute))
            {
                return true;
            }
        }

        foreach (var parameter in method.Parameters)
        {
            foreach (var attribute in parameter.GetAttributes())
            {
                if (IsMemberRequirement(attribute))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Checks for the attribute that states which members of a type the code needs.</summary>
    /// <param name="attribute">The attribute data.</param>
    /// <returns>Whether it is the member requirements attribute.</returns>
    private static bool IsMemberRequirement(AttributeData attribute) =>
        attribute.AttributeClass?.ToDisplayString() == MemberRequirementAttributeName;

    /// <summary>Separates the reflection metadata types from discovered candidates when the registry can record them without metadata.</summary>
    /// <param name="registry">The paired registry.</param>
    /// <param name="method">The registry method that records a type without metadata.</param>
    /// <param name="candidates">The discovered types. Reflection metadata types are removed.</param>
    /// <returns>The removed reflection metadata types.</returns>
    private static ImmutableArray<StaticMemberOwner?> ExtractReflectionMetadataTypes(INamedTypeSymbol registry, string method, ref ImmutableArray<StaticMemberOwner?> candidates)
    {
        if (candidates.IsDefaultOrEmpty || !HasRegistryMethod(registry, method, 1))
        {
            return ImmutableArray<StaticMemberOwner?>.Empty;
        }

        var reflection = ImmutableArray.CreateBuilder<StaticMemberOwner?>();
        var remaining = ImmutableArray.CreateBuilder<StaticMemberOwner?>(candidates.Length);
        foreach (var candidate in candidates)
        {
            if (candidate is not null && NeedsMetadataFreeRegistration(candidate.Type))
            {
                reflection.Add(candidate);
                continue;
            }

            remaining.Add(candidate);
        }

        candidates = remaining.ToImmutable();
        return reflection.ToImmutable();
    }

    /// <summary>Checks that the registry has a public static method with the given name and parameter count.</summary>
    /// <param name="registry">The registry type.</param>
    /// <param name="name">The method name.</param>
    /// <param name="parameterCount">The number of parameters.</param>
    /// <returns>Whether a matching method exists and takes <c>System.Type</c> first.</returns>
    private static bool HasRegistryMethod(INamedTypeSymbol registry, string name, int parameterCount)
    {
        foreach (var member in registry.GetMembers(name))
        {
            if (member is IMethodSymbol { IsStatic: true, DeclaredAccessibility: Accessibility.Public, Arity: 0 } method &&
                method.Parameters.Length == parameterCount && method.Parameters[0].Type.ToDisplayString() == SystemTypeName)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks whether every list is empty.</summary>
    /// <param name="lists">The lists of generated type names.</param>
    /// <returns>Whether no list has an entry.</returns>
    private static bool AllEmpty(params List<string>[] lists)
    {
        foreach (var list in lists)
        {
            if (list.Count != 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes attribute readers that report only the converter and serializer attributes the type declares.</summary>
    /// <param name="source">The generated source.</param>
    /// <param name="types">The generated type names.</param>
    /// <param name="readers">The reader expressions by generated type name. Types without an entry report no attributes.</param>
    private static void AppendAttributeReaderRegistrations(StringBuilder source, List<string> types, Dictionary<string, string> readers)
    {
        foreach (var type in types)
        {
            var reader = readers.TryGetValue(type, out var expression) ? expression : EmptyAttributeReader;
            _ = source.Append("            global::RPF.XamlValueSerializerRegistry.").Append(AttributeReaderRegistrationName).Append("(typeof(").Append(type)
                .Append("), ").Append(reader).Append(");\n");
        }
    }

    /// <summary>Builds the attribute reader expression of each type that declares converter or serializer attributes.</summary>
    /// <param name="owners">The reflection metadata types and annotated value types.</param>
    /// <returns>The reader expressions by generated type name.</returns>
    private static Dictionary<string, string> BuildAttributeReaders(ImmutableArray<StaticMemberOwner?>.Builder owners)
    {
        var readers = new Dictionary<string, string>(owners.Count, StringComparer.Ordinal);
        foreach (var owner in owners)
        {
            if (owner is not null && BuildAttributeReader(owner.Type) is { } reader)
            {
                readers[RuntimeTypeName(owner.Type)] = reader;
            }
        }

        return readers;
    }

    /// <summary>Builds the reader expression for the converter and serializer attributes of one type.</summary>
    /// <param name="type">The registered type.</param>
    /// <returns>The reader expression, or null when the type declares no representable attribute.</returns>
    private static string? BuildAttributeReader(ITypeSymbol type)
    {
        var attributes = new StringBuilder();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var current = type as INamedTypeSymbol; current is not null; current = current.BaseType)
        {
            foreach (var attribute in current.GetAttributes())
            {
                AppendAttribute(attributes, seen, attribute);
            }
        }

        return attributes.Length == 0
            ? null
            : $"static () => new global::System.ComponentModel.AttributeCollection(new global::System.Attribute[] {{ {attributes} }})";
    }

    /// <summary>Appends a converter or serializer attribute creation when its argument is a constant or a type.</summary>
    /// <param name="attributes">The attribute list under construction.</param>
    /// <param name="seen">The attribute types already written, nearest declaration first.</param>
    /// <param name="attribute">The declared attribute.</param>
    private static void AppendAttribute(StringBuilder attributes, HashSet<string> seen, AttributeData attribute)
    {
        if (attribute.AttributeClass is not { Name: "TypeConverterAttribute" or "ValueSerializerAttribute" } attributeType || attribute.ConstructorArguments.Length != 1)
        {
            return;
        }

        var name = attributeType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var text = attribute.ConstructorArguments[0] switch
        {
            { Value: string value } => SymbolDisplay.FormatLiteral(value, true),
            { Value: ITypeSymbol value } => $"typeof({value.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})",
            _ => null,
        };
        if (text is null || !seen.Add(name))
        {
            return;
        }

        _ = attributes.Append(attributes.Length == 0 ? string.Empty : ", ").Append("new ").Append(name).Append('(').Append(text).Append(')');
    }
}
