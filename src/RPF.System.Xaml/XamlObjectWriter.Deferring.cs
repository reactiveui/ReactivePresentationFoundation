// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Xaml;

/// <summary>Captures deferred member nodes without constructing their objects.</summary>
public partial class XamlObjectWriter
{
    /// <summary>The balanced member and object scopes inside the capture.</summary>
    private readonly Stack<XamlNodeType> _deferredScopes = new();

    /// <summary>The active deferred member's replayable nodes.</summary>
    private XamlNodeList _deferredNodes;

    /// <summary>The loader selected by the destination schema member.</summary>
    private Schema.XamlValueConverter<XamlDeferringLoader> _deferredLoader;

    /// <summary>Whether the complete deferred root awaits its enclosing EndMember.</summary>
    private bool _deferredComplete;

    /// <summary>Whether a raw scalar has started an incomplete deferred node stream.</summary>
    private bool _deferredScalar;

    /// <summary>Starts capture when the schema supplies a deferring loader.</summary>
    /// <param name="member">The destination member.</param>
    private void BeginDeferredMember(XamlMember member)
    {
        var loader = member.DeferringLoader;
        if (loader is null)
        {
            return;
        }

        _deferredLoader = loader;
        _deferredComplete = false;
        _deferredScalar = false;
        _deferredNodes = new(_schemaContext);
        _deferredScopes.Push(XamlNodeType.StartMember);
    }

    /// <summary>Buffers a node and completes a balanced deferred member.</summary>
    /// <param name="kind">The incoming node kind.</param>
    /// <param name="value">The incoming node payload.</param>
    /// <returns>Whether the deferred capture consumed this node.</returns>
    private bool CaptureDeferredNode(XamlNodeType kind, object value)
    {
        if (_deferredNodes is null)
        {
            return false;
        }

        ValidateDeferredNode(kind);

        if (kind == XamlNodeType.EndMember && _deferredScopes.Count == 1)
        {
            if (!_deferredComplete)
            {
                if (_deferredScalar)
                {
                    _deferredNodes.Writer.WriteEndMember();
                    return true;
                }

                throw WriterError("A deferred member requires a complete object subtree or node list.");
            }

            CompleteDeferredMember();
            return true;
        }

        if (kind == XamlNodeType.Value && _deferredScopes.Count == 1 && value is XamlNodeList nodes)
        {
            _deferredNodes = nodes;
            _deferredComplete = true;
            return true;
        }

        BufferDeferredNode(kind, value);
        return true;
    }

    /// <summary>Validates the next node against the deferred capture boundary.</summary>
    /// <param name="kind">The incoming node kind.</param>
    private void ValidateDeferredNode(XamlNodeType kind)
    {
        if (_deferredComplete && kind != XamlNodeType.EndMember)
        {
            throw WriterError("A completed deferred value must be followed by EndMember.");
        }

        var scope = _deferredScopes.Peek();
        var expected = kind is XamlNodeType.StartMember or XamlNodeType.EndObject
            ? XamlNodeType.StartObject
            : XamlNodeType.StartMember;
        if (scope == expected)
        {
            return;
        }

        throw WriterError($"Unbalanced deferred node '{kind}' inside '{scope}'.");
    }

    /// <summary>Buffers a node while tracking balanced object and member scopes.</summary>
    /// <param name="kind">The incoming node kind.</param>
    /// <param name="value">The incoming node payload.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1534", Justification = "RCS1111 and SST1525 require braces around multi-statement switch sections.")]
    private void BufferDeferredNode(XamlNodeType kind, object value)
    {
        var writer = _deferredNodes.Writer;
        ((IXamlLineInfoConsumer)writer).SetLineInfo(_lineNumber, _linePosition);
        switch (kind)
        {
            case XamlNodeType.StartObject:
            {
                _deferredScopes.Push(XamlNodeType.StartObject);
                writer.WriteStartObject((XamlType)value);
                break;
            }

            case XamlNodeType.GetObject:
            {
                _deferredScopes.Push(XamlNodeType.StartObject);
                writer.WriteGetObject();
                break;
            }

            case XamlNodeType.StartMember:
            {
                _deferredScopes.Push(XamlNodeType.StartMember);
                writer.WriteStartMember((XamlMember)value);
                break;
            }

            case XamlNodeType.EndObject:
            {
                _ = _deferredScopes.Pop();
                writer.WriteEndObject();
                _deferredComplete = _deferredScopes.Count == 1;
                break;
            }

            case XamlNodeType.EndMember:
            {
                _ = _deferredScopes.Pop();
                writer.WriteEndMember();
                break;
            }

            default:
            {
                BufferDeferredValueNode(writer, kind, value);
                break;
            }
        }
    }

    /// <summary>Buffers scalar and namespace nodes without changing capture scopes.</summary>
    /// <param name="writer">The buffered node writer.</param>
    /// <param name="kind">The incoming node kind.</param>
    /// <param name="value">The incoming node payload.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1534", Justification = "RCS1111 and SST1525 require braces around multi-statement switch sections.")]
    private void BufferDeferredValueNode(XamlWriter writer, XamlNodeType kind, object value)
    {
        switch (kind)
        {
            case XamlNodeType.Value:
            {
                writer.WriteValue(value);
                _deferredScalar |= _deferredScopes.Count == 1;
                break;
            }

            case XamlNodeType.NamespaceDeclaration:
            {
                writer.WriteNamespace((NamespaceDeclaration)value);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Invokes the loader and assigns its result through ordinary member hooks.</summary>
    private void CompleteDeferredMember()
    {
        var nodes = _deferredNodes;
        nodes.Writer.Close();
        var frame = Current;
        var member = frame.Member;
        object value;
        var reader = nodes.GetReader();
        try
        {
            var loader = _deferredLoader.ConverterInstance ?? throw WriterError($"Cannot create deferring loader for '{member}'.");
            using var scope = new AmbientValueScope(this, reader);
            value = loader.Load(reader, WriterServiceProvider.Create(this, frame, member));
        }
        catch (Exception error)
        {
            ((IXamlIndexingReader)reader).CurrentIndex = -1;
            if (error is XamlException)
            {
                throw;
            }

            throw WriterError($"Deferred load for '{member}' threw an exception.", error);
        }

        _deferredNodes = null;
        _deferredLoader = null;
        _deferredScopes.Clear();
        _deferredComplete = false;
        AssignMember(frame, member, value, null);
        _result = null;
        frame.Member = null;
        frame.Value = null;
        frame.HasValue = false;
    }
}
