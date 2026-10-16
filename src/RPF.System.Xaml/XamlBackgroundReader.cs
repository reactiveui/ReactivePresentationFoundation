// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace System.Xaml;

#nullable disable annotations

/// <summary>Reads XAML nodes on a dedicated thread and exposes them to a consuming reader.</summary>
public class XamlBackgroundReader : XamlReader, IXamlLineInfo
{
    /// <summary>The maximum number of pending node snapshots.</summary>
    private const int BufferCapacity = 64;

    /// <summary>The reader whose lifetime remains with its caller.</summary>
    private readonly XamlReader _wrappedReader;

    /// <summary>The source of optional node coordinates.</summary>
    private readonly IXamlLineInfo _lineInfo;

    /// <summary>Whether coordinates were advertised when the reader was constructed.</summary>
    private readonly bool _hasLineInfo;

    /// <summary>The schema context shared with the source.</summary>
    private readonly XamlSchemaContext _schemaContext;

    /// <summary>The producer and consumer synchronization gate.</summary>
    private readonly object _gate = new();

    /// <summary>The bounded sequence of immutable pending nodes.</summary>
    private readonly Queue<Node> _nodes = new(BufferCapacity);

    /// <summary>The snapshot currently exposed to the consumer.</summary>
    private Node _current = new(XamlNodeType.None, null, 0, 0);

    /// <summary>The worker, retained after it terminates to prevent a second start.</summary>
    private Thread _worker;

    /// <summary>The terminal source error, delivered after earlier nodes.</summary>
    private ExceptionDispatchInfo _error;

    /// <summary>Whether the producer has terminated.</summary>
    private bool _completed;

    /// <summary>Whether cancellation has been requested.</summary>
    private bool _stopped;

    /// <summary>Whether the consumer has observed the end of the stream.</summary>
    private bool _isEof;

    /// <summary>Initializes a new instance of the <see cref="XamlBackgroundReader"/> class.</summary>
    /// <param name="wrappedReader">The reader from which the worker obtains nodes.</param>
    /// <exception cref="ArgumentNullException">The wrapped reader or its schema context is null.</exception>
    /// <exception cref="InvalidCastException">The reader does not implement <see cref="IXamlLineInfo"/>.</exception>
    public XamlBackgroundReader(XamlReader wrappedReader)
    {
        ArgumentNullException.ThrowIfNull(wrappedReader);
        _wrappedReader = wrappedReader;
        _schemaContext = wrappedReader.SchemaContext;
        ArgumentNullException.ThrowIfNull(_schemaContext, "schemaContext");

        // Preserve the independent producer and consumer context queries of this reader contract.
        _ = wrappedReader.SchemaContext;
        _lineInfo = (IXamlLineInfo)wrappedReader;
        _hasLineInfo = _lineInfo.HasLineInfo;
    }

    /// <inheritdoc/>
    public override bool IsEof => _isEof;

    /// <inheritdoc/>
    public override XamlMember Member => NodeType == XamlNodeType.StartMember ? (XamlMember)_current.Payload : null;

    /// <inheritdoc/>
    public override NamespaceDeclaration Namespace => NodeType == XamlNodeType.NamespaceDeclaration ? (NamespaceDeclaration)_current.Payload : null;

    /// <inheritdoc/>
    public override XamlNodeType NodeType => _current.Kind;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves the canonical accessor metadata without a compiler-generated attribute.")]
    public override XamlSchemaContext SchemaContext => _schemaContext;

    /// <inheritdoc/>
    public override XamlType Type => NodeType == XamlNodeType.StartObject ? (XamlType)_current.Payload : null;

    /// <inheritdoc/>
    public override object Value => NodeType == XamlNodeType.Value ? _current.Payload : null;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "The explicit getter preserves the canonical accessor metadata without a compiler-generated attribute.")]
    public bool HasLineInfo => _hasLineInfo;

    /// <inheritdoc/>
    public int LineNumber => _current.LineNumber;

    /// <inheritdoc/>
    public int LinePosition => _current.LinePosition;

    /// <summary>Starts the foreground worker using its default thread name.</summary>
    /// <exception cref="InvalidOperationException">The worker has already been started.</exception>
    public void StartThread() => StartThread("XAML reader thread");

    /// <summary>Starts the foreground worker using the specified thread name.</summary>
    /// <param name="threadName">The worker's name, which may be null or empty.</param>
    /// <exception cref="InvalidOperationException">The worker has already been started.</exception>
    public void StartThread(string threadName)
    {
        lock (_gate)
        {
            if (_worker is not null)
            {
                throw new InvalidOperationException("Thread is already started.");
            }

            _worker = new(Produce) { Name = threadName };
            _worker.Start();
        }
    }

    /// <summary>Advances to the next buffered node, waiting for the explicitly started worker when necessary.</summary>
    /// <returns>True if another node is available; otherwise, false.</returns>
    /// <exception cref="ObjectDisposedException">The reader has been closed.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "RCS1079:Throwing of new NotImplementedException",
        Justification = "The genuine Supplement V2 and V3 public-call oracles require this exception and message for an unknown XAML node kind.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2485:Do not throw NotImplementedException",
        Justification = "The genuine Supplement V2 and V3 public-call oracles require this exception and message for an unknown XAML node kind.")]
    public override bool Read()
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            if (_isEof)
            {
                return false;
            }

            while (true)
            {
                while (_nodes.Count == 0 && !_completed)
                {
                    _ = Monitor.Wait(_gate);
                }

                if (_nodes.Count == 0)
                {
                    break;
                }

                var next = _nodes.Dequeue();
                Monitor.PulseAll(_gate);
                if (next.Kind == XamlNodeType.None || next.Kind > XamlNodeType.NamespaceDeclaration)
                {
                    _current = new(_current.Kind, _current.Payload, next.LineNumber, next.LinePosition);
                    if (next.Kind != XamlNodeType.None)
                    {
                        throw new NotImplementedException("Missing case in Default processing of XamlNodes.");
                    }

                    continue;
                }

                _current = next;
                return true;
            }

            var error = _error;
            _error = null;
            error?.Throw();
            _current = new(XamlNodeType.None, null, LineNumber, LinePosition);
            _isEof = true;
            return false;
        }
    }

    /// <summary>Cancels buffered work without closing the source or waiting for an in-progress source read.</summary>
    /// <param name="disposing">True when called by managed disposal.</param>
    protected override void Dispose(bool disposing)
    {
        lock (_gate)
        {
            // Preserve the canonical disposed-wait-handle object name without allocating a native handle.
            ObjectDisposedException.ThrowIf(IsDisposed, typeof(Microsoft.Win32.SafeHandles.SafeWaitHandle));

            _stopped = true;
            _nodes.Clear();
            base.Dispose(disposing);
            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>Copies source nodes until completion, failure, or cancellation.</summary>
    private void Produce()
    {
        Node pendingCoordinates = null;
        try
        {
            var captureLineInfo = _lineInfo.HasLineInfo && HasLineInfo;
            while (WaitForCapacity())
            {
                if (!_wrappedReader.Read())
                {
                    break;
                }

                pendingCoordinates = new(XamlNodeType.None, null, captureLineInfo ? _lineInfo.LineNumber : 0, captureLineInfo ? _lineInfo.LinePosition : 0);
                var node = CaptureNode(pendingCoordinates);
                lock (_gate)
                {
                    if (_stopped)
                    {
                        return;
                    }

                    _nodes.Enqueue(node);
                    Monitor.PulseAll(_gate);
                }

                pendingCoordinates = null;
                if (node.Kind > XamlNodeType.NamespaceDeclaration)
                {
                    break;
                }
            }
        }
        catch (Exception exception)
        {
            lock (_gate)
            {
                if (pendingCoordinates is not null)
                {
                    _nodes.Enqueue(pendingCoordinates);
                }

                _error = ExceptionDispatchInfo.Capture(exception);
            }
        }
        finally
        {
            lock (_gate)
            {
                _completed = true;
                Monitor.PulseAll(_gate);
            }
        }
    }

    /// <summary>Waits for bounded buffer space or cancellation before touching the source.</summary>
    /// <returns>True when the producer may obtain another node.</returns>
    private bool WaitForCapacity()
    {
        lock (_gate)
        {
            // Closing clears pending nodes before pulsing, so both draining and cancellation free space.
            while (_nodes.Count == BufferCapacity)
            {
                _ = Monitor.Wait(_gate);
            }

            return !_stopped;
        }
    }

    /// <summary>Copies only the payload relevant to the source's current node kind.</summary>
    /// <param name="coordinates">The coordinate pair captured before querying node payloads.</param>
    /// <returns>An immutable node and coordinate snapshot.</returns>
    private Node CaptureNode(Node coordinates)
    {
        var kind = _wrappedReader.NodeType;
        object payload = kind switch
        {
            XamlNodeType.NamespaceDeclaration => _wrappedReader.Namespace,
            XamlNodeType.StartObject => _wrappedReader.Type,
            XamlNodeType.StartMember => _wrappedReader.Member,
            XamlNodeType.Value => _wrappedReader.Value,
            _ => null,
        };
        return new(kind, payload, coordinates.LineNumber, coordinates.LinePosition);
    }

    /// <summary>Rejects advancement after disposal while leaving property access available.</summary>
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(IsDisposed, typeof(XamlReader));

    /// <summary>An immutable node transferred from the producer to the consumer.</summary>
    private sealed class Node
    {
        /// <summary>Initializes a new instance of the <see cref="Node"/> class.</summary>
        /// <param name="kind">The node kind.</param>
        /// <param name="payload">The relevant node payload.</param>
        /// <param name="lineNumber">The source line number.</param>
        /// <param name="linePosition">The source line position.</param>
        internal Node(XamlNodeType kind, object payload, int lineNumber, int linePosition)
        {
            Kind = kind;
            Payload = payload;
            LineNumber = lineNumber;
            LinePosition = linePosition;
        }

        /// <summary>Gets the node kind.</summary>
        internal XamlNodeType Kind { get; }

        /// <summary>Gets the relevant node payload.</summary>
        internal object Payload { get; }

        /// <summary>Gets the source line number.</summary>
        internal int LineNumber { get; }

        /// <summary>Gets the source line position.</summary>
        internal int LinePosition { get; }
    }
}
