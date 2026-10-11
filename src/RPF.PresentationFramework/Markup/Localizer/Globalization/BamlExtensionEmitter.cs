// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/BamlRecordWriter.cs
// and BamlWriter.cs (ProcessMarkupExtensionNodes).
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Converts the nodes that the compilation of a markup extension produced to the records that WPF's BAML writer writes for them, with
/// the map table records that they need written before them.
/// </summary>
internal static class BamlExtensionEmitter
{
    /// <summary>Writes the records of nodes.</summary>
    /// <param name="tree">The tree whose map table gives the identifiers.</param>
    /// <param name="properties">Writes the properties of an extension whose values have a binary form.</param>
    /// <param name="nodes">The nodes.</param>
    /// <param name="output">The records that receive the records of the nodes and the map table records that they need.</param>
    /// <exception cref="InvalidOperationException">A node is a section that WPF's BAML writer cannot write for an extension, such as an extension that cannot be resolved.</exception>
    internal static void Write(BamlTree tree, BamlCustomPropertyWriter properties, List<BamlExtensionNode> nodes, List<BamlRecord> output)
    {
        for (var i = 0; i < nodes.Count; i++)
        {
            WriteNode(tree, properties, nodes[i], output);
        }
    }

    /// <summary>
    /// Creates the records of a static resource of the content of a deferred dictionary, as <c>BamlRecordWriter.WritePropertyWithExtension</c>
    /// does: the record of the resource, which belongs in the header of the key of the value, and the property record that the value holds in
    /// place of it, which refers to the resource by its number.
    /// </summary>
    /// <param name="tree">The tree whose map table gives the identifiers.</param>
    /// <param name="node">The node of the property with the static resource.</param>
    /// <param name="output">The records that receive the map table records that the property needs.</param>
    /// <param name="resource">Receives the <c>OptimizedStaticResource</c> record.</param>
    /// <param name="inline">Receives the <c>PropertyWithStaticResourceId</c> record, whose number is zero.</param>
    /// <param name="fallback">Receives the <c>PropertyWithExtension</c> record that the property is when it is not part of a deferred dictionary.</param>
    internal static void CreateStaticResource(
        BamlTree tree,
        BamlExtensionNode node,
        List<BamlRecord> output,
        out BamlRecord resource,
        out BamlRecord inline,
        out BamlRecord fallback)
    {
        var valueId = GetValueId(tree, node, output, out var flags);
        var attributeId = tree.EnsureAttribute(node.AssemblyName, node.TypeFullName, node.PropertyName, output);
        var resourceFlags = ((flags & BamlPropertyValueResolver.TypeValueFlag) != 0 ? BamlDeferredKeyTracker.TypeExtensionFlag : 0)
            | ((flags & BamlPropertyValueResolver.StaticValueFlag) != 0 ? BamlDeferredKeyTracker.StaticExtensionFlag : 0);
        resource = BamlRecord.Create(BamlRecordType.OptimizedStaticResource, [resourceFlags, valueId]);
        inline = BamlRecord.Create(BamlRecordType.PropertyWithStaticResourceId, [attributeId, 0]);
        var extensionId = -tree.MapTable.EnsureType(string.Empty, GetExtensionTypeName(node.Extension), output);
        fallback = BamlRecord.Create(BamlRecordType.PropertyWithExtension, [attributeId, extensionId | flags, valueId]);
    }

    /// <summary>Creates the exception for a section of a markup extension that cannot be written.</summary>
    /// <returns>The exception.</returns>
    private static InvalidOperationException CreateUnknownException() => new("Unrecognized section in markup extension.");

    /// <summary>Gets the type of the record of a node that has no data.</summary>
    /// <param name="kind">The kind of the node.</param>
    /// <returns>The type of the record.</returns>
    private static BamlRecordType GetEmptyRecordType(BamlExtensionNodeKind kind) => kind switch
    {
        BamlExtensionNodeKind.PropertyEnd => BamlRecordType.PropertyComplexEnd,
        BamlExtensionNodeKind.ElementEnd => BamlRecordType.ElementEnd,
        BamlExtensionNodeKind.ConstructorStart => BamlRecordType.ConstructorParametersStart,
        _ => BamlRecordType.ConstructorParametersEnd,
    };

    /// <summary>Gets the name of the type of an optimized extension.</summary>
    /// <param name="extension">The extension.</param>
    /// <returns>The full name of the type.</returns>
    private static string GetExtensionTypeName(BamlExtensionKind extension) => extension switch
    {
        BamlExtensionKind.Static => BamlPropertyValueResolver.StaticExtensionType,
        BamlExtensionKind.StaticResource => BamlPropertyValueResolver.StaticResourceExtensionType,
        BamlExtensionKind.TemplateBinding => BamlPropertyValueResolver.TemplateBindingExtensionType,
        _ => BamlPropertyValueResolver.DynamicResourceExtensionType,
    };

    /// <summary>Writes the record of a node.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="properties">Writes the properties whose values have a binary form.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WriteNode(BamlTree tree, BamlCustomPropertyWriter properties, BamlExtensionNode node, List<BamlRecord> output)
    {
        var kind = node.Kind;
        if (kind is BamlExtensionNodeKind.PropertyEnd or BamlExtensionNodeKind.ElementEnd or BamlExtensionNodeKind.ConstructorStart or BamlExtensionNodeKind.ConstructorEnd)
        {
            output.Add(BamlRecord.Create(GetEmptyRecordType(kind), []));
        }
        else if (kind == BamlExtensionNodeKind.PropertyStart)
        {
            WritePropertyStart(tree, node, output);
        }
        else if (kind == BamlExtensionNodeKind.ElementStart)
        {
            output.Add(BamlRecord.Create(BamlRecordType.ElementStart, [tree.EnsureType(node.AssemblyName, node.TypeFullName, output), 0]));
        }
        else
        {
            WriteValueNode(tree, properties, node, output);
        }
    }

    /// <summary>Writes the record of a node that has a value.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="properties">Writes the properties whose values have a binary form.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WriteValueNode(BamlTree tree, BamlCustomPropertyWriter properties, BamlExtensionNode node, List<BamlRecord> output)
    {
        var kind = node.Kind;
        if (kind == BamlExtensionNodeKind.Text)
        {
            output.Add(BamlRecord.Create(BamlRecordType.Text, [], node.Text));
        }
        else if (kind == BamlExtensionNodeKind.Property)
        {
            WriteProperty(tree, properties, node, output);
        }
        else if (kind == BamlExtensionNodeKind.PropertyWithType)
        {
            WritePropertyWithType(tree, node, output);
        }
        else if (kind == BamlExtensionNodeKind.PropertyWithExtension)
        {
            WritePropertyWithExtension(tree, node, output);
        }
        else
        {
            throw CreateUnknownException();
        }
    }

    /// <summary>Writes the start of a complex property.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WritePropertyStart(BamlTree tree, BamlExtensionNode node, List<BamlRecord> output)
    {
        // WPF's writer handles only the complex property among the properties that hold elements.
        if (node.PropertyRecordType != BamlRecordType.PropertyComplexStart)
        {
            throw CreateUnknownException();
        }

        var attributeId = tree.EnsureAttribute(node.AssemblyName, node.TypeFullName, node.PropertyName, output);
        output.Add(BamlRecord.Create(BamlRecordType.PropertyComplexStart, [attributeId]));
    }

    /// <summary>Writes a property whose value is text.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="properties">Writes the properties whose values have a binary form.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WriteProperty(BamlTree tree, BamlCustomPropertyWriter properties, BamlExtensionNode node, List<BamlRecord> output)
    {
        var attributeId = tree.EnsureAttribute(node.AssemblyName, node.TypeFullName, node.PropertyName, output);
        if (!properties.TryWriteExtensionProperty(output, attributeId, node.ValueType, node.Converter, node.Text))
        {
            output.Add(BamlRecord.Create(BamlRecordType.Property, [attributeId], node.Text));
        }
    }

    /// <summary>Writes a property whose value is a type.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WritePropertyWithType(BamlTree tree, BamlExtensionNode node, List<BamlRecord> output)
    {
        var attributeId = tree.EnsureAttribute(node.AssemblyName, node.TypeFullName, node.PropertyName, output);
        var typeId = tree.EnsureType(node.ValueAssemblyName, node.ValueTypeFullName, output);
        output.Add(BamlRecord.Create(BamlRecordType.PropertyTypeReference, [attributeId, typeId]));
    }

    /// <summary>Gets the flag of a member that is the key of a resource; the member of a static extension is its own value and has none.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The flag.</returns>
    private static int GetStaticFlag(BamlExtensionNode node) =>
        node.Extension is BamlExtensionKind.DynamicResource or BamlExtensionKind.StaticResource ? BamlPropertyValueResolver.StaticValueFlag : 0;

    /// <summary>Gets the identifier of the value of a property whose value is an optimized extension, and the flags that tell what it is.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    /// <param name="flags">Receives the flags of the extension field.</param>
    /// <returns>The identifier.</returns>
    private static short GetValueId(BamlTree tree, BamlExtensionNode node, List<BamlRecord> output, out int flags)
    {
        flags = 0;
        if (node.ValueKind == BamlExtensionValueKind.Text)
        {
            return tree.MapTable.EnsureString(node.Text, output);
        }

        if (node.ValueKind == BamlExtensionValueKind.SystemResource)
        {
            flags = GetStaticFlag(node);
            return node.ValueSystemResourceId;
        }

        if (node.ValueKind == BamlExtensionValueKind.Type)
        {
            flags = BamlPropertyValueResolver.TypeValueFlag;
            return tree.EnsureType(node.ValueAssemblyName, node.ValueTypeFullName, output);
        }

        flags = GetStaticFlag(node);

        return tree.EnsureAttribute(node.ValueAssemblyName, node.ValueTypeFullName, node.ValueMemberName, output);
    }

    /// <summary>Writes a property whose value is an optimized extension.</summary>
    /// <param name="tree">The tree.</param>
    /// <param name="node">The node.</param>
    /// <param name="output">The records.</param>
    private static void WritePropertyWithExtension(BamlTree tree, BamlExtensionNode node, List<BamlRecord> output)
    {
        var valueId = GetValueId(tree, node, output, out var flags);
        var attributeId = tree.EnsureAttribute(node.AssemblyName, node.TypeFullName, node.PropertyName, output);

        // The extensions are known types, so their identifiers are negative in the map table and positive in the record.
        var extensionId = -tree.MapTable.EnsureType(string.Empty, GetExtensionTypeName(node.Extension), output);
        output.Add(BamlRecord.Create(BamlRecordType.PropertyWithExtension, [attributeId, extensionId | flags, valueId]));
    }
}

#nullable restore annotations
