// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/XamlNodes.cs.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// A node of the compilation of a markup extension: the resolved description of one record that is written, which is converted to the
/// record when the extension is flushed, so that the map table definitions that it needs are written in the order of their identifiers.
/// </summary>
internal sealed class BamlExtensionNode
{
    /// <summary>Initializes a new instance of the <see cref="BamlExtensionNode"/> class.</summary>
    /// <param name="kind">The kind of the node.</param>
    private BamlExtensionNode(BamlExtensionNodeKind kind) => Kind = kind;

    /// <summary>Gets the kind of the node.</summary>
    internal BamlExtensionNodeKind Kind { get; }

    /// <summary>Gets the type of the record that starts or ends a property.</summary>
    internal BamlRecordType PropertyRecordType { get; private init; }

    /// <summary>Gets the full name of the assembly of the type of an element, or of the owner of a property.</summary>
    internal string AssemblyName { get; private init; }

    /// <summary>Gets the full name of the type of an element, or of the owner of a property.</summary>
    internal string TypeFullName { get; private init; }

    /// <summary>Gets the name of a property.</summary>
    internal string PropertyName { get; private init; }

    /// <summary>Gets the text of a constructor argument or of the value of a property.</summary>
    internal string Text { get; private init; }

    /// <summary>Gets the type of the value of a property, which decides whether the value has a binary form.</summary>
    internal Type ValueType { get; private init; }

    /// <summary>Gets the type converter that WPF finds for the value of a property, which is empty when it has none.</summary>
    internal BamlConverterName Converter { get; private init; }

    /// <summary>Gets the extension of a property whose value is an optimized extension.</summary>
    internal BamlExtensionKind Extension { get; private init; }

    /// <summary>Gets what the value of a property with an extension is.</summary>
    internal BamlExtensionValueKind ValueKind { get; private init; }

    /// <summary>Gets the full name of the assembly of the type or the owner that a value names.</summary>
    internal string ValueAssemblyName { get; private init; }

    /// <summary>Gets the full name of the type or the owner that a value names.</summary>
    internal string ValueTypeFullName { get; private init; }

    /// <summary>Gets the name of the member that a value names.</summary>
    internal string ValueMemberName { get; private init; }

    /// <summary>Gets the negative identifier of the system resource that a value is.</summary>
    internal short ValueSystemResourceId { get; private init; }

    /// <summary>Creates the start of a complex property.</summary>
    /// <param name="recordType">The type of the record that starts the property.</param>
    /// <param name="assemblyName">The full name of the assembly of the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the owner type.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreatePropertyStart(BamlRecordType recordType, string assemblyName, string ownerTypeFullName, string propertyName) =>
        new(BamlExtensionNodeKind.PropertyStart)
        {
            PropertyRecordType = recordType,
            AssemblyName = assemblyName,
            TypeFullName = ownerTypeFullName,
            PropertyName = propertyName,
        };

    /// <summary>Creates the end of a complex property.</summary>
    /// <param name="startRecordType">The type of the record that started the property.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreatePropertyEnd(BamlRecordType startRecordType) =>
        new(BamlExtensionNodeKind.PropertyEnd) { PropertyRecordType = startRecordType };

    /// <summary>Creates the start of the element of an extension.</summary>
    /// <param name="assemblyName">The full name of the assembly of the extension type.</param>
    /// <param name="typeFullName">The full name of the extension type.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreateElementStart(string assemblyName, string typeFullName) =>
        new(BamlExtensionNodeKind.ElementStart) { AssemblyName = assemblyName, TypeFullName = typeFullName };

    /// <summary>Creates a node that has no data.</summary>
    /// <param name="kind">The kind of the node: an element end, a constructor start or end, or an unknown element.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode Create(BamlExtensionNodeKind kind) => new(kind);

    /// <summary>Creates a constructor argument that is text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreateText(string text) => new(BamlExtensionNodeKind.Text) { Text = text };

    /// <summary>Creates a property whose value is text.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type that declares the property.</param>
    /// <param name="ownerTypeFullName">The full name of the type that declares the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="text">The value.</param>
    /// <param name="valueType">The type of the property, or null.</param>
    /// <param name="converter">The type converter of the property, which is empty when it has none.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreateProperty(string assemblyName, string ownerTypeFullName, string propertyName, string text, Type valueType, in BamlConverterName converter) =>
        new(BamlExtensionNodeKind.Property)
        {
            AssemblyName = assemblyName,
            TypeFullName = ownerTypeFullName,
            PropertyName = propertyName,
            Text = text,
            ValueType = valueType,
            Converter = converter,
        };

    /// <summary>Creates a property whose value is a type.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type that declares the property.</param>
    /// <param name="ownerTypeFullName">The full name of the type that declares the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="valueAssemblyName">The full name of the assembly of the type that is the value.</param>
    /// <param name="valueTypeFullName">The full name of the type that is the value.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreatePropertyWithType(
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        string valueAssemblyName,
        string valueTypeFullName) =>
        new(BamlExtensionNodeKind.PropertyWithType)
        {
            AssemblyName = assemblyName,
            TypeFullName = ownerTypeFullName,
            PropertyName = propertyName,
            ValueAssemblyName = valueAssemblyName,
            ValueTypeFullName = valueTypeFullName,
        };

    /// <summary>Creates a property whose value is an optimized extension.</summary>
    /// <param name="assemblyName">The full name of the assembly of the type that declares the property.</param>
    /// <param name="ownerTypeFullName">The full name of the type that declares the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="extension">The extension.</param>
    /// <param name="value">The value.</param>
    /// <returns>The node.</returns>
    internal static BamlExtensionNode CreatePropertyWithExtension(
        string assemblyName,
        string ownerTypeFullName,
        string propertyName,
        BamlExtensionKind extension,
        in BamlExtensionValue value) =>
        new(BamlExtensionNodeKind.PropertyWithExtension)
        {
            AssemblyName = assemblyName,
            TypeFullName = ownerTypeFullName,
            PropertyName = propertyName,
            Extension = extension,
            ValueKind = value.Kind,
            Text = value.Text,
            ValueAssemblyName = value.AssemblyName,
            ValueTypeFullName = value.TypeFullName,
            ValueMemberName = value.MemberName,
            ValueSystemResourceId = value.SystemResourceId,
        };
}

#nullable restore annotations
