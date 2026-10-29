// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Baml;

/// <summary>Reads bounded Microsoft BAML component records.</summary>
internal sealed partial class BamlDocumentReader
{
    /// <summary>Provides SignatureByteLength behavior.</summary>
    private const int SignatureByteLength = 12;

    /// <summary>Provides VersionPairs behavior.</summary>
    private const int VersionPairs = 3;

    /// <summary>Provides VersionMajor behavior.</summary>
    private const ushort VersionMajor = 0;

    /// <summary>Provides VersionMinor behavior.</summary>
    private const ushort VersionMinor = 96;

    /// <summary>Provides MaxStringBytes behavior.</summary>
    private const int MaxStringBytes = 1024 * 1024;

    /// <summary>Provides _types behavior.</summary>
    private readonly Dictionary<short, string> _types = [];

    /// <summary>Retains assembly identifiers for custom serialized types.</summary>
    private readonly Dictionary<short, short> _typeAssemblies = [];

    /// <summary>Retains the serialized assembly identities without loading resource values.</summary>
    private readonly Dictionary<short, string> _assemblies = [];

    /// <summary>Provides _attributes behavior.</summary>
    private readonly Dictionary<short, string> _attributes = [];

    /// <summary>Stores protocol string table values.</summary>
    private readonly Dictionary<short, string> _strings = [];

    /// <summary>Retains open element and complex-property scopes.</summary>
    private readonly Stack<object> _frames = [];

    /// <summary>Provides _component behavior.</summary>
    private readonly object _component;

    /// <summary>Provides _reader behavior.</summary>
    private readonly BinaryReader _reader;

    /// <summary>Provides _rootSeen behavior.</summary>
    private bool _rootSeen;

    /// <summary>Retains the explicit scope selected for component hydration.</summary>
    private INameScope? _rootNameScope;

    /// <summary>Indicates that the reader constructs one deferred value rather than hydrating the component.</summary>
    private bool _isDeferredValue;

    /// <summary>Retains the completed root of a deferred value tree.</summary>
    private object? _deferredValue;

    /// <summary>Initializes a new instance of the <see cref="BamlDocumentReader"/> class.</summary>
    /// <param name="component">The existing root.</param>
    /// <param name="reader">The bounded binary reader.</param>
    internal BamlDocumentReader(object component, BinaryReader reader)
    {
        _component = component;
        _reader = reader;
    }

    /// <summary>Populates the existing component.</summary>
    internal void Populate()
    {
        ReadHeader();
        while (_reader.BaseStream.Position < _reader.BaseStream.Length)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            var end = RecordEnd(record);
            if (record == BamlRecordType.DocumentEnd)
            {
                ValidateEnd();
                return;
            }

            if (!ReadStructure(record) && !ReadProperty(record, end) && !ReadMetadata(record, end))
            {
                throw new NotSupportedException($"BAML record {record} at offset {offset} is not supported by the portable loader.");
            }

            FinishRecord(end, offset, record);
        }

        throw new InvalidDataException("BAML document has no DocumentEnd record.");
    }

    /// <summary>Provides IsVariable behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <returns>The operation result.</returns>
    private static bool IsVariable(BamlRecordType record) => IsVariableValue(record) || IsVariableMetadata(record);

    /// <summary>Recognizes variable value records.</summary>
    /// <param name="record">The record identifier.</param>
    /// <returns>Whether the record has a length field.</returns>
    private static bool IsVariableValue(BamlRecordType record) => record is
        BamlRecordType.Property or BamlRecordType.PropertyCustom or BamlRecordType.LiteralContent or
        BamlRecordType.Text or BamlRecordType.TextWithConverter or BamlRecordType.RoutedEvent or
        BamlRecordType.DefAttribute or BamlRecordType.PropertyWithConverter or BamlRecordType.NamedElementStart;

    /// <summary>Recognizes variable metadata records.</summary>
    /// <param name="record">The record identifier.</param>
    /// <returns>Whether the record has a length field.</returns>
    private static bool IsVariableMetadata(BamlRecordType record) => record is
        BamlRecordType.XmlnsProperty or BamlRecordType.PIMapping or
        BamlRecordType.AssemblyInfo or BamlRecordType.TypeInfo or BamlRecordType.TypeSerializerInfo or
        BamlRecordType.AttributeInfo or BamlRecordType.StringInfo or BamlRecordType.DefAttributeKeyString;

    /// <summary>Provides FindRuntimeType behavior.</summary>
    /// <param name="name">The name value.</param>
    /// <returns>The operation result.</returns>
    private static Type? FindRuntimeType(string? name)
    {
        return name is null
            ? null
            : typeof(FrameworkElement).Assembly.GetType(name)
            ?? typeof(UIElement).Assembly.GetType(name)
            ?? typeof(DependencyObject).Assembly.GetType(name)
            ?? typeof(object).Assembly.GetType(name);
    }

    /// <summary>Provides ReadHeader behavior.</summary>
    private void ReadHeader()
    {
        var size = _reader.ReadInt32();
        if (size != SignatureByteLength || Encoding.Unicode.GetString(_reader.ReadBytes(size)) != "MSBAML")
        {
            throw new InvalidDataException("Invalid Microsoft BAML signature.");
        }

        for (var index = 0; index < VersionPairs; index++)
        {
            if (_reader.ReadUInt16() != VersionMajor || _reader.ReadUInt16() != VersionMinor)
            {
                throw new NotSupportedException("Unsupported Microsoft BAML version.");
            }
        }
    }

    /// <summary>Provides RecordEnd behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <returns>The operation result.</returns>
    private long RecordEnd(BamlRecordType record)
    {
        if (!IsVariable(record))
        {
            return -1;
        }

        var start = _reader.BaseStream.Position;
        var size = _reader.Read7BitEncodedInt();
        var end = start + size;
        if (size < 1 || end > _reader.BaseStream.Length)
        {
            throw new InvalidDataException($"Invalid BAML record length at {start}.");
        }

        return end;
    }

    /// <summary>Provides ReadStructure behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <returns>The operation result.</returns>
    private bool ReadStructure(BamlRecordType record)
    {
        return record switch
        {
            BamlRecordType.DocumentStart => Skip(sizeof(bool) + sizeof(bool) + sizeof(int)),
            BamlRecordType.ElementStart => StartElement(),
            BamlRecordType.ElementEnd => EndElement(),
            BamlRecordType.ConnectionId => Connect(),
            BamlRecordType.ContentProperty => ReadContentProperty(),
            BamlRecordType.PropertyComplexStart => StartProperty(),
            BamlRecordType.PropertyComplexEnd => EndProperty(),
            BamlRecordType.DeferableContentStart => ReadDeferredContent(),
            _ => false
        };
    }

    /// <summary>Provides ReadProperty behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <param name="end">The end value.</param>
    /// <returns>The operation result.</returns>
    private bool ReadProperty(BamlRecordType record, long end)
    {
        switch (record)
        {
            case BamlRecordType.Property or BamlRecordType.PropertyWithConverter:
                return ReadPropertyValue(record, end);
            case BamlRecordType.PropertyStringReference:
                return ReadStringReference();
            case BamlRecordType.PropertyTypeReference:
                return ReadTypeReference();
            case BamlRecordType.PropertyWithExtension:
                return ReadExtension();
            case BamlRecordType.Text or BamlRecordType.TextWithConverter:
                return ReadText(record, end);
            case BamlRecordType.DefAttribute:
            {
                var name = ReadString(end);
                var nameId = _reader.ReadInt16();
                if (nameId != -1)
                {
                    throw new NotSupportedException($"BAML definition attribute {nameId} is not supported.");
                }

                SetText(CurrentElement(), "Name", name);
                RegisterName(name);
                return true;
            }

            default:
                return false;
        }
    }

    /// <summary>Provides ReadMetadata behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <param name="end">The end value.</param>
    /// <returns>The operation result.</returns>
    private bool ReadMetadata(BamlRecordType record, long end)
    {
        switch (record)
        {
            case BamlRecordType.TypeInfo or BamlRecordType.TypeSerializerInfo:
            {
                var typeId = _reader.ReadInt16();
                _typeAssemblies.Add(typeId, (short)(_reader.ReadInt16() & 0x0fff));
                _types.Add(typeId, ReadString(end));
                return true;
            }

            case BamlRecordType.AttributeInfo:
            {
                var attributeId = _reader.ReadInt16();
                _attributeOwners.Add(attributeId, _reader.ReadInt16());
                _ = _reader.ReadByte();
                _attributes.Add(attributeId, ReadString(end));
                return true;
            }

            case BamlRecordType.LineNumberAndPosition:
                return Skip(sizeof(long));
            case BamlRecordType.LinePosition:
                return Skip(sizeof(int));
            case BamlRecordType.StringInfo:
            {
                var stringId = _reader.ReadInt16();
                _strings.Add(stringId, ReadString(end));
                return true;
            }

            case BamlRecordType.AssemblyInfo:
            {
                var assemblyId = _reader.ReadInt16();
                _assemblies.Add(assemblyId, ReadString(end));
                return true;
            }

            case BamlRecordType.XmlnsProperty or BamlRecordType.PIMapping:
                return true;
            default:
                return false;
        }
    }

    /// <summary>Provides StartElement behavior.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool StartElement()
    {
        var typeId = _reader.ReadInt16();
        _ = _reader.ReadByte();
        if (_rootSeen && _frames.Count == 0)
        {
            throw new InvalidDataException("BAML document contains more than one root element.");
        }

        var useComponent = !_rootSeen && !_isDeferredValue;
        var type = useComponent ? _component.GetType() : ResolveType(typeId);
        var value = useComponent ? _component : CreateElement(type);
        if (useComponent)
        {
            _rootNameScope = InitializeNameScope();
        }

        if (_isDeferredValue && value is ISupportInitialize initialization)
        {
            initialization.BeginInit();
        }

        _rootSeen = true;
        _frames.Push(new ElementFrame(value, type));
        return true;
    }

    /// <summary>Provides ReadPropertyValue behavior.</summary>
    /// <param name="record">The record value.</param>
    /// <param name="end">The end value.</param>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadPropertyValue(BamlRecordType record, long end)
    {
        var attributeId = _reader.ReadInt16();
        var name = Attribute(attributeId);
        var value = ReadString(end);
        SetText(CurrentElement(), name, value);
        if (name == "Name")
        {
            RegisterName(value);
        }

        if (record != BamlRecordType.PropertyWithConverter)
        {
            return true;
        }

        _ = _reader.ReadInt16();
        return true;
    }

    /// <summary>Assigns a string table property value.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadStringReference()
    {
        var name = Attribute(_reader.ReadInt16());
        var id = _reader.ReadInt16();
        SetText(CurrentElement(), name, _strings.GetValueOrDefault(id) ?? throw new InvalidDataException($"Undefined BAML string identifier {id}."));
        return true;
    }

    /// <summary>Assigns implicit text content.</summary>
    /// <param name="record">The text record identifier.</param>
    /// <param name="end">The bounded record end.</param>
    /// <returns>Whether the record was handled.</returns>
    private bool ReadText(BamlRecordType record, long end)
    {
        var text = ReadString(end);
        var target = CurrentElement();
        SetText(target, typeof(TextBlock).IsAssignableFrom(target.RuntimeType) ? "Text" : "Content", text);
        return record != BamlRecordType.TextWithConverter || Skip(sizeof(short));
    }

    /// <summary>Provides RegisterName behavior.</summary>
    /// <param name="name">The name value.</param>
    private void RegisterName(string name)
    {
        if (CurrentElement().Value is FrameworkElementFactory)
        {
            return;
        }

        _rootNameScope?.RegisterName(name, CurrentElement().Value);
    }

    /// <summary>Preserves the root's own scope or attaches one before reading name records.</summary>
    /// <returns>The scope used by the component's realized elements.</returns>
    private INameScope? InitializeNameScope()
    {
        if (_component is INameScope intrinsicScope)
        {
            return intrinsicScope;
        }

        if (_component is not DependencyObject owner)
        {
            return null;
        }

        if (NameScope.GetNameScope(owner) is { } attachedScope)
        {
            return attachedScope;
        }

        var scope = new NameScope();
        NameScope.SetNameScope(owner, scope);
        return scope;
    }

    /// <summary>Provides Connect behavior.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool Connect()
    {
        var connectionId = _reader.ReadInt32();
        if (CurrentElement().Value is FrameworkElementFactory)
        {
            throw new NotSupportedException("BAML template connection identifiers require deferred style connector support.");
        }

        if (_component is not IComponentConnector connector)
        {
            return true;
        }

        connector.Connect(connectionId, CurrentElement().Value);
        return true;
    }

    /// <summary>Ends the current element.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool EndElement()
    {
        var element = CurrentElement();
        _ = _frames.Pop();
        if (_isDeferredValue)
        {
            return CompleteDeferredElement(element, _frames.TryPeek(out var deferredParent) ? deferredParent : null);
        }

        if (!_frames.TryPeek(out var parent))
        {
            return true;
        }

        Attach(parent, element.Value);
        return true;
    }

    /// <summary>Consumes a fixed size protocol payload.</summary>
    /// <param name="bytes">The byte count.</param>
    /// <returns>Whether the record was handled.</returns>
    private bool Skip(int bytes)
    {
        if (_reader.ReadBytes(bytes).Length == bytes)
        {
            return true;
        }

        throw new EndOfStreamException("Truncated BAML record.");
    }

    /// <summary>Provides ValidateEnd behavior.</summary>
    private void ValidateEnd()
    {
        if (_frames.Count == 0 && _rootSeen)
        {
            return;
        }

        throw new InvalidDataException("Unbalanced BAML document.");
    }

    /// <summary>Provides FinishRecord behavior.</summary>
    /// <param name="end">The end value.</param>
    /// <param name="offset">The offset value.</param>
    /// <param name="record">The record value.</param>
    private void FinishRecord(long end, long offset, BamlRecordType record)
    {
        if (end < 0)
        {
            return;
        }

        if (_reader.BaseStream.Position > end)
        {
            throw new InvalidDataException($"BAML record {record} overran its declared length at {offset}.");
        }

        _reader.BaseStream.Position = end;
    }

    /// <summary>Provides ReadString behavior.</summary>
    /// <param name="end">The end value.</param>
    /// <returns>The operation result.</returns>
    private string ReadString(long end)
    {
        var length = _reader.Read7BitEncodedInt();
        var remaining = (end >= 0 ? end : _reader.BaseStream.Length) - _reader.BaseStream.Position;
        if (length < 0 || length > remaining || length > MaxStringBytes)
        {
            throw new InvalidDataException("BAML string exceeds its record boundary or size limit.");
        }

        return new UTF8Encoding(false, true).GetString(_reader.ReadBytes(length));
    }

    /// <summary>Resolves protocol type identifiers to available runtime types.</summary>
    /// <param name="id">The id value.</param>
    /// <returns>The operation result.</returns>
    private Type ResolveType(short id)
    {
        var name = id < 0 && -id < BamlKnownTypes.GetCount() ? BamlKnownTypes.GetName(-id) : _types.GetValueOrDefault(id);
        return _component.GetType().Assembly.GetType(name ?? string.Empty) ?? FindRuntimeType(name) ?? ResolveAssemblyType(id, name)
            ?? throw new NotSupportedException($"BAML type {id} ({name}) is not available in the portable runtime.");
    }

    /// <summary>Resolves custom types from their recorded assembly identity after portable framework mapping.</summary>
    /// <param name="id">The serialized type identifier.</param>
    /// <param name="name">The serialized full type name.</param>
    /// <returns>The type when its assembly is available.</returns>
    private Type? ResolveAssemblyType(short id, string? name)
    {
        return name is not null && _typeAssemblies.TryGetValue(id, out var assemblyId) && _assemblies.TryGetValue(assemblyId, out var identity)
            ? System.Reflection.Assembly.Load(identity).GetType(name)
            : null;
    }

    /// <summary>Provides Attribute behavior.</summary>
    /// <param name="id">The id value.</param>
    /// <returns>The operation result.</returns>
    private string Attribute(short id)
    {
        if (id >= 0)
        {
            return _attributes.GetValueOrDefault(id) ?? throw new InvalidDataException($"Undefined BAML property identifier {id}.");
        }

        if (-id >= BamlKnownProperties.GetCount())
        {
            throw new InvalidDataException($"Unknown BAML property identifier {id}.");
        }

        var known = BamlKnownProperties.GetName(-id);
        return known[(known.IndexOf('_', StringComparison.Ordinal) + 1)..];
    }
}
