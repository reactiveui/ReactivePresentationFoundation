// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Reads XAML nodes that describe an existing object graph.</summary>
public class XamlObjectReader : XamlReader
{
    /// <summary>The schema context shared with graph descriptors.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>The eagerly observed, ordered graph nodes.</summary>
    private readonly List<XamlObjectNode> _nodes;

    /// <summary>The current public node.</summary>
    private XamlObjectNode _current;

    /// <summary>The next node's position.</summary>
    private int _position;

    /// <summary>Whether the graph has been read to completion.</summary>
    private bool _isEof;

    /// <summary>Initializes a new instance of the <see cref="XamlObjectReader"/> class.</summary>
    /// <param name="instance">The root object to describe, or null.</param>
    public XamlObjectReader(object instance)
        : this(instance, new XamlSchemaContext(), null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectReader"/> class with reader settings.</summary>
    /// <param name="instance">The root object to describe, or null.</param>
    /// <param name="settings">The settings to use, or null for defaults.</param>
    public XamlObjectReader(object instance, XamlObjectReaderSettings settings)
        : this(instance, new XamlSchemaContext(), settings)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectReader"/> class with a schema context.</summary>
    /// <param name="instance">The root object to describe, or null.</param>
    /// <param name="schemaContext">The schema context used to describe CLR types and members.</param>
    public XamlObjectReader(object instance, XamlSchemaContext schemaContext)
        : this(instance, schemaContext, null)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlObjectReader"/> class with a schema context and settings.</summary>
    /// <param name="instance">The root object to describe, or null.</param>
    /// <param name="schemaContext">The schema context used to describe CLR types and members.</param>
    /// <param name="settings">The settings to use, or null for defaults.</param>
    public XamlObjectReader(object instance, XamlSchemaContext schemaContext, XamlObjectReaderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        _schemaContext = schemaContext;
        _nodes = new XamlObjectGraph(schemaContext, settings).Describe(instance);
    }

    /// <summary>Gets the CLR instance associated with a start-object node.</summary>
    public virtual object Instance
    {
        get => _current.Instance;
    }

    /// <inheritdoc/>
    public override bool IsEof
    {
        get => _isEof;
    }

    /// <inheritdoc/>
    public override XamlMember Member
    {
        get => _current.Kind == XamlNodeType.StartMember ? (XamlMember)_current.Payload : null;
    }

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace
    {
        get => _current.Kind == XamlNodeType.NamespaceDeclaration ? (NamespaceDeclaration)_current.Payload : null;
    }

    /// <inheritdoc/>
    public override XamlNodeType NodeType
    {
        get => _current.Kind;
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves canonical metadata without a compiler-generated accessor attribute.")]
    public override XamlSchemaContext SchemaContext
    {
        get => _schemaContext;
    }

    /// <inheritdoc/>
    public override XamlType Type
    {
        get => _current.Kind == XamlNodeType.StartObject ? (XamlType)_current.Payload : null;
    }

    /// <inheritdoc/>
    public override object Value
    {
        get => _current.Kind == XamlNodeType.Value ? _current.Payload : null;
    }

    /// <inheritdoc/>
    public override bool Read()
    {
        if (_position < _nodes.Count)
        {
            _current = _nodes[_position];
            _position++;
            return true;
        }

        _current = default;
        _isEof = true;
        return false;
    }
}
