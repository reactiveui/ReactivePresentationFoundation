// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Collects the records that the nodes of a BAML tree write. A node that was read from a record writes that record again unless its
/// value changed; a node that was created writes a new record, and the map table records that it needs are written before it.
/// </summary>
internal sealed class BamlTreeWriter
{
    /// <summary>The prefix of a value that is a literal although it starts with a brace.</summary>
    private const string EscapedBracePrefix = "{}";

    /// <summary>The flag of an element start that is created with a type converter.</summary>
    private const int UseTypeConverterFlag = 1;

    /// <summary>The flag of an element start that was injected by the compiler.</summary>
    private const int InjectedFlag = 2;

    /// <summary>The records that are attributes of the element that precedes them, which WPF writes before the buffered extensions.</summary>
    private static readonly HashSet<BamlRecordType> s_attributeRecords =
    [
        BamlRecordType.Property,
        BamlRecordType.PropertyCustom,
        BamlRecordType.PropertyWithConverter,
        BamlRecordType.PropertyWithExtension,
        BamlRecordType.PropertyTypeReference,
        BamlRecordType.PropertyStringReference,
        BamlRecordType.PropertyWithStaticResourceId,
        BamlRecordType.DefAttribute,
        BamlRecordType.DefAttributeKeyString,
        BamlRecordType.DefAttributeKeyType,
        BamlRecordType.XmlnsProperty,
        BamlRecordType.PresentationOptionsAttribute,
        BamlRecordType.ConnectionId,
        BamlRecordType.ContentProperty,
        BamlRecordType.LineNumberAndPosition,
        BamlRecordType.LinePosition,
    ];

    /// <summary>The tree that is written.</summary>
    private readonly BamlTree _tree;

    /// <summary>Lays out the deferred content that the records make up.</summary>
    private readonly BamlDeferredContent _deferred;

    /// <summary>Writes the properties whose values have a binary form.</summary>
    private readonly BamlCustomPropertyWriter _customProperties;

    /// <summary>Compiles the values that are markup extensions, which is created when the first one is written.</summary>
    private BamlMarkupExtensionCompiler _extensions;

    /// <summary>The nodes of the extensions that are not written yet, which WPF buffers until the next structural record, or null when there are none.</summary>
    private List<BamlExtensionNode> _pending;

    /// <summary>Initializes a new instance of the <see cref="BamlTreeWriter"/> class.</summary>
    /// <param name="tree">The tree that is written; its map table receives the definitions of the new records.</param>
    internal BamlTreeWriter(BamlTree tree)
    {
        _tree = tree;
        _customProperties = new(tree);
        _deferred = new(Records);
    }

    /// <summary>Gets the records written so far.</summary>
    internal List<BamlRecord> Records { get; } = [];

    /// <summary>Creates the document of the records written.</summary>
    /// <returns>The document.</returns>
    internal BamlDocument ToDocument() => new(_tree.Version, Records);

    /// <summary>Writes a record.</summary>
    /// <param name="record">The record.</param>
    internal void Emit(BamlRecord record)
    {
        // The properties of an element are written before the extensions that were buffered with them, as WPF writes them.
        if (_pending is not null && IsStructural(record.Type))
        {
            FlushPending();
        }

        Records.Add(record);
        _deferred.Advance();
    }

    /// <summary>Writes the start of the document, followed by the map table records, which every other record may use.</summary>
    /// <param name="record">The DocumentStart record, or null for a default one.</param>
    internal void WriteStartDocument(BamlRecord record)
    {
        Emit(record ?? BamlRecord.Create(BamlRecordType.DocumentStart, [0, 0, 0]));
        foreach (var table in _tree.Tables)
        {
            Emit(table);
        }
    }

    /// <summary>Writes the end of the document.</summary>
    /// <param name="record">The DocumentEnd record, or null for a default one.</param>
    internal void WriteEndDocument(BamlRecord record) => Emit(record ?? BamlRecord.Create(BamlRecordType.DocumentEnd, []));

    /// <summary>Writes the start of an element.</summary>
    /// <param name="record">The record that the element was read from, or null for an element that was created.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the type.</param>
    /// <param name="typeFullName">The full name of the type.</param>
    /// <param name="isInjected">Whether the element was injected by the compiler.</param>
    /// <param name="useTypeConverter">Whether the element is created with a type converter.</param>
    internal void WriteStartElement(BamlRecord record, string assemblyName, string typeFullName, bool isInjected, bool useTypeConverter)
    {
        FlushPending();
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var typeId = _tree.EnsureType(assemblyName, typeFullName, Records);
        var flags = (useTypeConverter ? UseTypeConverterFlag : 0) | (isInjected ? InjectedFlag : 0);
        Emit(BamlRecord.Create(BamlRecordType.ElementStart, [typeId, flags]));
    }

    /// <summary>Writes the end of an element.</summary>
    /// <param name="record">The record that the end was read from, or null for an element that was created.</param>
    internal void WriteEndElement(BamlRecord record) => Emit(record ?? BamlRecord.Create(BamlRecordType.ElementEnd, []));

    /// <summary>Writes the start of a complex property.</summary>
    /// <param name="record">The record that the start was read from, or null for a property that was created.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    internal void WriteStartComplexProperty(BamlRecord record, string assemblyName, string ownerTypeFullName, string propertyName)
    {
        FlushPending();
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var attributeId = _tree.EnsureAttribute(assemblyName, ownerTypeFullName, propertyName, Records);
        Emit(BamlRecord.Create(BamlRecordType.PropertyComplexStart, [attributeId]));
    }

    /// <summary>Writes a property with a string value.</summary>
    /// <param name="record">The record that the property was read from, or null for a property that was created.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value, in which a leading brace is escaped with a pair of braces; a value that starts with a single brace is a markup extension.</param>
    /// <param name="changed">Whether the value differs from the value of the record.</param>
    internal void WriteProperty(BamlRecord record, string assemblyName, string ownerTypeFullName, string propertyName, string value, bool changed)
    {
        if (record is not null && !changed)
        {
            _customProperties.Observe(record, value);
            Emit(record);
            return;
        }

        // A value that used a static resource of its key does not use it any more.
        if (record is { Type: BamlRecordType.PropertyWithStaticResourceId })
        {
            _deferred.Advance();
            _deferred.MarkChanged();
        }

        var escaped = value.StartsWith(EscapedBracePrefix, StringComparison.Ordinal);
        if (!escaped && value.StartsWith('{') && TryWriteExtension(assemblyName, ownerTypeFullName, propertyName, value))
        {
            return;
        }

        var attributeId = record is not null
            ? record.FirstId
            : _tree.EnsureAttribute(assemblyName, ownerTypeFullName, propertyName, Records);
        var text = escaped ? value[EscapedBracePrefix.Length..] : value;
        WritePropertyText(record, attributeId, assemblyName, ownerTypeFullName, propertyName, text);
    }

    /// <summary>Writes the name of the content property of an element.</summary>
    /// <param name="record">The record that the property was read from, or null for a property that was created.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="typeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    internal void WriteContentProperty(BamlRecord record, string assemblyName, string typeFullName, string propertyName)
    {
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var attributeId = _tree.EnsureAttribute(assemblyName, typeFullName, propertyName, Records);
        Emit(BamlRecord.Create(BamlRecordType.ContentProperty, [attributeId]));
    }

    /// <summary>Writes literal content.</summary>
    /// <param name="record">The record that the content was read from, or null for content that was created.</param>
    /// <param name="content">The content.</param>
    /// <param name="changed">Whether the content differs from the content of the record.</param>
    internal void WriteLiteralContent(BamlRecord record, string content, bool changed)
    {
        FlushPending();
        if (record is not null && !changed)
        {
            Emit(record);
            return;
        }

        var copy = record?.Copy() ?? BamlRecord.Create(BamlRecordType.LiteralContent, [0, 0]);
        copy.Strings[0] = content;
        Emit(copy);
    }

    /// <summary>Writes a text.</summary>
    /// <param name="record">The record that the text was read from, or null for a text that was created.</param>
    /// <param name="content">The text.</param>
    /// <param name="converterAssemblyName">The full name of the assembly of the type converter, or null.</param>
    /// <param name="converterName">The full name of the type converter, or null.</param>
    internal void WriteText(BamlRecord record, string content, string converterAssemblyName, string converterName)
    {
        FlushPending();
        if (record is not null)
        {
            Emit(record);
        }
        else if (string.IsNullOrEmpty(converterName))
        {
            Emit(BamlRecord.Create(BamlRecordType.Text, [], content));
        }
        else
        {
            var converterId = _tree.MapTable.EnsureType(converterAssemblyName, converterName, Records);
            Emit(BamlRecord.Create(BamlRecordType.TextWithConverter, [converterId], content));
        }
    }

    /// <summary>Writes a definition attribute such as x:Uid.</summary>
    /// <param name="record">The record that the attribute was read from, or null for an attribute that was created.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value of the attribute.</param>
    internal void WriteDefAttribute(BamlRecord record, string name, string value)
    {
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var nameId = _tree.MapTable.EnsureString(name, Records);
        Emit(BamlRecord.Create(BamlRecordType.DefAttribute, [nameId], value));
    }

    /// <summary>Determines whether a record is one that WPF writes the buffered extensions before: anything but the attributes of an element.</summary>
    /// <param name="type">The type of the record.</param>
    /// <returns>Whether the record ends the attributes of the element that it follows.</returns>
    private static bool IsStructural(BamlRecordType type) => !s_attributeRecords.Contains(type);

    /// <summary>Writes a property whose value is a markup extension.</summary>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value, which starts with a single brace.</param>
    /// <returns>Whether the value was a markup extension; false for the escape of a literal.</returns>
    /// <exception cref="System.Windows.Markup.XamlParseException">The value is not a valid markup extension.</exception>
    private bool TryWriteExtension(string assemblyName, string ownerTypeFullName, string propertyName, string value)
    {
        List<BamlExtensionNode> nodes = [];
        if (!(_extensions ??= new(_tree, _customProperties.Converters)).TryCompile(value, assemblyName, ownerTypeFullName, propertyName, nodes, out var isSimple))
        {
            return false;
        }

        // A value with a single argument is written at once; any other is buffered, as WPF buffers it, until the attributes of the element end.
        if (isSimple)
        {
            if (!TryWriteStaticResource(nodes))
            {
                BamlExtensionEmitter.Write(_tree, _customProperties, nodes, Records);
            }
        }
        else
        {
            (_pending ??= []).AddRange(nodes);
        }

        return true;
    }

    /// <summary>
    /// Writes a static resource of a value of deferred content, which WPF writes as the resource in the header of the key of the value and
    /// a reference to it in the value.
    /// </summary>
    /// <param name="nodes">The nodes of the extension.</param>
    /// <returns>Whether the extension was written, which it is when it is a static resource that a deferred value holds.</returns>
    private bool TryWriteStaticResource(List<BamlExtensionNode> nodes)
    {
        _deferred.Advance();
        if (!_deferred.InValue || nodes is not [{ Kind: BamlExtensionNodeKind.PropertyWithExtension, Extension: BamlExtensionKind.StaticResource } node])
        {
            return false;
        }

        BamlExtensionEmitter.CreateStaticResource(_tree, node, Records, out var resource, out var inline, out var fallback);
        Records.Add(inline);
        _deferred.AddResource(inline, resource, fallback);
        return true;
    }

    /// <summary>Writes the extensions that were buffered.</summary>
    private void FlushPending()
    {
        if (_pending is null)
        {
            return;
        }

        var nodes = _pending;
        _pending = null;
        BamlExtensionEmitter.Write(_tree, _customProperties, nodes, Records);
    }

    /// <summary>Writes a property whose value is text, in the binary form of its type when it has one.</summary>
    /// <param name="record">The record that the property was read from, or null for a property that was created.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="text">The value, which is not a markup extension.</param>
    private void WritePropertyText(BamlRecord record, short attributeId, string assemblyName, string ownerTypeFullName, string propertyName, string text)
    {
        if (_customProperties.TryWrite(Records, record, attributeId, assemblyName, ownerTypeFullName, propertyName, text))
        {
            return;
        }

        if (record is { Type: BamlRecordType.Property or BamlRecordType.PropertyWithConverter })
        {
            var copy = record.Copy();
            copy.Strings[0] = text;
            Emit(copy);
            return;
        }

        Emit(BamlRecord.Create(BamlRecordType.Property, [attributeId], text));
    }
}

#nullable restore annotations
