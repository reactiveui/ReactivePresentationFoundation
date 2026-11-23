// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Xaml;
using XamlWriter = System.Xaml.XamlWriter;

namespace RPF.Baml;

/// <summary>Retains bounded deferred dictionary values independently of the input stream.</summary>
internal sealed partial class BamlDocumentReader
{
    /// <summary>The diagnostic for an incomplete compiled key.</summary>
    private const string MissingCompiledKeyEnd = "A compiled complex key has no matching end record.";

    /// <summary>The diagnostic for an unsupported named static key member.</summary>
    private const string UnsupportedStaticKeyMember = "The compiled static key member is outside the supported cohort.";

    /// <summary>The key object has started.</summary>
    private const int StaticKeyStart = 0;

    /// <summary>The positional member has started.</summary>
    private const int StaticKeyParameters = 1;

    /// <summary>The positional value has been written.</summary>
    private const int StaticKeyValue = 2;

    /// <summary>The positional member has ended.</summary>
    private const int StaticKeyEnd = 3;

    /// <summary>One or more named static members have been written.</summary>
    private const int StaticKeyNamed = 4;

    /// <summary>Rejects overlapping, missing, and out-of-range serialized value positions.</summary>
    /// <param name="keys">The hoisted key table.</param>
    /// <param name="length">The length of the serialized value section.</param>
    /// <param name="validateUniqueKeys">Whether legacy parsing validates key uniqueness before consumer insertion.</param>
    /// <param name="allowIndependentOffsets">Whether each value position is validated independently.</param>
    private static void ValidateDeferredOffsets(List<DeferredKey> keys, long length, bool validateUniqueKeys = true, bool allowIndependentOffsets = false)
    {
        if (keys.Count == 0 && length != 0)
        {
            throw new InvalidDataException("BAML deferred values have no dictionary keys.");
        }

        var previous = -1;
        HashSet<object> uniqueKeys = [];
        foreach (var key in keys)
        {
            if (!IsValidDeferredOffset(key.Offset, previous, length, allowIndependentOffsets))
            {
                throw new InvalidDataException("BAML deferred value positions must describe ordered, bounded value trees.");
            }

            if (validateUniqueKeys && !uniqueKeys.Add(key.Key))
            {
                throw new InvalidDataException("BAML deferred content contains duplicate dictionary keys.");
            }

            previous = key.Offset;
        }
    }

    /// <summary>Checks a single serialized value position in key-table order.</summary>
    /// <param name="offset">The current value position.</param>
    /// <param name="previous">The preceding value position, or -1 for the first key.</param>
    /// <param name="length">The length of the serialized value section.</param>
    /// <param name="allowIndependentOffsets">Whether each value position is validated independently.</param>
    /// <returns>Whether the position is valid for the selected reader path.</returns>
    private static bool IsValidDeferredOffset(int offset, int previous, long length, bool allowIndependentOffsets)
    {
        return allowIndependentOffsets
            ? offset >= 0 && offset <= length
            : offset > previous && offset < length && (previous != -1 || offset == 0);
    }

    /// <summary>Checks whether a static key body can end at its current parsing stage.</summary>
    /// <param name="record">The serialized record kind.</param>
    /// <param name="stage">The current key parsing stage.</param>
    /// <returns>Whether the record closes a complete or empty key body.</returns>
    private static bool IsCompiledStaticKeyEnd(BamlRecordType record, int stage) =>
        record == BamlRecordType.KeyElementEnd && stage is StaticKeyStart or StaticKeyEnd or StaticKeyNamed;

    /// <summary>Copies protocol metadata without sharing mutable reader state between factories.</summary>
    /// <typeparam name="T">The metadata value type.</typeparam>
    /// <param name="source">The original metadata table.</param>
    /// <param name="target">The isolated value reader's table.</param>
    private static void CopyTable<T>(Dictionary<short, T> source, Dictionary<short, T> target)
    {
        foreach (var entry in source)
        {
            target.Add(entry.Key, entry.Value);
        }
    }

    /// <summary>Registers compiler-owned factories without extending the WPF public dictionary surface.</summary>
    /// <param name="dictionary">The receiving resource dictionary.</param>
    /// <param name="key">The hoisted resource key.</param>
    /// <param name="factory">The retained value factory.</param>
    /// <param name="shared">Whether the realized value is cached.</param>
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Method, Name = "AddDeferred")]
    private static extern void AddDeferred(ResourceDictionary dictionary, object key, Func<object?> factory, bool shared);

    /// <summary>Reads hoisted keys and registers factories without constructing their values.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadDeferredContent()
    {
        if (CurrentElement().Value is not ResourceDictionary dictionary)
        {
            throw new InvalidDataException("BAML deferred content requires a resource dictionary.");
        }

        var size = _reader.ReadInt32();
        var start = _reader.BaseStream.Position;
        if (size < 0 || size > _reader.BaseStream.Length - start)
        {
            throw new InvalidDataException("BAML deferred content exceeds its stream boundary.");
        }

        var end = start + size;
        var section = _reader.ReadBytes(size);
        if (TryReadDeferrableContent(dictionary, section))
        {
            return true;
        }

        // Preserve the existing compiler-owned path for records not yet translated to nodes.
        _reader.BaseStream.Position = start;
        var keys = ReadDeferredKeys(end);
        var valuesStart = _reader.BaseStream.Position;
        ValidateDeferredOffsets(keys, end - valuesStart);
        var values = _reader.ReadBytes((int)(end - valuesStart));
        for (var index = 0; index < keys.Count; index++)
        {
            var key = keys[index];
            var valueEnd = index + 1 < keys.Count ? keys[index + 1].Offset : values.Length;
            var length = valueEnd - key.Offset;
            AddDeferred(dictionary, key.Key, () => CreateDeferredValue(values, key.Offset, length), key.Shared);
        }

        return true;
    }

    /// <summary>Reads the canonical hoisted string and type key records.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="keySchema">The schema used for supported compiled key nodes.</param>
    /// <param name="keyLineState">The line state used while reading compiled keys.</param>
    /// <returns>The keys in serialized value order.</returns>
    private List<DeferredKey> ReadDeferredKeys(long blockEnd, XamlSchemaContext? keySchema = null, CompiledLineState? keyLineState = null)
    {
        List<DeferredKey> keys = [];
        while (_reader.BaseStream.Position < blockEnd)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            if (record == BamlRecordType.ElementStart)
            {
                _reader.BaseStream.Position = offset;
                break;
            }

            if (record == BamlRecordType.KeyElementStart && keySchema is not null && keyLineState is not null)
            {
                keys.Add(ReadCompiledComplexKey(blockEnd, keySchema, keyLineState));
                continue;
            }

            if (record is not (BamlRecordType.DefAttributeKeyString or BamlRecordType.DefAttributeKeyType))
            {
                throw new NotSupportedException($"BAML deferred key record {record} at offset {offset} is not supported.");
            }

            keys.Add(ReadDeferredKey(record, blockEnd));
        }

        return keys;
    }

    /// <summary>Reads a supported complex key as inert XAML nodes.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="schema">The document schema for the node list.</param>
    /// <param name="lineState">The reader line state updated by actual key records.</param>
    /// <returns>The key marker with its value location and sharing policy.</returns>
    private DeferredKey ReadCompiledComplexKey(long blockEnd, XamlSchemaContext schema, CompiledLineState lineState)
    {
        const short staticExtensionTypeId = -602;
        const int headerSize = sizeof(short) + sizeof(byte) + sizeof(int) + sizeof(bool) + sizeof(bool);
        if (blockEnd - _reader.BaseStream.Position < headerSize)
        {
            throw new InvalidDataException("BAML deferred key exceeds its declared boundary.");
        }

        var typeId = _reader.ReadInt16();
        _ = _reader.ReadByte();
        var position = _reader.ReadInt32();
        var shared = _reader.ReadBoolean();
        var sharedSet = _reader.ReadBoolean();
        const short componentResourceKeyTypeId = -95;
        if (typeId == componentResourceKeyTypeId)
        {
            return ReadCompiledComponentKey(blockEnd, schema, lineState, position, !sharedSet || shared);
        }

        if (typeId != staticExtensionTypeId)
        {
            throw new NotSupportedException("The compiled complex key is outside the supported cohort.");
        }

        return ReadCompiledStaticKey(blockEnd, schema, lineState, position, !sharedSet || shared);
    }

    /// <summary>Reads a positional or named x:Static key body as inert nodes.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="schema">The document schema for the node list.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    /// <param name="position">The relative value position.</param>
    /// <param name="shared">Whether the value is shared.</param>
    /// <returns>The retained key marker and value location.</returns>
    private DeferredKey ReadCompiledStaticKey(long blockEnd, XamlSchemaContext schema, CompiledLineState lineState, int position, bool shared)
    {
        XamlNodeList nodes = new(schema);
        var writer = nodes.Writer;
        var keyType = schema.GetXamlType(typeof(StaticExtension));
        writer.WriteStartObject(keyType);
        var stage = StaticKeyStart;
        while (_reader.BaseStream.Position < blockEnd)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            if (record is BamlRecordType.LineNumberAndPosition or BamlRecordType.LinePosition)
            {
                ReadCompiledKeyLine(record, writer, lineState);
                continue;
            }

            if (record == BamlRecordType.PropertyWithConverter && stage is StaticKeyStart or StaticKeyNamed)
            {
                ReadCompiledStaticMember(offset, keyType, writer);
                stage = StaticKeyNamed;
                continue;
            }

            if (ReadCompiledStaticKeyNode(record, offset, writer, ref stage))
            {
                return new(CreateCompiledKey(null!, nodes), position, shared);
            }
        }

        throw new InvalidDataException(MissingCompiledKeyEnd);
    }

    /// <summary>Reads supported ComponentResourceKey forms into an inert key node list.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="schema">The document schema for the node list.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    /// <param name="position">The relative value position.</param>
    /// <param name="shared">Whether the value is shared.</param>
    /// <returns>The retained key marker and value location.</returns>
    private DeferredKey ReadCompiledComponentKey(long blockEnd, XamlSchemaContext schema, CompiledLineState lineState, int position, bool shared)
    {
        XamlNodeList nodes = new(schema);
        var writer = nodes.Writer;
        var keyType = schema.GetXamlType(typeof(ComponentResourceKey));
        writer.WriteStartObject(keyType);
        var hasNamedMember = false;
        var hasCompactParameters = false;
        while (_reader.BaseStream.Position < blockEnd)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            if (record is BamlRecordType.LineNumberAndPosition or BamlRecordType.LinePosition)
            {
                ReadCompiledKeyLine(record, writer, lineState);
                continue;
            }

            if (record == BamlRecordType.KeyElementEnd)
            {
                writer.WriteEndObject();
                writer.Close();
                return new(CreateCompiledKey(null!, nodes), position, shared);
            }

            if (record == BamlRecordType.ConstructorParametersStart && !hasNamedMember && !hasCompactParameters)
            {
                ReadCompiledCompactComponentParameters(blockEnd, schema, writer, lineState);
                hasCompactParameters = true;
                continue;
            }

            if (hasCompactParameters)
            {
                throw new NotSupportedException("The compiled component key mixes unsupported member forms.");
            }

            ReadCompiledComponentKeyMember(record, offset, keyType, writer);
            hasNamedMember = true;
        }

        throw new InvalidDataException(MissingCompiledKeyEnd);
    }

    /// <summary>Writes the SDK compact positional ComponentResourceKey node sequence.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="schema">The document schema for nested nodes.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    private void ReadCompiledCompactComponentParameters(long blockEnd, XamlSchemaContext schema, XamlWriter writer, CompiledLineState lineState)
    {
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        ReadCompiledCompactTypeExtension(blockEnd, schema, writer, lineState);
        ReadCompiledKeyText(blockEnd, writer, lineState);
        _ = ReadRequiredCompiledKeyRecord(BamlRecordType.ConstructorParametersEnd, blockEnd, writer, lineState);
        writer.WriteEndMember();
    }

    /// <summary>Writes the nested positional TypeExtension without evaluating it.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="schema">The document schema for nested nodes.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    private void ReadCompiledCompactTypeExtension(long blockEnd, XamlSchemaContext schema, XamlWriter writer, CompiledLineState lineState)
    {
        const short typeExtensionTypeId = -691;
        _ = ReadRequiredCompiledKeyRecord(BamlRecordType.ElementStart, blockEnd, writer, lineState);
        if (blockEnd - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML component key type extension exceeds its boundary.");
        }

        var typeId = _reader.ReadInt16();
        if (typeId != typeExtensionTypeId)
        {
            throw new NotSupportedException("The compiled component key has an unsupported nested element.");
        }

        var nestedType = schema.GetXamlType(typeof(TypeExtension));
        if (_reader.BaseStream.Position >= blockEnd)
        {
            throw new InvalidDataException("BAML component key type extension exceeds its boundary.");
        }

        if (_reader.ReadByte() != 0)
        {
            throw new NotSupportedException("The compiled component key has an unsupported nested element.");
        }

        ReadCompiledKeyElementLines(blockEnd, writer, lineState);
        writer.WriteStartObject(nestedType);
        _ = ReadRequiredCompiledKeyRecord(BamlRecordType.ConstructorParametersStart, blockEnd, writer, lineState);
        writer.WriteStartMember(XamlLanguage.PositionalParameters);
        ReadCompiledKeyText(blockEnd, writer, lineState);
        _ = ReadRequiredCompiledKeyRecord(BamlRecordType.ConstructorParametersEnd, blockEnd, writer, lineState);
        writer.WriteEndMember();
        _ = ReadRequiredCompiledKeyRecord(BamlRecordType.ElementEnd, blockEnd, writer, lineState);
        writer.WriteEndObject();
    }

    /// <summary>Writes a positional text value without evaluating it.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    private void ReadCompiledKeyText(long blockEnd, XamlWriter writer, CompiledLineState lineState)
    {
        const BamlRecordType record = BamlRecordType.Text;
        var offset = ReadRequiredCompiledKeyRecord(record, blockEnd, writer, lineState);
        var end = RecordEnd(record);
        writer.WriteValue(ReadString(end));
        FinishRecord(end, offset, record);
    }

    /// <summary>Consumes a required record after any line updates.</summary>
    /// <param name="expected">The required record kind.</param>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    /// <returns>The required record's start position.</returns>
    private long ReadRequiredCompiledKeyRecord(BamlRecordType expected, long blockEnd, XamlWriter writer, CompiledLineState lineState)
    {
        ReadCompiledKeyElementLines(blockEnd, writer, lineState);
        if (_reader.BaseStream.Position >= blockEnd)
        {
            throw new InvalidDataException(MissingCompiledKeyEnd);
        }

        var offset = _reader.BaseStream.Position;
        if ((BamlRecordType)_reader.ReadByte() != expected)
        {
            throw new NotSupportedException("The compiled component key is outside the supported positional cohort.");
        }

        return offset;
    }

    /// <summary>Consumes line records that precede the next compiled key node.</summary>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The reader's current line coordinates.</param>
    private void ReadCompiledKeyElementLines(long blockEnd, XamlWriter writer, CompiledLineState lineState)
    {
        while (_reader.BaseStream.Position < blockEnd)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            if (record is not (BamlRecordType.LineNumberAndPosition or BamlRecordType.LinePosition))
            {
                _reader.BaseStream.Position = offset;
                return;
            }

            ReadCompiledKeyLine(record, writer, lineState);
        }
    }

    /// <summary>Writes a supported named ComponentResourceKey member in serialized order.</summary>
    /// <param name="record">The serialized member record.</param>
    /// <param name="offset">The start position of the record.</param>
    /// <param name="keyType">The exact ComponentResourceKey schema type.</param>
    /// <param name="writer">The inert key node writer.</param>
    private void ReadCompiledComponentKeyMember(BamlRecordType record, long offset, XamlType keyType, XamlWriter writer)
    {
        if (record == BamlRecordType.PropertyTypeReference)
        {
            var member = ReadCompiledComponentMember(keyType, _reader.ReadInt16(), nameof(ComponentResourceKey.TypeInTargetAssembly));
            var typeId = _reader.ReadInt16();
            WriteCompiledMember(writer, member, ResolveCompiledLocalKeyType(typeId));
            return;
        }

        if (record == BamlRecordType.PropertyWithConverter)
        {
            ReadCompiledComponentResourceId(offset, keyType, writer);
            return;
        }

        throw new NotSupportedException("The compiled component key is outside the supported named-member cohort.");
    }

    /// <summary>Resolves a component key type only when its serialized assembly is the actual local assembly.</summary>
    /// <param name="typeId">The serialized type identifier.</param>
    /// <returns>The exact type in the compiled component assembly.</returns>
    private Type ResolveCompiledLocalKeyType(short typeId)
    {
        if (!_types.TryGetValue(typeId, out var name) || !_typeAssemblies.TryGetValue(typeId, out var assemblyId) ||
            !_assemblies.TryGetValue(assemblyId, out var identity))
        {
            throw new NotSupportedException("The compiled component key requires a serialized local type.");
        }

        var localAssembly = LocalAssembly;
        if (!string.Equals(identity, localAssembly.FullName, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("The compiled component key type must belong to the local assembly.");
        }

        return localAssembly.GetType(name)
            ?? throw new NotSupportedException("The compiled component key type is not available in the local assembly.");
    }

    /// <summary>Writes the string-converter form of ComponentResourceKey.ResourceId.</summary>
    /// <param name="offset">The start position of the record.</param>
    /// <param name="keyType">The exact ComponentResourceKey schema type.</param>
    /// <param name="writer">The inert key node writer.</param>
    private void ReadCompiledComponentResourceId(long offset, XamlType keyType, XamlWriter writer)
    {
        const short stringConverterTypeId = -615;
        const BamlRecordType record = BamlRecordType.PropertyWithConverter;
        var end = RecordEnd(record);
        var member = ReadCompiledComponentMember(keyType, _reader.ReadInt16(), nameof(ComponentResourceKey.ResourceId));
        var value = ReadString(end);
        if (end - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML component key converter exceeds its record boundary.");
        }

        if (_reader.ReadInt16() != stringConverterTypeId)
        {
            throw new NotSupportedException("The compiled component key resource identifier requires a string converter.");
        }

        FinishRecord(end, offset, record);
        WriteCompiledMember(writer, member, value);
    }

    /// <summary>Resolves an exact supported ComponentResourceKey member.</summary>
    /// <param name="keyType">The exact ComponentResourceKey schema type.</param>
    /// <param name="attributeId">The serialized attribute identifier.</param>
    /// <param name="name">The expected member name.</param>
    /// <returns>The supported member.</returns>
    private XamlMember ReadCompiledComponentMember(XamlType keyType, short attributeId, string name)
    {
        var member = ResolveCompiledMember(keyType, true, attributeId);
        return member?.Name == name
            ? member
            : throw new NotSupportedException("The compiled component key member is outside the supported cohort.");
    }

    /// <summary>Writes one supported positional or named static key record.</summary>
    /// <param name="record">The serialized record kind.</param>
    /// <param name="offset">The record's start position.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="stage">The current key parsing stage.</param>
    /// <returns>Whether the key object is complete.</returns>
    private bool ReadCompiledStaticKeyNode(BamlRecordType record, long offset, XamlWriter writer, ref int stage)
    {
        if (record == BamlRecordType.ConstructorParametersStart && stage == StaticKeyStart)
        {
            writer.WriteStartMember(XamlLanguage.PositionalParameters);
            stage = StaticKeyParameters;
        }
        else if (record == BamlRecordType.Text && stage == StaticKeyParameters)
        {
            var end = RecordEnd(record);
            writer.WriteValue(ReadString(end));
            FinishRecord(end, offset, record);
            stage = StaticKeyValue;
        }
        else if (record == BamlRecordType.ConstructorParametersEnd && stage == StaticKeyValue)
        {
            writer.WriteEndMember();
            stage = StaticKeyEnd;
        }
        else if (IsCompiledStaticKeyEnd(record, stage))
        {
            writer.WriteEndObject();
            writer.Close();
            return true;
        }
        else
        {
            throw new NotSupportedException("The compiled complex key is outside the supported x:Static cohort.");
        }

        return false;
    }

    /// <summary>Writes the SDK string-converter form of StaticExtension.Member.</summary>
    /// <param name="offset">The record's start position.</param>
    /// <param name="keyType">The static extension schema type.</param>
    /// <param name="writer">The inert key node writer.</param>
    private void ReadCompiledStaticMember(long offset, XamlType keyType, XamlWriter writer)
    {
        const short stringConverterTypeId = -615;
        const BamlRecordType record = BamlRecordType.PropertyWithConverter;
        var end = RecordEnd(record);
        if (end - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML static key member exceeds its record boundary.");
        }

        var member = ResolveCompiledStaticMember(keyType, _reader.ReadInt16());
        var value = ReadString(end);
        if (end - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML static key converter exceeds its record boundary.");
        }

        if (_reader.ReadInt16() != stringConverterTypeId)
        {
            throw new NotSupportedException("The compiled static key member requires a string converter.");
        }

        FinishRecord(end, offset, record);
        WriteCompiledMember(writer, member, value);
    }

    /// <summary>Resolves the exact supported static extension member.</summary>
    /// <param name="keyType">The static extension schema type.</param>
    /// <param name="attributeId">The serialized attribute identifier.</param>
    /// <returns>The supported member.</returns>
    private XamlMember ResolveCompiledStaticMember(XamlType keyType, short attributeId)
    {
        const short staticExtensionTypeId = -602;
        if (!_attributeOwners.TryGetValue(attributeId, out var ownerId) || ownerId != staticExtensionTypeId ||
            !_attributes.TryGetValue(attributeId, out var name) || name != nameof(StaticExtension.Member))
        {
            throw new NotSupportedException(UnsupportedStaticKeyMember);
        }

        var member = keyType.GetMember(name);
        return member?.IsAttachable == false && member.DeclaringType.UnderlyingType == typeof(StaticExtension)
            ? member
            : throw new NotSupportedException(UnsupportedStaticKeyMember);
    }

    /// <summary>Updates key node locations in the same order as the BAML reader.</summary>
    /// <param name="record">The line record.</param>
    /// <param name="writer">The inert key node writer.</param>
    /// <param name="lineState">The current reader line state.</param>
    private void ReadCompiledKeyLine(BamlRecordType record, XamlWriter writer, CompiledLineState lineState)
    {
        if (record == BamlRecordType.LineNumberAndPosition)
        {
            lineState.LineNumber = ReadCompiledLineValue();
        }

        lineState.LinePosition = ReadCompiledLineValue();
        ((IXamlLineInfoConsumer)writer).SetLineInfo(lineState.LineNumber, lineState.LinePosition);
    }

    /// <summary>Reads one key payload within both its record and deferred-block boundaries.</summary>
    /// <param name="record">The hoisted key record kind.</param>
    /// <param name="blockEnd">The exclusive end of the deferred block.</param>
    /// <returns>The decoded key record.</returns>
    private DeferredKey ReadDeferredKey(BamlRecordType record, long blockEnd)
    {
        var recordEnd = RecordEnd(record);
        var payloadSize = sizeof(short) + sizeof(int) + sizeof(bool) + sizeof(bool);
        if (record == BamlRecordType.DefAttributeKeyType)
        {
            payloadSize += sizeof(byte);
        }

        var payloadEnd = _reader.BaseStream.Position + payloadSize;
        if (payloadEnd > blockEnd || (recordEnd >= 0 && payloadEnd != recordEnd))
        {
            throw new InvalidDataException("BAML deferred key exceeds its declared boundary.");
        }

        var id = _reader.ReadInt16();
        object key;
        if (record == BamlRecordType.DefAttributeKeyType)
        {
            _ = _reader.ReadByte();
            key = ResolveType(id);
        }
        else
        {
            key = _strings.GetValueOrDefault(id) ?? throw new InvalidDataException($"Undefined BAML string identifier {id}.");
        }

        var position = _reader.ReadInt32();
        var shared = _reader.ReadBoolean();
        var sharedSet = _reader.ReadBoolean();
        return new(key, position, !sharedSet || shared);
    }

    /// <summary>Constructs one resource from a stream segment and a private copy of its metadata tables.</summary>
    /// <param name="values">The retained serialized value section.</param>
    /// <param name="offset">The start of this value.</param>
    /// <param name="length">The bounded value length.</param>
    /// <returns>The completed resource value.</returns>
    private object? CreateDeferredValue(byte[] values, int offset, int length)
    {
        using var stream = new MemoryStream(values, offset, length, false);
        using var binaryReader = new BinaryReader(stream, new UTF8Encoding(false, true));
        var reader = new BamlDocumentReader(_component, binaryReader) { _isDeferredValue = true, _localAssembly = _localAssembly };
        CopyTable(_types, reader._types);
        CopyTable(_typeAssemblies, reader._typeAssemblies);
        CopyTable(_assemblies, reader._assemblies);
        CopyTable(_attributes, reader._attributes);
        CopyTable(_attributeOwners, reader._attributeOwners);
        CopyTable(_strings, reader._strings);
        return reader.ReadDeferredValue();
    }

    /// <summary>Reads a single object tree without requiring a document header or terminator.</summary>
    /// <returns>The completed root value.</returns>
    private object? ReadDeferredValue()
    {
        while (_reader.BaseStream.Position < _reader.BaseStream.Length)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            var end = RecordEnd(record);
            if (record is BamlRecordType.DocumentStart or BamlRecordType.DocumentEnd ||
                (!ReadStructure(record) && !ReadProperty(record, end) && !ReadMetadata(record, end)))
            {
                throw new NotSupportedException($"BAML deferred value record {record} at offset {offset} is not supported.");
            }

            FinishRecord(end, offset, record);
        }

        ValidateEnd();
        return _deferredValue;
    }

    /// <summary>Completes initialization and evaluates extensions before publishing deferred values.</summary>
    /// <param name="element">The completed object scope.</param>
    /// <param name="parent">The receiving scope, or null for the deferred root.</param>
    /// <returns>Whether the end record was handled.</returns>
    private bool CompleteDeferredElement(ElementFrame element, object? parent)
    {
        if (CompleteRetrievedElement(element, parent))
        {
            return true;
        }

        object? value = element.Value;
        var initialization = value as ISupportInitialize;
        if (value is MarkupExtension extension)
        {
            initialization?.EndInit();
            value = extension.ProvideValue(DeferredServices(parent));
        }

        if (parent is null)
        {
            _deferredValue = value;
        }
        else
        {
            Attach(parent, value);
        }

        if (element.Value is MarkupExtension)
        {
            return true;
        }

        initialization?.EndInit();
        return true;
    }

    /// <summary>Supplies the original component root and the live extension destination.</summary>
    /// <param name="parent">The receiving scope, or null for a deferred root extension.</param>
    /// <returns>The services used for the extension's ProvideValue call.</returns>
    private DeferredValueServices DeferredServices(object? parent)
    {
        if (parent is PropertyFrame property)
        {
            var targetProperty = property.Owner.RuntimeType.GetField(
                $"{property.Name}Property",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null)
                ?? Property(property.Owner.RuntimeType, property.Name);
            return new(_component, property.Owner.Value, targetProperty);
        }

        return new(_component, (parent as ElementFrame)?.Value, null);
    }

    /// <summary>Provides the native deferred-root target and original component identity.</summary>
    /// <param name="root">The original component that supplied the resource dictionary.</param>
    /// <param name="target">The live receiving object, or null for a deferred root.</param>
    /// <param name="property">The live receiving property, or null for a deferred root.</param>
    private sealed class DeferredValueServices(object root, object? target, object? property) :
        IServiceProvider, IProvideValueTarget, IRootObjectProvider, IXamlSchemaContextProvider, IDestinationTypeProvider
    {
        /// <inheritdoc/>
        public object? TargetObject => target;

        /// <inheritdoc/>
        public object? TargetProperty => property;

        /// <inheritdoc/>
        public object RootObject => root;

        /// <inheritdoc/>
        public XamlSchemaContext SchemaContext { get; } = new();

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ||
            serviceType == typeof(IRootObjectProvider) || serviceType == typeof(IXamlSchemaContextProvider) ||
            serviceType == typeof(IDestinationTypeProvider) ? this : null;

        /// <inheritdoc/>
        public Type GetDestinationType() => property is DependencyProperty dependencyProperty
            ? dependencyProperty.PropertyType
            : ((PropertyInfo)property!).PropertyType;
    }

    /// <summary>Retains one hoisted key and its value's relative byte offset.</summary>
    /// <param name="Key">The dictionary key.</param>
    /// <param name="Offset">The offset from the start of the value section.</param>
    /// <param name="Shared">Whether successful lookup may cache the constructed value.</param>
    private sealed record DeferredKey(object Key, int Offset, bool Shared);
}
