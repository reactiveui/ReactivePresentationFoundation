// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using System.Xaml;

namespace RPF.Baml;

/// <summary>Retains bounded deferred dictionary values independently of the input stream.</summary>
internal sealed partial class BamlDocumentReader
{
    /// <summary>Rejects overlapping, missing, and out-of-range serialized value positions.</summary>
    /// <param name="keys">The hoisted key table.</param>
    /// <param name="length">The length of the serialized value section.</param>
    /// <param name="validateUniqueKeys">Whether legacy parsing validates key uniqueness before consumer insertion.</param>
    /// <param name="allowTrailingEmptyValues">Whether terminal keys may have no serialized value.</param>
    private static void ValidateDeferredOffsets(List<DeferredKey> keys, long length, bool validateUniqueKeys = true, bool allowTrailingEmptyValues = false)
    {
        if (keys.Count == 0 && length != 0)
        {
            throw new InvalidDataException("BAML deferred values have no dictionary keys.");
        }

        var previous = -1;
        HashSet<object> uniqueKeys = [];
        foreach (var key in keys)
        {
            if (!IsValidDeferredOffset(key.Offset, previous, length, allowTrailingEmptyValues))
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
    /// <param name="allowTrailingEmptyValues">Whether terminal keys may have no serialized value.</param>
    /// <returns>Whether the position is valid for the selected reader path.</returns>
    private static bool IsValidDeferredOffset(int offset, int previous, long length, bool allowTrailingEmptyValues)
    {
        var isTrailingEmpty = allowTrailingEmptyValues && offset == length;
        return !((!isTrailingEmpty && (offset <= previous || offset >= length))
            || (isTrailingEmpty && offset < previous)
            || (previous == -1 && offset != 0));
    }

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
    /// <returns>The keys in serialized value order.</returns>
    private List<DeferredKey> ReadDeferredKeys(long blockEnd)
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

            if (record is not (BamlRecordType.DefAttributeKeyString or BamlRecordType.DefAttributeKeyType))
            {
                throw new NotSupportedException($"BAML deferred key record {record} at offset {offset} is not supported.");
            }

            keys.Add(ReadDeferredKey(record, blockEnd));
        }

        return keys;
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
        var reader = new BamlDocumentReader(_component, binaryReader) { _isDeferredValue = true };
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
