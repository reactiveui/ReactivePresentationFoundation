// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Buffers XAML nodes in the order written and removes each record when read.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable",
    Justification = "The canonical node queue exposes its writer and reader for caller-controlled closure and is not disposable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1711:IdentifiersShouldNotHaveIncorrectSuffix", Justification = "XamlNodeQueue is the canonical public type name.")]
public class XamlNodeQueue
{
    /// <summary>The records waiting to be read.</summary>
    private readonly Queue<XamlBufferNode> _nodes = new();

    /// <summary>The writer that appends records.</summary>
    private readonly XamlWriter _writer;

    /// <summary>The lazily created, shared reader.</summary>
    private QueueReader _reader;

    /// <summary>Whether any line record has been written.</summary>
    private bool _hasLineInfo;

    /// <summary>Initializes a new instance of the <see cref="XamlNodeQueue"/> class.</summary>
    /// <param name="schemaContext">The schema context shared by the writer and reader.</param>
    public XamlNodeQueue(XamlSchemaContext schemaContext)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        _writer = new XamlBufferWriter(schemaContext, Add);
    }

    /// <summary>Gets the number of queued records, including line and end-of-stream records.</summary>
    public int Count => _nodes.Count;

    /// <summary>Gets a value indicating whether no records are waiting to be read.</summary>
    public bool IsEmpty => _nodes.Count == 0;

    /// <summary>Gets the shared reader that consumes queued nodes.</summary>
    public XamlReader Reader => _reader ??= new QueueReader(this);

    /// <summary>Gets the writer that appends nodes to this queue.</summary>
    public XamlWriter Writer => _writer;

    /// <summary>Appends a record and updates the reader's line-information availability.</summary>
    /// <param name="node">The record to append.</param>
    private void Add(XamlBufferNode node)
    {
        _nodes.Enqueue(node);
        if (!node.IsLineInfo)
        {
            return;
        }

        _hasLineInfo = true;
        if (_reader is null)
        {
            return;
        }

        _reader.HasLineInfo = true;
    }

    /// <summary>Consumes records from the queue while retaining the last source coordinates.</summary>
    private sealed class QueueReader : XamlBufferReader
    {
        /// <summary>The owner of the queued records.</summary>
        private readonly XamlNodeQueue _owner;

        /// <summary>Initializes a new instance of the <see cref="QueueReader"/> class.</summary>
        /// <param name="owner">The queue to consume.</param>
        internal QueueReader(XamlNodeQueue owner)
            : base(owner.Writer.SchemaContext, owner._hasLineInfo) => _owner = owner;

        /// <inheritdoc/>
        public override bool Read()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlReader));
            while (true)
            {
                CurrentNode = _owner._nodes.TryDequeue(out var node) ? node : new XamlBufferNode(isEof: true);
                if (CurrentNode.NodeType != XamlNodeType.None)
                {
                    return true;
                }

                if (CurrentNode.IsEof)
                {
                    return false;
                }

                CurrentLine = CurrentNode;
            }
        }
    }
}
