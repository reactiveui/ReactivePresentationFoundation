// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Globalization/BamlResourceDeserializer.cs.
using System.Runtime.InteropServices;
using System.Windows.Markup;
using RPF.Baml;

namespace MS.Internal.Globalization;

#nullable disable annotations

/// <summary>
/// Builds the BAML tree of a stream. It works on the records of the stream and knows nothing about localization except for the
/// x:Uid of the elements and the nesting of properties, which the inheritance of localizability follows.
/// </summary>
internal sealed class BamlResourceDeserializer
{
    /// <summary>The flag of an element start that is created with a type converter.</summary>
    private const int UseTypeConverterFlag = 1;

    /// <summary>The flag of an element start that was injected by the compiler.</summary>
    private const int InjectedFlag = 2;

    /// <summary>The initial capacity of the lookups of the properties of an element.</summary>
    private const int InitialCapacity = 8;

    /// <summary>The number of the second occurrence of a property.</summary>
    private const int SecondOccurrence = 2;

    /// <summary>The stack of the open nodes.</summary>
    private readonly Stack<BamlTreeNode> _bamlTreeStack = new();

    /// <summary>The stacks of the nodes of each property that take part in the inheritance of its localizability.</summary>
    private readonly Dictionary<string, Stack<ILocalizabilityInheritable>> _propertyInheritanceTreeStack = [with(capacity: InitialCapacity)];

    /// <summary>The number of the occurrences of each property of the current element, or the node of its first occurrence.</summary>
    private readonly Dictionary<string, object> _propertyOccurrences = [with(capacity: InitialCapacity)];

    /// <summary>The map table records of the stream.</summary>
    private readonly List<BamlRecord> _tables = [];

    /// <summary>The definitions of the map table records.</summary>
    private readonly BamlMapTable _map = new();

    /// <summary>The namespace declarations of the stream.</summary>
    private readonly BamlNamespaceContext _namespaces = new();

    /// <summary>The keys of the deferred contents of the stream.</summary>
    private readonly BamlDeferredKeyTracker _keys = new();

    /// <summary>The text of the values of the property records that are not strings.</summary>
    private readonly BamlPropertyValueResolver _values;

    /// <summary>The open node that receives new nodes as children.</summary>
    private BamlTreeNode _currentParent;

    /// <summary>The root of the tree.</summary>
    private BamlStartDocumentNode _root;

    /// <summary>The number of nodes of the tree.</summary>
    private int _nodeCount;

    /// <summary>Initializes a new instance of the <see cref="BamlResourceDeserializer"/> class.</summary>
    private BamlResourceDeserializer() => _values = new(_map, _namespaces, _keys);

    /// <summary>Builds the tree of a BAML stream.</summary>
    /// <param name="bamlStream">The stream, which is not closed.</param>
    /// <returns>The tree.</returns>
    /// <exception cref="XamlParseException">The stream is not valid BAML.</exception>
    internal static BamlTree LoadBaml(Stream bamlStream)
    {
        try
        {
            return new BamlResourceDeserializer().LoadBamlImp(BamlRecordParser.Parse(bamlStream));
        }
        catch (InvalidDataException ex)
        {
            throw new XamlParseException(ex.Message, ex);
        }
    }

    /// <summary>Determines whether a record type starts a complex property.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record starts a complex property.</returns>
    private static bool IsComplexPropertyStart(BamlRecordType type) =>
        type is BamlRecordType.PropertyComplexStart or BamlRecordType.PropertyArrayStart or BamlRecordType.PropertyIListStart
            or BamlRecordType.PropertyIDictionaryStart;

    /// <summary>Determines whether a record type ends a complex property.</summary>
    /// <param name="type">The record type.</param>
    /// <returns>Whether the record ends a complex property.</returns>
    private static bool IsComplexPropertyEnd(BamlRecordType type) =>
        type is BamlRecordType.PropertyComplexEnd or BamlRecordType.PropertyArrayEnd or BamlRecordType.PropertyIListEnd
            or BamlRecordType.PropertyIDictionaryEnd;

    /// <summary>Escapes a literal value that starts with a brace, which would otherwise read as a markup extension.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value that is escaped when necessary.</returns>
    private static string EscapeBrace(string value) => !string.IsNullOrEmpty(value) && value[0] == '{' ? $"{{}}{value}" : value;

    /// <summary>Builds the tree of the records of a document.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The tree.</returns>
    private BamlTree LoadBamlImp(BamlDocument document)
    {
        var records = document.Records;
        if (records.Count == 0 || records[0].Type != BamlRecordType.DocumentStart)
        {
            throw new XamlParseException("The BAML stream does not start with a document start record.");
        }

        BamlAnchorResolver.SkipTableRecords(records);
        foreach (var record in records)
        {
            if (BamlRecordLayout.IsTable(record.Type))
            {
                _map.Load(record);
                _tables.Add(record);
                if (record.Type == BamlRecordType.AssemblyInfo)
                {
                    _namespaces.AddAssembly(record.Strings[0]);
                }
            }
            else if (_root is not null && _bamlTreeStack.Count == 0)
            {
                throw new XamlParseException("The BAML stream continues after the end of the document.");
            }
            else
            {
                ReadRecord(record);
            }
        }

        if (_bamlTreeStack.Count > 0)
        {
            throw new XamlParseException("The BAML stream ends before the end of the document.");
        }

        return new(_root, _nodeCount, document.Version, _tables, _map, _namespaces);
    }

    /// <summary>Adds the nodes of a record to the tree.</summary>
    /// <param name="record">The record.</param>
    private void ReadRecord(BamlRecord record)
    {
        _keys.Observe(record, _bamlTreeStack.Count);
        var type = record.Type;
        if (type == BamlRecordType.DocumentStart)
        {
            _root = new(record);
            PushNodeToStack(_root);
        }
        else if (type == BamlRecordType.DocumentEnd)
        {
            AddChildToCurrentParent(new BamlEndDocumentNode(record));
            PopStack();
        }
        else if (type is BamlRecordType.ElementStart or BamlRecordType.StaticResourceStart or BamlRecordType.KeyElementStart
            or BamlRecordType.NamedElementStart)
        {
            ReadElementStart(record);
        }
        else if (type is BamlRecordType.ElementEnd or BamlRecordType.StaticResourceEnd or BamlRecordType.KeyElementEnd)
        {
            AddChildToCurrentParent(new BamlEndElementNode(record));
            PopStack();
        }
        else
        {
            ReadPropertyRecord(record);
        }
    }

    /// <summary>Adds the nodes of a record that is not part of the structure of the document.</summary>
    /// <param name="record">The record.</param>
    private void ReadPropertyRecord(BamlRecord record)
    {
        var type = record.Type;
        if (IsComplexPropertyStart(type))
        {
            ReadComplexPropertyStart(record);
        }
        else if (IsComplexPropertyEnd(type))
        {
            AddChildToCurrentParent(new BamlEndComplexPropertyNode(record));
            PopStack();
        }
        else if (type is BamlRecordType.Property or BamlRecordType.PropertyWithConverter or BamlRecordType.PropertyStringReference
            || BamlPropertyValueResolver.IsValueRecord(type))
        {
            ReadProperty(record);
        }
        else
        {
            ReadContent(record);
        }
    }

    /// <summary>Adds the node of a record that holds content, a definition attribute or something that the localization keeps unchanged.</summary>
    /// <param name="record">The record.</param>
    private void ReadContent(BamlRecord record)
    {
        if (record.Type == BamlRecordType.XmlnsProperty)
        {
            _namespaces.AddXmlns(record);
        }
        else if (record.Type == BamlRecordType.PIMapping)
        {
            _namespaces.AddMapping(record, _map);
        }

        AddChildToCurrentParent(CreateContentNode(record));
    }

    /// <summary>Creates the node of a record that holds content, a definition attribute or something that the localization keeps unchanged.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The node.</returns>
    private BamlTreeNode CreateContentNode(BamlRecord record) => record.Type switch
    {
        BamlRecordType.Text => new BamlTextNode(record.Value, null, null, record),
        BamlRecordType.TextWithId => new BamlTextNode(_map.GetString(record.FirstId), null, null, record),
        BamlRecordType.TextWithConverter =>
            new BamlTextNode(record.Value, _map.GetTypeAssemblyName(record.FirstId), _map.GetTypeName(record.FirstId), record),
        BamlRecordType.LiteralContent => new BamlLiteralContentNode(record.Value, record),
        BamlRecordType.DefAttribute => CreateDefAttributeNode(record),
        BamlRecordType.ContentProperty => CreateContentPropertyNode(record),
        _ => new BamlRecordNode(record),
    };

    /// <summary>Adds the node of an element start.</summary>
    /// <param name="record">The record.</param>
    private void ReadElementStart(BamlRecord record)
    {
        var typeId = record.FirstId;
        var flags = record.Numbers.Length > 1 ? record.Numbers[1] : 0;
        _propertyOccurrences.Clear();
        PushNodeToStack(
            new BamlStartElementNode(
                _map.GetTypeAssemblyName(typeId),
                _map.GetTypeName(typeId),
                (flags & InjectedFlag) != 0,
                (flags & UseTypeConverterFlag) != 0,
                record));
    }

    /// <summary>Adds the node of the start of a complex property.</summary>
    /// <param name="record">The record.</param>
    private void ReadComplexPropertyStart(BamlRecord record)
    {
        var ownerId = _map.GetAttributeOwner(record.FirstId);
        BamlStartComplexPropertyNode node = new(
            _map.GetTypeAssemblyName(ownerId),
            _map.GetTypeName(ownerId),
            _map.GetAttributeName(record.FirstId),
            record);
        node.LocalizabilityAncestor = PeekPropertyStack(node.PropertyName);
        PushPropertyToStack(node.PropertyName, node);
        PushNodeToStack(node);
    }

    /// <summary>Gets the value that a property record offers for localization.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The value, or null when the record is carried through because its value cannot be written as text.</returns>
    private string GetPropertyValue(BamlRecord record) => record.Type switch
    {
        BamlRecordType.PropertyStringReference => _map.GetString((short)record.Numbers[1]),
        BamlRecordType.Property or BamlRecordType.PropertyWithConverter => EscapeBrace(record.Value),
        _ => _values.GetValue(record),
    };

    /// <summary>Adds the node of a property with a string value or with a value that has a text form.</summary>
    /// <param name="record">The record.</param>
    private void ReadProperty(BamlRecord record)
    {
        var value = GetPropertyValue(record);
        if (value is null)
        {
            ReadContent(record);
            return;
        }

        var attributeId = record.FirstId;
        var ownerId = _map.GetAttributeOwner(attributeId);
        var usage = BamlPropertyValueResolver.IsValueRecord(record.Type) ? BamlAttributeUsage.Default : _map.GetAttributeUsage(attributeId);
        BamlPropertyNode node = new(
            _map.GetTypeAssemblyName(ownerId),
            _map.GetTypeName(ownerId),
            _map.GetAttributeName(attributeId),
            value,
            usage,
            record);
        node.LocalizabilityAncestor = PeekPropertyStack(node.PropertyName);
        PushPropertyToStack(node.PropertyName, node);
        AddChildToCurrentParent(node);
        NumberRepeatedProperty(node);
    }

    /// <summary>Numbers a property that occurs more than once on an element, which the compiler allows.</summary>
    /// <param name="node">The node of the property.</param>
    private void NumberRepeatedProperty(BamlPropertyNode node)
    {
        var name = $"{node.OwnerTypeFullName}.{node.PropertyName}";
        ref var occurrence = ref CollectionsMarshal.GetValueRefOrAddDefault(_propertyOccurrences, name, out var exists);
        if (!exists)
        {
            occurrence = node;
            return;
        }

        var index = SecondOccurrence;
        if (occurrence is BamlPropertyNode first)
        {
            first.Index = 1;
        }
        else if (occurrence is int next)
        {
            index = next;
        }

        node.Index = index;
        index++;
        occurrence = index;
    }

    /// <summary>Creates the node of a definition attribute, and remembers the x:Uid of the current element.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The node.</returns>
    private BamlDefAttributeNode CreateDefAttributeNode(BamlRecord record)
    {
        var name = _map.GetString((short)record.Numbers[0]);
        if (name == BamlConst.DefinitionUid && _currentParent is BamlStartElementNode element)
        {
            element.Uid = record.Value;
        }

        return new(name, record.Value, record);
    }

    /// <summary>Creates the node of the content property of the current element.</summary>
    /// <param name="record">The record.</param>
    /// <returns>The node.</returns>
    private BamlContentPropertyNode CreateContentPropertyNode(BamlRecord record)
    {
        var ownerId = _map.GetAttributeOwner(record.FirstId);
        return new(_map.GetTypeAssemblyName(ownerId), _map.GetTypeName(ownerId), _map.GetAttributeName(record.FirstId), record);
    }

    /// <summary>Adds a node as a child of the open node and makes it the open node.</summary>
    /// <param name="node">The node.</param>
    private void PushNodeToStack(BamlTreeNode node)
    {
        _currentParent?.AddChild(node);
        _bamlTreeStack.Push(node);
        _currentParent = node;
        _nodeCount++;
    }

    /// <summary>Adds a node as a child of the open node.</summary>
    /// <param name="node">The node.</param>
    private void AddChildToCurrentParent(BamlTreeNode node)
    {
        if (_currentParent is null)
        {
            throw new XamlParseException("The BAML stream has a record outside of the document.");
        }

        _currentParent.AddChild(node);
        _nodeCount++;
    }

    /// <summary>Closes the open node.</summary>
    private void PopStack()
    {
        var node = _bamlTreeStack.Pop();
        if (node.Children is not null)
        {
            foreach (var child in node.Children)
            {
                if (child is BamlStartComplexPropertyNode propertyNode)
                {
                    PopPropertyFromStack(propertyNode.PropertyName);
                }
            }
        }

        _currentParent = _bamlTreeStack.Count > 0 ? _bamlTreeStack.Peek() : null;
        _keys.Closed(_bamlTreeStack.Count);
    }

    /// <summary>Adds a node to the stack of the nodes of a property.</summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="node">The node.</param>
    private void PushPropertyToStack(string propertyName, ILocalizabilityInheritable node)
    {
        ref var stackForProperty = ref CollectionsMarshal.GetValueRefOrAddDefault(_propertyInheritanceTreeStack, propertyName, out _);
        stackForProperty ??= new();
        stackForProperty.Push(node);
    }

    /// <summary>Removes the last node from the stack of the nodes of a property.</summary>
    /// <param name="propertyName">The name of the property.</param>
    private void PopPropertyFromStack(string propertyName) => _propertyInheritanceTreeStack[propertyName].Pop();

    /// <summary>Gets the node that a property inherits its localizability from.</summary>
    /// <param name="propertyName">The name of the property.</param>
    /// <returns>The last node of the property, or the root of the document when there is none.</returns>
    private ILocalizabilityInheritable PeekPropertyStack(string propertyName) =>
        _propertyInheritanceTreeStack.TryGetValue(propertyName, out var stackForProperty) && stackForProperty.Count > 0
            ? stackForProperty.Peek()
            : _root;
}

#nullable restore annotations
