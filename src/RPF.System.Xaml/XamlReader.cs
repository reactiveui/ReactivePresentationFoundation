// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Provides the base contract for reading a stream of XAML nodes.</summary>
public abstract class XamlReader : IDisposable
{
    /// <summary>Whether disposal has been requested.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="XamlReader"/> class.</summary>
    protected XamlReader()
    {
    }

    /// <summary>Gets the current node kind.</summary>
    public abstract XamlNodeType NodeType { get; }

    /// <summary>Gets a value indicating whether the reader has reached the end of the stream.</summary>
    public abstract bool IsEof { get; }

    /// <summary>Gets the current namespace declaration.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716:IdentifiersShouldNotMatchKeywords", Justification = "The canonical XAML reader contract names this property Namespace.")]
    public abstract NamespaceDeclaration Namespace { get; }

    /// <summary>Gets the current object type.</summary>
    public abstract XamlType Type { get; }

    /// <summary>Gets the current node value.</summary>
    public abstract object Value { get; }

    /// <summary>Gets the current member.</summary>
    public abstract XamlMember Member { get; }

    /// <summary>Gets the schema context used by the reader.</summary>
    public abstract XamlSchemaContext SchemaContext { get; }

    /// <summary>Gets a value indicating whether the reader has been disposed.</summary>
    protected bool IsDisposed => _isDisposed;

    /// <summary>Advances the reader to the next node.</summary>
    /// <returns>True if the reader exposes another node; otherwise, false.</returns>
    public abstract bool Read();

    /// <summary>Skips the current node and any object or member subtree it starts.</summary>
    public virtual void Skip()
    {
        var nodeType = NodeType;
        if (nodeType == XamlNodeType.StartObject)
        {
            SkipFromTo(XamlNodeType.StartObject, XamlNodeType.EndObject);
        }
        else if (nodeType == XamlNodeType.StartMember)
        {
            SkipFromTo(XamlNodeType.StartMember, XamlNodeType.EndMember);
        }

        _ = Read();
    }

    /// <summary>Creates a reader limited to the current subtree.</summary>
    /// <returns>A reader that shares this reader's current position.</returns>
    public virtual XamlReader ReadSubtree() => new XamlSubreader(this);

    /// <summary>Closes the reader and releases its resources.</summary>
    public void Close() => ((IDisposable)this).Dispose();

    /// <inheritdoc/>
    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases resources used by the reader.</summary>
    /// <param name="disposing">True when managed resources can be released.</param>
    protected virtual void Dispose(bool disposing) => _isDisposed = true;

    /// <summary>Advances through matching nodes until the current region ends.</summary>
    /// <param name="startNodeType">The opening node kind.</param>
    /// <param name="endNodeType">The closing node kind.</param>
    private void SkipFromTo(XamlNodeType startNodeType, XamlNodeType endNodeType)
    {
        var depth = 1;
        while (depth > 0)
        {
            _ = Read();
            var nodeType = NodeType;
            if (nodeType == startNodeType)
            {
                depth++;
            }
            else if (nodeType == endNodeType)
            {
                depth--;
            }
        }
    }
}
