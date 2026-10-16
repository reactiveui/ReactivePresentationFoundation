// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Stores XAML nodes for replay by independent readers after writing completes.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Design",
    "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable",
    Justification = "The canonical node list exposes its writer for caller-controlled closure and is not disposable.")]
public class XamlNodeList
{
    /// <summary>The records available for replay.</summary>
    private readonly List<XamlBufferNode> _nodes;

    /// <summary>The writer retained across clears.</summary>
    private readonly XamlWriter _writer;

    /// <summary>Whether the writer has completed the stream.</summary>
    private bool _readMode;

    /// <summary>Whether any line record has been written.</summary>
    private bool _hasLineInfo;

    /// <summary>Initializes a new instance of the <see cref="XamlNodeList"/> class.</summary>
    /// <param name="schemaContext">The schema context shared by the writer and readers.</param>
    public XamlNodeList(XamlSchemaContext schemaContext)
        : this(schemaContext, 0)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XamlNodeList"/> class with an initial capacity.</summary>
    /// <param name="schemaContext">The schema context shared by the writer and readers.</param>
    /// <param name="size">The initial node capacity.</param>
    public XamlNodeList(XamlSchemaContext schemaContext, int size)
    {
        ArgumentNullException.ThrowIfNull(schemaContext);
        _nodes = [with(capacity: size)];
        _writer = new XamlBufferWriter(schemaContext, Add);
    }

    /// <summary>Gets the number of stored records, including line records.</summary>
    public int Count => _nodes.Count;

    /// <summary>Gets the writer that appends nodes to this list.</summary>
    public XamlWriter Writer => _writer;

    /// <summary>Removes stored nodes and returns the list to write mode.</summary>
    /// <remarks>The existing writer and its disposal state are retained.</remarks>
    public void Clear()
    {
        _nodes.Clear();
        _readMode = false;
    }

    /// <summary>Creates an independent reader over the completed list.</summary>
    /// <returns>A reader positioned before the first node.</returns>
    public XamlReader GetReader()
    {
        EnsureReadMode();
        return new ListReader(this);
    }

    /// <summary>Appends a record or marks writing complete.</summary>
    /// <param name="node">The record to append.</param>
    private void Add(XamlBufferNode node)
    {
        if (node.IsEof)
        {
            _readMode = true;
            return;
        }

        _nodes.Add(node);
        _hasLineInfo |= node.IsLineInfo;
    }

    /// <summary>Requires the writer to complete before stored records are read.</summary>
    private void EnsureReadMode()
    {
        if (_readMode)
        {
            return;
        }

        throw new XamlException("Close the XAML writer before reading the node list.");
    }

    /// <summary>Reads a fixed number of records while maintaining its own index.</summary>
    private sealed class ListReader : XamlBufferReader, IXamlIndexingReader
    {
        /// <summary>The owner of the stored records.</summary>
        private readonly XamlNodeList _owner;

        /// <summary>The current raw record index.</summary>
        private int _index = -1;

        /// <summary>Initializes a new instance of the <see cref="ListReader"/> class.</summary>
        /// <param name="owner">The completed list.</param>
        internal ListReader(XamlNodeList owner)
            : base(owner.Writer.SchemaContext, owner._hasLineInfo)
        {
            _owner = owner;
            Count = owner.Count;
        }

        /// <inheritdoc/>
        public int Count { get; }

        /// <inheritdoc/>
        public int CurrentIndex
        {
            get => _index;
            set => SetCurrentIndex(value);
        }

        /// <inheritdoc/>
        public override bool Read()
        {
            ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlReader));
            while (_index < Count - 1)
            {
                // Advance before checking the owner, preserving stale-reader position on failure.
                var index = ++_index;
                _owner.EnsureReadMode();
                CurrentNode = _owner._nodes[index];
                if (CurrentNode.NodeType != XamlNodeType.None)
                {
                    return true;
                }

                CurrentLine = CurrentNode;
            }

            _index = Count;
            CurrentNode = new(isEof: true);
            CurrentLine = default;
            return false;
        }

        /// <summary>Seeks to a stored record or resets the reader to its initial state.</summary>
        /// <param name="value">The raw record index.</param>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Usage",
            "CA2201:Do not raise reserved exception types",
            Justification = "Canonical IXamlIndexingReader reports invalid indices with IndexOutOfRangeException.")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Design",
            "SST2409:Do not throw runtime-reserved exceptions",
            Justification = "Canonical IXamlIndexingReader reports invalid indices with IndexOutOfRangeException.")]
        private void SetCurrentIndex(int value)
        {
            if (value < -1 || value > Count)
            {
                throw new IndexOutOfRangeException();
            }

            if (value == -1)
            {
                _index = -1;
                CurrentNode = default;
                CurrentLine = default;
                return;
            }

            _index = value - 1;
            _ = Read();
        }
    }
}
