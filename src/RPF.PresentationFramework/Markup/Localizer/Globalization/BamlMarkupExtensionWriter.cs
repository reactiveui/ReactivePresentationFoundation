// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlWriter.cs.
using System.Buffers;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Writes a property value that is a simple markup extension as the optimized record that the compiler writes for it: a type
/// reference, or an extension record for a static extension, a static resource or a dynamic resource whose argument is a name, a type
/// or a static member. A value that is any other markup extension is not written here.
/// </summary>
internal static class BamlMarkupExtensionWriter
{
    /// <summary>The characters that make the argument of an extension more than a single positional value.</summary>
    private static readonly SearchValues<char> s_parameterCharacters = SearchValues.Create(",='\"\\{}");

    /// <summary>The kind of markup extension that a value is.</summary>
    private enum Kind
    {
        /// <summary>The value is not a simple markup extension.</summary>
        None,

        /// <summary>The value is a type extension.</summary>
        Type,

        /// <summary>The value is a static extension.</summary>
        Static,

        /// <summary>The value is a static resource extension.</summary>
        StaticResource,

        /// <summary>The value is a dynamic resource extension.</summary>
        DynamicResource,
    }

    /// <summary>Writes a property record for a value that is a simple markup extension.</summary>
    /// <param name="tree">The tree whose map table and namespace declarations resolve the names of the value.</param>
    /// <param name="output">The records that receive the property record and the map table records that it needs.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="value">The value, in markup extension syntax such as "{StaticResource Key}".</param>
    /// <returns>Whether the value was a simple markup extension that could be resolved and was written.</returns>
    internal static bool TryWrite(BamlTree tree, List<BamlRecord> output, short attributeId, string value)
    {
        if (!TryParse(tree.Namespaces, value, out var kind, out var argument))
        {
            return false;
        }

        if (kind == Kind.Type)
        {
            if (!TryGetTypeId(tree, output, argument, out var typeId))
            {
                return false;
            }

            output.Add(BamlRecord.Create(BamlRecordType.PropertyTypeReference, [attributeId, typeId]));
            return true;
        }

        if (!TryGetExtensionValue(tree, output, kind, argument, out var extensionField, out var valueId))
        {
            return false;
        }

        output.Add(BamlRecord.Create(BamlRecordType.PropertyWithExtension, [attributeId, extensionField, valueId]));
        return true;
    }

    /// <summary>Splits a value into the kind of its markup extension and the argument.</summary>
    /// <param name="namespaces">The namespace declarations that give the prefix of the extension its meaning.</param>
    /// <param name="value">The value.</param>
    /// <param name="kind">Receives the kind of the extension.</param>
    /// <param name="argument">Receives the argument of the extension.</param>
    /// <returns>Whether the value is a markup extension of a kind that is written here, with one positional argument.</returns>
    private static bool TryParse(BamlNamespaceContext namespaces, string value, out Kind kind, out string argument)
    {
        kind = Kind.None;
        argument = null;
        var text = value.AsSpan().Trim();
        if (text.Length < 2 || text[0] != '{' || text[^1] != '}')
        {
            return false;
        }

        var body = text[1..^1].Trim();
        var space = body.IndexOfAny(' ', '\t');
        if (space <= 0)
        {
            return false;
        }

        var name = body[..space];
        var colon = name.IndexOf(':');
        if (colon >= 0 && !IsExtensionNamespace(namespaces, name[..colon].ToString()))
        {
            return false;
        }

        kind = GetKind(name[(colon + 1)..]);
        argument = body[space..].Trim().ToString();
        return kind != Kind.None && argument.Length > 0 && !HasNamedParameters(argument);
    }

    /// <summary>Determines whether a prefix names a namespace that declares the markup extensions that are written here.</summary>
    /// <param name="namespaces">The namespace declarations.</param>
    /// <param name="prefix">The prefix.</param>
    /// <returns>Whether the prefix names the XAML language namespace or the presentation namespace.</returns>
    private static bool IsExtensionNamespace(BamlNamespaceContext namespaces, string prefix) =>
        namespaces.TryGetNamespace(prefix, out var xmlNamespace)
        && (xmlNamespace == BamlNamespaceContext.DefinitionNamespace || xmlNamespace == BamlNamespaceContext.DefaultNamespace);

    /// <summary>Gets the kind of the extension with a name.</summary>
    /// <param name="name">The name of the extension without prefix, with or without the suffix Extension.</param>
    /// <returns>The kind, or <see cref="Kind.None"/>.</returns>
    private static Kind GetKind(ReadOnlySpan<char> name)
    {
        const string suffix = "Extension";
        var bare = name.EndsWith(suffix, StringComparison.Ordinal) ? name[..^suffix.Length] : name;
        if (bare.Equals("Type", StringComparison.Ordinal))
        {
            return Kind.Type;
        }

        if (bare.Equals("Static", StringComparison.Ordinal))
        {
            return Kind.Static;
        }

        if (bare.Equals("StaticResource", StringComparison.Ordinal))
        {
            return Kind.StaticResource;
        }

        return bare.Equals("DynamicResource", StringComparison.Ordinal) ? Kind.DynamicResource : Kind.None;
    }

    /// <summary>Determines whether the argument of an extension has more than the single positional value.</summary>
    /// <param name="argument">The argument.</param>
    /// <returns>Whether the argument names parameters, has several values, or is quoted or escaped.</returns>
    private static bool HasNamedParameters(string argument)
    {
        var open = argument.StartsWith('{');
        if (open != argument.EndsWith('}') || (open && argument.Length < 2))
        {
            return true;
        }

        var body = open ? argument[1..^1] : argument;
        return body.AsSpan().ContainsAny(s_parameterCharacters);
    }

    /// <summary>Finds the identifier of a type that a name stands for.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="output">The records that receive the definitions of a type that the stream does not define yet.</param>
    /// <param name="name">The name with its optional prefix.</param>
    /// <param name="typeId">Receives the identifier of the type.</param>
    /// <returns>Whether the type was found.</returns>
    private static bool TryGetTypeId(BamlTree tree, List<BamlRecord> output, string name, out short typeId)
    {
        typeId = 0;
        if (!TryResolveType(tree.Namespaces, name, out var assemblyName, out var fullName))
        {
            return false;
        }

        typeId = tree.MapTable.EnsureType(assemblyName, fullName, output);
        return true;
    }

    /// <summary>Resolves a name that has an optional prefix to a type.</summary>
    /// <param name="namespaces">The namespace declarations.</param>
    /// <param name="name">The name.</param>
    /// <param name="assemblyName">Receives the full name of the assembly.</param>
    /// <param name="fullName">Receives the full name of the type.</param>
    /// <returns>Whether the type was found.</returns>
    private static bool TryResolveType(BamlNamespaceContext namespaces, string name, out string assemblyName, out string fullName)
    {
        var colon = name.IndexOf(':', StringComparison.Ordinal);
        return namespaces.TryResolveType(colon < 0 ? string.Empty : name[..colon], name[(colon + 1)..], out assemblyName, out fullName);
    }

    /// <summary>Finds the identifier of the attribute that names a static member.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="output">The records that receive the definitions of a type or an attribute that the stream does not define yet.</param>
    /// <param name="name">The member with its owner and the optional prefix, such as "local:Colors.Accent".</param>
    /// <param name="memberId">Receives the identifier of the attribute.</param>
    /// <returns>Whether the owner was found.</returns>
    private static bool TryGetMemberId(BamlTree tree, List<BamlRecord> output, string name, out short memberId)
    {
        memberId = 0;
        var dot = name.LastIndexOf('.');
        if (dot <= 0 || dot == name.Length - 1 || !TryResolveType(tree.Namespaces, name[..dot], out var assemblyName, out var fullName))
        {
            return false;
        }

        memberId = tree.MapTable.EnsureAttribute(assemblyName, fullName, name[(dot + 1)..], output);
        return true;
    }

    /// <summary>Finds the identifier of the extension type of a kind.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="output">The records that receive the definitions of a type that the stream does not define yet.</param>
    /// <param name="kind">The kind of the extension.</param>
    /// <returns>The identifier of the type among the known types, without the sign.</returns>
    private static int GetExtensionId(BamlTree tree, List<BamlRecord> output, Kind kind)
    {
        var name = kind switch
        {
            Kind.Static => BamlPropertyValueResolver.StaticExtensionType,
            Kind.StaticResource => BamlPropertyValueResolver.StaticResourceExtensionType,
            _ => BamlPropertyValueResolver.DynamicResourceExtensionType,
        };
        return -tree.MapTable.EnsureType(string.Empty, name, output);
    }

    /// <summary>Gets the fields of an extension record for the argument of an extension.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="output">The records that receive the definitions that the fields need.</param>
    /// <param name="kind">The kind of the extension.</param>
    /// <param name="argument">The argument of the extension.</param>
    /// <param name="extensionField">Receives the identifier of the extension type with the flags of the value.</param>
    /// <param name="valueId">Receives the identifier of the value.</param>
    /// <returns>Whether the argument could be resolved.</returns>
    private static bool TryGetExtensionValue(
        BamlTree tree,
        List<BamlRecord> output,
        Kind kind,
        string argument,
        out int extensionField,
        out short valueId)
    {
        extensionField = 0;
        valueId = 0;
        if (kind == Kind.Static)
        {
            if (!TryGetMemberId(tree, output, argument, out valueId))
            {
                return false;
            }

            extensionField = GetExtensionId(tree, output, kind);
            return true;
        }

        if (!TryGetResourceKey(tree, output, argument, out var flags, out valueId))
        {
            return false;
        }

        extensionField = GetExtensionId(tree, output, kind) | flags;
        return true;
    }

    /// <summary>Gets the key of a resource reference.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="output">The records that receive the definitions that the key needs.</param>
    /// <param name="argument">The key: a name, a type extension or a static extension.</param>
    /// <param name="flags">Receives the flag that tells what the key is.</param>
    /// <param name="valueId">Receives the identifier of the key.</param>
    /// <returns>Whether the key could be resolved.</returns>
    private static bool TryGetResourceKey(BamlTree tree, List<BamlRecord> output, string argument, out int flags, out short valueId)
    {
        flags = 0;
        valueId = 0;
        if (argument[0] != '{')
        {
            valueId = tree.MapTable.EnsureString(argument, output);
            return true;
        }

        if (!TryParse(tree.Namespaces, argument, out var kind, out var inner))
        {
            return false;
        }

        if (kind == Kind.Type)
        {
            flags = BamlPropertyValueResolver.TypeValueFlag;
            return TryGetTypeId(tree, output, inner, out valueId);
        }

        flags = BamlPropertyValueResolver.StaticValueFlag;
        return kind == Kind.Static && TryGetMemberId(tree, output, inner, out valueId);
    }
}

#nullable restore annotations
