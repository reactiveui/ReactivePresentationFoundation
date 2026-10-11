// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Limits a shared reader to one object or member subtree.</summary>
internal sealed class XamlSubreader : XamlReader, IXamlLineInfo
{
    /// <summary>The shared parent reader.</summary>
    private readonly XamlReader _reader;

    /// <summary>The optional parent line information provider.</summary>
    private readonly IXamlLineInfo _lineInfoReader;

    /// <summary>Whether the subtree starts at a member.</summary>
    private readonly bool _rootIsStartMember;

    /// <summary>Whether the subtree has ended.</summary>
    private bool _done;

    /// <summary>Whether the current parent node has yet to be exposed.</summary>
    private bool _firstRead = true;

    /// <summary>The current matching node depth.</summary>
    private int _depth;

    /// <summary>Initializes a new instance of the <see cref="XamlSubreader"/> class.</summary>
    /// <param name="reader">The parent reader.</param>
    public XamlSubreader(XamlReader reader)
    {
        _reader = reader;
        _lineInfoReader = reader as IXamlLineInfo;
        _rootIsStartMember = reader.NodeType == XamlNodeType.StartMember;
    }

    /// <inheritdoc/>
    public override XamlNodeType NodeType => IsEmpty ? XamlNodeType.None : _reader.NodeType;

    /// <inheritdoc/>
    public override bool IsEof => IsEmpty || _reader.IsEof;

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace => IsEmpty ? null : _reader.Namespace;

    /// <inheritdoc/>
    public override XamlType Type => IsEmpty ? null : _reader.Type;

    /// <inheritdoc/>
    public override object Value => IsEmpty ? null : _reader.Value;

    /// <inheritdoc/>
    public override XamlMember Member => IsEmpty ? null : _reader.Member;

    /// <inheritdoc/>
    public override XamlSchemaContext SchemaContext => _reader.SchemaContext;

    /// <inheritdoc/>
    public bool HasLineInfo => _lineInfoReader?.HasLineInfo ?? false;

    /// <inheritdoc/>
    public int LineNumber => _lineInfoReader?.LineNumber ?? 0;

    /// <inheritdoc/>
    public int LinePosition => _lineInfoReader?.LinePosition ?? 0;

    /// <summary>Gets a value indicating whether the subtree has no current node.</summary>
    private bool IsEmpty => _done || _firstRead;

    /// <inheritdoc/>
    public override bool Read()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlReader));
        if (_firstRead)
        {
            _firstRead = false;
            return true;
        }

        if (IsEof)
        {
            return false;
        }

        var nodeType = _reader.NodeType;
        if (_rootIsStartMember)
        {
            if (nodeType == XamlNodeType.StartMember)
            {
                _depth++;
            }
            else if (nodeType == XamlNodeType.EndMember)
            {
                _depth--;
            }
        }
        else if (nodeType is XamlNodeType.StartObject or XamlNodeType.GetObject)
        {
            _depth++;
        }
        else if (nodeType == XamlNodeType.EndObject)
        {
            _depth--;
        }

        if (_depth == 0)
        {
            _done = true;
        }

        _ = _reader.Read();
        return !IsEof;
    }
}
