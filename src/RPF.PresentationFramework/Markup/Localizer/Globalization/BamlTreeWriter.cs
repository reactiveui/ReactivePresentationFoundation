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

    /// <summary>The tree that is written.</summary>
    private readonly BamlTree _tree;

    /// <summary>Writes the properties whose values have a binary form.</summary>
    private readonly BamlCustomPropertyWriter _customProperties;

    /// <summary>Initializes a new instance of the <see cref="BamlTreeWriter"/> class.</summary>
    /// <param name="tree">The tree that is written; its map table receives the definitions of the new records.</param>
    internal BamlTreeWriter(BamlTree tree)
    {
        _tree = tree;
        _customProperties = new(tree);
    }

    /// <summary>Gets the records written so far.</summary>
    internal List<BamlRecord> Records { get; } = [];

    /// <summary>Creates the document of the records written.</summary>
    /// <returns>The document.</returns>
    internal BamlDocument ToDocument() => new(_tree.Version, Records);

    /// <summary>Writes a record.</summary>
    /// <param name="record">The record.</param>
    internal void Emit(BamlRecord record) => Records.Add(record);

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
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var typeId = _tree.MapTable.EnsureType(assemblyName, typeFullName, Records);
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
        if (record is not null)
        {
            Emit(record);
            return;
        }

        var attributeId = _tree.MapTable.EnsureAttribute(assemblyName, ownerTypeFullName, propertyName, Records);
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

        var attributeId = record is not null
            ? record.FirstId
            : _tree.MapTable.EnsureAttribute(assemblyName, ownerTypeFullName, propertyName, Records);
        var escaped = value.StartsWith(EscapedBracePrefix, StringComparison.Ordinal);
        if (!escaped && value.StartsWith('{') && BamlMarkupExtensionWriter.TryWrite(_tree, Records, attributeId, value))
        {
            return;
        }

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

        var attributeId = _tree.MapTable.EnsureAttribute(assemblyName, typeFullName, propertyName, Records);
        Emit(BamlRecord.Create(BamlRecordType.ContentProperty, [attributeId]));
    }

    /// <summary>Writes literal content.</summary>
    /// <param name="record">The record that the content was read from, or null for content that was created.</param>
    /// <param name="content">The content.</param>
    /// <param name="changed">Whether the content differs from the content of the record.</param>
    internal void WriteLiteralContent(BamlRecord record, string content, bool changed)
    {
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

    /// <summary>Writes a property whose value is text, in the binary form of its type when it has one.</summary>
    /// <param name="record">The record that the property was read from, or null for a property that was created.</param>
    /// <param name="attributeId">The identifier of the attribute of the property.</param>
    /// <param name="assemblyName">The full name of the assembly that defines the owner type.</param>
    /// <param name="ownerTypeFullName">The full name of the type that owns the property.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="text">The value, which is not a markup extension.</param>
    private void WritePropertyText(BamlRecord record, short attributeId, string assemblyName, string ownerTypeFullName, string propertyName, string text)
    {
        if (record is null or { Type: BamlRecordType.Property or BamlRecordType.PropertyCustom }
            && _customProperties.TryWrite(Records, record, attributeId, assemblyName, ownerTypeFullName, propertyName, text))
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
