// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace RPF.Baml;

/// <summary>Reads bounded Microsoft BAML component records.</summary>
[RequiresUnreferencedCode("BAML records name types, members and converters by string, so the application must keep what the markup uses.")]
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

    /// <summary>Retains namespace declarations on their open object frames.</summary>
    private readonly Dictionary<ElementFrame, Dictionary<string, string>> _elementNamespaces = [];

    /// <summary>Tracks existing objects whose completion must not assign or initialize them.</summary>
    private readonly HashSet<ElementFrame> _retrievedElements = [];

    /// <summary>Preserves serialized declaring owners for explicit legacy property scopes.</summary>
    private readonly Dictionary<PropertyFrame, short> _propertyAttributes = [];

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

    /// <summary>Retains the assembly that holds the compiled resource when the root is not an instance of one of its types.</summary>
    private System.Reflection.Assembly? _localAssembly;

    /// <summary>Initializes a new instance of the <see cref="BamlDocumentReader"/> class.</summary>
    /// <param name="component">The existing root.</param>
    /// <param name="reader">The bounded binary reader.</param>
    internal BamlDocumentReader(object component, BinaryReader reader)
    {
        _component = component;
        _reader = reader;
    }

    /// <summary>Gets the assembly whose types a compiled local namespace names: the resource assembly when one was supplied, otherwise the assembly of the component.</summary>
    private System.Reflection.Assembly LocalAssembly => _localAssembly ?? _component.GetType().Assembly;

    /// <summary>Creates a reader for a document whose root the loader creates, resolving local types in the given assembly.</summary>
    /// <param name="reader">The bounded binary reader.</param>
    /// <param name="localAssembly">The assembly that holds the compiled resource.</param>
    /// <returns>The reader.</returns>
    internal static BamlDocumentReader ForRootDiscovery(BinaryReader reader, System.Reflection.Assembly? localAssembly) =>
        new(new object(), reader) { _localAssembly = localAssembly };

    /// <summary>Creates a reader that populates a root created for a document, resolving local types in the given assembly.</summary>
    /// <param name="component">The root the loader created from <see cref="ReadRootType"/>.</param>
    /// <param name="reader">The bounded binary reader.</param>
    /// <param name="localAssembly">The assembly that holds the compiled resource.</param>
    /// <returns>The reader.</returns>
    internal static BamlDocumentReader ForCreatedRoot(object component, BinaryReader reader, System.Reflection.Assembly? localAssembly) =>
        new(component, reader) { _localAssembly = localAssembly };

    /// <summary>Reads the metadata that precedes the root element and returns the type of the root.</summary>
    /// <returns>The type of the root element.</returns>
    internal Type ReadRootType()
    {
        ReadHeader();
        while (_reader.BaseStream.Position < _reader.BaseStream.Length)
        {
            var offset = _reader.BaseStream.Position;
            var record = (BamlRecordType)_reader.ReadByte();
            var end = RecordEnd(record);
            if (record == BamlRecordType.ElementStart)
            {
                return ResolveType(_reader.ReadInt16());
            }

            var handled = record == BamlRecordType.DocumentStart ? ReadStructure(record) : ReadMetadata(record, end);
            if (!handled)
            {
                throw new InvalidDataException($"BAML record {record} at offset {offset} precedes no root element.");
            }

            FinishRecord(end, offset, record);
        }

        throw new InvalidDataException("BAML document has no root element.");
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
            BamlRecordType.PropertyComplexStart => StartTrackedProperty(),
            BamlRecordType.PropertyComplexEnd => EndTrackedProperty(),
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
                if (nameId == UidDirectiveId)
                {
                    AssignUid(CurrentElement(), name);
                    return true;
                }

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

            case BamlRecordType.XmlnsProperty:
                return ReadNamespace(end);
            case BamlRecordType.PIMapping:
                return true;
            default:
                return false;
        }
    }

    /// <summary>Records an object-scoped BAML namespace declaration.</summary>
    /// <param name="end">The exclusive record boundary.</param>
    /// <returns>Whether the declaration was consumed.</returns>
    private bool ReadNamespace(long end)
    {
        var prefix = ReadString(end);
        var xmlNamespace = ReadString(end);
        var frame = CurrentElement();
        if (!_elementNamespaces.TryGetValue(frame, out var namespaces))
        {
            namespaces = AddNamespaceScope(frame);
        }

        namespaces.Add(prefix, NormalizeClrNamespace(xmlNamespace));
        if (end - _reader.BaseStream.Position < sizeof(short))
        {
            throw new InvalidDataException("BAML namespace assembly count exceeds its record boundary.");
        }

        var count = _reader.ReadInt16();
        if (count < 0 || count > (end - _reader.BaseStream.Position) / sizeof(short))
        {
            throw new InvalidDataException("BAML namespace assemblies exceed their record boundary.");
        }

        return Skip(count * sizeof(short));
    }

    /// <summary>Adds a namespace declaration scope to an open object frame.</summary>
    /// <param name="frame">The open object frame.</param>
    /// <returns>The new namespace bindings.</returns>
    private Dictionary<string, string> AddNamespaceScope(ElementFrame frame)
    {
        Dictionary<string, string> namespaces = [with(comparer: StringComparer.Ordinal)];
        _elementNamespaces.Add(frame, namespaces);
        return namespaces;
    }

    /// <summary>Qualifies local CLR namespaces for the compiled component assembly.</summary>
    /// <param name="xmlNamespace">The serialized namespace.</param>
    /// <returns>The namespace with the local assembly supplied where required.</returns>
    private string NormalizeClrNamespace(string xmlNamespace)
    {
        if (!xmlNamespace.StartsWith("clr-namespace:", StringComparison.Ordinal))
        {
            return xmlNamespace;
        }

        var separator = xmlNamespace.IndexOf(';', StringComparison.Ordinal);
        var assemblyName = LocalAssembly.FullName;
        if (separator < 0)
        {
            return $"{xmlNamespace};assembly={assemblyName}";
        }

        var equals = xmlNamespace.IndexOf('=', StringComparison.Ordinal);
        if (equals < 0)
        {
            throw new ArgumentException($"Missing '=' in URI {xmlNamespace}.");
        }

        var keyword = xmlNamespace.AsSpan(separator + 1, equals - separator - 1);
        if (!keyword.Equals("assembly", StringComparison.Ordinal))
        {
            throw new ArgumentException($"Part between ';' and '=' is not 'assembly' URI {xmlNamespace}.");
        }

        return xmlNamespace.AsSpan(equals + 1).TrimStart().IsEmpty ? xmlNamespace + assemblyName : xmlNamespace;
    }

    /// <summary>Captures nearest object namespace bindings for a deferred dictionary.</summary>
    /// <returns>A detached prefix-to-namespace snapshot.</returns>
    private Dictionary<string, string> CaptureNamespaces()
    {
        Dictionary<string, string> result = [with(comparer: StringComparer.Ordinal)];
        foreach (var frame in _frames)
        {
            if (frame is not ElementFrame element || !_elementNamespaces.TryGetValue(element, out var namespaces))
            {
                continue;
            }

            foreach (var entry in namespaces)
            {
                _ = result.TryAdd(entry.Key, entry.Value);
            }
        }

        return result;
    }

    /// <summary>Provides StartElement behavior.</summary>
    /// <returns>Whether the record was handled.</returns>
    private bool StartElement()
    {
        var typeId = _reader.ReadInt16();
        var flags = _reader.ReadByte();
        if (flags > ValidElementFlags)
        {
            throw new InvalidDataException("A compiled resource has invalid element flags.");
        }

        if ((flags & RetrievedObjectFlag) != 0)
        {
            return StartRetrievedElement(ResolveType(typeId));
        }

        if (_rootSeen && _frames.Count == 0)
        {
            throw new InvalidDataException("BAML document contains more than one root element.");
        }

        return StartConstructedElement(typeId);
    }

    /// <summary>Constructs an ordinary element or hydrates the supplied document root.</summary>
    /// <param name="typeId">The serialized element type identifier.</param>
    /// <returns>Whether the ordinary element was opened.</returns>
    private bool StartConstructedElement(short typeId)
    {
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

    /// <summary>Opens a legacy complex property while retaining its serialized declaring owner.</summary>
    /// <returns>Whether the explicit property was opened.</returns>
    private bool StartTrackedProperty()
    {
        var attributePosition = _reader.BaseStream.Position;
        var attributeId = _reader.ReadInt16();
        var declaredOwner = ResolveAvailableCompiledOwner(attributeId);
        if (declaredOwner is null)
        {
            // Preserve lazy external-type resolution on the existing compiler path.
            _reader.BaseStream.Position = attributePosition;
            var handled = StartProperty();
            _propertyAttributes.Add((PropertyFrame)_frames.Peek(), attributeId);
            return handled;
        }

        var owner = CurrentElement();
        if (!declaredOwner.IsAssignableFrom(owner.RuntimeType))
        {
            throw new NotSupportedException("BAML complex property owner is not supported.");
        }

        var name = Attribute(attributeId);
        _ = Property(declaredOwner, name);
        var property = new PropertyFrame(owner, name);
        _propertyAttributes.Add(property, attributeId);
        _frames.Push(property);
        return true;
    }

    /// <summary>Closes a legacy complex property and releases its owner metadata.</summary>
    /// <returns>Whether the matched explicit property was closed.</returns>
    private bool EndTrackedProperty()
    {
        var property = _frames.TryPeek(out var current) ? current as PropertyFrame : null;
        var handled = EndProperty();
        if (property is not null)
        {
            _ = _propertyAttributes.Remove(property);
        }

        return handled;
    }

    /// <summary>Retrieves an existing explicit property value during actual fragment inflation.</summary>
    /// <param name="type">The serialized type retained for subsequent member records.</param>
    /// <returns>Whether the retrieved element was opened.</returns>
    private bool StartRetrievedElement(Type type)
    {
        if (!_frames.TryPeek(out var parent) || parent is not PropertyFrame { HasValue: false } property ||
            property.Owner.Value is FrameworkElementFactory)
        {
            throw new NotSupportedException("BAML retrieved objects require an unfilled explicit property.");
        }

        var attributeId = _propertyAttributes[property];
        var owner = AttributeOwner(attributeId);
        if (!owner.IsAssignableFrom(property.Owner.RuntimeType))
        {
            throw new NotSupportedException("BAML retrieved property owner is not supported.");
        }

        var schema = XamlReader.GetWpfSchemaContext();
        var member = schema.GetXamlType(owner).GetMember(Attribute(attributeId));
        if (member?.IsAttachable != false || member.IsWriteOnly ||
            !member.Type.UnderlyingType.IsAssignableFrom(type))
        {
            throw new NotSupportedException("BAML retrieved property metadata is not supported.");
        }

        var value = member.Invoker.GetValue(property.Owner.Value)
            ?? throw new InvalidDataException("BAML retrieved property value is null.");
        var element = new ElementFrame(value, type);
        _ = _retrievedElements.Add(element);
        _rootSeen = true;
        _frames.Push(element);
        return true;
    }

    /// <summary>Completes an existing object without setting its property or replaying lifecycle hooks.</summary>
    /// <param name="element">The completed element.</param>
    /// <param name="parent">The explicit property receiving its completion.</param>
    /// <returns>Whether this element was retrieved rather than constructed.</returns>
    private bool CompleteRetrievedElement(ElementFrame element, object? parent)
    {
        if (!_retrievedElements.Remove(element))
        {
            return false;
        }

        if (parent is not PropertyFrame { HasValue: false } property)
        {
            throw new InvalidDataException("BAML retrieved object has no matching explicit property.");
        }

        property.HasValue = true;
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
        _ = _elementNamespaces.Remove(element);
        if (_isDeferredValue)
        {
            return CompleteDeferredElement(element, _frames.TryPeek(out var deferredParent) ? deferredParent : null);
        }

        var parent = _frames.TryPeek(out var receivingFrame) ? receivingFrame : null;
        if (CompleteRetrievedElement(element, parent) || parent is null)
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
        return LocalAssembly.GetType(name ?? string.Empty) ?? FindRuntimeType(name) ?? ResolveAssemblyType(id, name)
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
