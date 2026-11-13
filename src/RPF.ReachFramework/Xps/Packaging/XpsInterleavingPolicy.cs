// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Packaging/XpsInterleavingPolicy.cs.
namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Decides the order in which the open parts of a package are committed.</summary>
/// <param name="order">The order the parts are written in.</param>
/// <param name="flushOnSubsetComplete">Whether committed parts wait for <see cref="SignalSubsetComplete"/> before they are written.</param>
/// <param name="report">Receives the progress: a part was added, or a set of parts was committed.</param>
internal sealed class XpsInterleavingPolicy(PackageInterleavingOrder order, bool flushOnSubsetComplete, Action<PackagingProgressEventArgs> report)
{
    /// <summary>The open parts, in the order they were added.</summary>
    private readonly List<InterleavingNode> _nodes = [];

    /// <summary>The position of a kind of part in the write order.</summary>
    private enum FlushOrder
    {
        /// <summary>The part is written as soon as it is committed.</summary>
        None,

        /// <summary>Written first.</summary>
        First,

        /// <summary>Written second.</summary>
        Second,

        /// <summary>Written third.</summary>
        Third,

        /// <summary>Written fourth.</summary>
        Fourth,

        /// <summary>Written fifth.</summary>
        Fifth,

        /// <summary>Written last.</summary>
        Sixth,
    }

    /// <summary>Writes the committed parts, when the policy waits for the font subsets.</summary>
    internal void SignalSubsetComplete()
    {
        if (!flushOnSubsetComplete)
        {
            return;
        }

        Flush();
    }

    /// <summary>Commits a part, at once or when its turn in the write order comes.</summary>
    /// <param name="node">The part to commit.</param>
    internal void Commit(INode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (order == PackageInterleavingOrder.None || FlushOrderOf(node) == FlushOrder.None)
        {
            RemoveNode(node);
            node.CommitInternal();
            return;
        }

        MarkCommitted(node);
        if (flushOnSubsetComplete)
        {
            return;
        }

        Flush();
    }

    /// <summary>Adds an open part and reports it.</summary>
    /// <param name="node">The part.</param>
    internal void AddItem(INode node)
    {
        _nodes.Add(new(node));
        var action = AddActionOf(node);
        if (action == PackagingAction.None)
        {
            return;
        }

        report(new(action, 1));
    }

    /// <summary>Gets the progress action reported when a part is added.</summary>
    /// <param name="node">The part.</param>
    /// <returns>The action, or <see cref="PackagingAction.None"/> for a part that is not reported.</returns>
    private static PackagingAction AddActionOf(INode node) => node switch
    {
        IXpsFixedDocumentSequenceWriter => PackagingAction.AddingDocumentSequence,
        IXpsFixedDocumentWriter => PackagingAction.AddingFixedDocument,
        IXpsFixedPageWriter => PackagingAction.AddingFixedPage,
        XpsImage => PackagingAction.ImageAdded,
        XpsFont => PackagingAction.FontAdded,
        XpsResource => PackagingAction.ResourceAdded,
        _ => PackagingAction.None,
    };

    /// <summary>Determines whether a part may stay open while the committed parts are written.</summary>
    /// <param name="node">The part.</param>
    /// <returns>Whether the part is a document, a sequence or the package.</returns>
    private static bool IsPartialFlushAllowed(INode node) => node is IXpsFixedDocumentWriter or IXpsFixedDocumentSequenceWriter or XpsDocument;

    /// <summary>Gets the position of a part in the write order.</summary>
    /// <param name="node">The part.</param>
    /// <returns>The position.</returns>
    private FlushOrder FlushOrderOf(INode node) => order switch
    {
        PackageInterleavingOrder.ResourceFirst => node switch
        {
            XpsResource => FlushOrder.First,
            XpsFixedPageReaderWriter => FlushOrder.Second,
            XpsFixedDocumentReaderWriter => FlushOrder.Third,
            XpsFixedDocumentSequenceReaderWriter => FlushOrder.Fourth,
            XpsDocument => FlushOrder.Fifth,
            _ => FlushOrder.None,
        },
        PackageInterleavingOrder.ResourceLast => node switch
        {
            XpsDocument => FlushOrder.First,
            XpsFixedDocumentSequenceReaderWriter => FlushOrder.Second,
            XpsFixedDocumentReaderWriter => FlushOrder.Third,
            XpsFixedPageReaderWriter => FlushOrder.Fourth,
            XpsResource => FlushOrder.Fifth,
            _ => FlushOrder.None,
        },
        PackageInterleavingOrder.ImagesLast => node switch
        {
            XpsImage => FlushOrder.Sixth,
            XpsResource => FlushOrder.First,
            XpsDocument => FlushOrder.Second,
            XpsFixedDocumentSequenceReaderWriter => FlushOrder.Third,
            XpsFixedDocumentReaderWriter => FlushOrder.Fourth,
            XpsFixedPageReaderWriter => FlushOrder.Fifth,
            _ => FlushOrder.None,
        },
        _ => FlushOrder.None,
    };

    /// <summary>Writes every committed part in the write order and flushes the parts that stay open.</summary>
    private void Flush()
    {
        if (order == PackageInterleavingOrder.None)
        {
            return;
        }

        ConfirmCommitted();
        var counts = default(FlushCounts);

        // Parts of the same kind keep the order they were added in.
        for (var flushOrder = FlushOrder.None; flushOrder <= FlushOrder.Sixth; flushOrder++)
        {
            FlushNodesOf(flushOrder, ref counts);
        }

        _ = _nodes.RemoveAll(static node => node.IsWritten);
        Report(counts);
    }

    /// <summary>Writes the committed parts of one position in the write order.</summary>
    /// <param name="flushOrder">The position.</param>
    /// <param name="counts">Receives the number of parts written.</param>
    private void FlushNodesOf(FlushOrder flushOrder, ref FlushCounts counts)
    {
        foreach (var entry in _nodes)
        {
            if (FlushOrderOf(entry.Node) != flushOrder)
            {
                continue;
            }

            if (!entry.IsCommitted)
            {
                entry.Node.Flush();
                continue;
            }

            counts.Count(entry.Node);
            entry.Node.CommitInternal();
            entry.IsWritten = true;
        }
    }

    /// <summary>Reports the parts a flush has written.</summary>
    /// <param name="counts">The number of parts written.</param>
    private void Report(FlushCounts counts)
    {
        if (counts.Pages != 0)
        {
            report(new(PackagingAction.FixedPageCompleted, counts.Pages));
        }

        if (counts.Documents != 0)
        {
            report(new(PackagingAction.FixedDocumentCompleted, counts.Documents));
        }

        if (counts.IsSequenceCommitted)
        {
            report(new(PackagingAction.DocumentSequenceCompleted, 1));
        }

        if (!counts.IsPackageCommitted)
        {
            return;
        }

        report(new(PackagingAction.XpsDocumentCommitted, 1));
    }

    /// <summary>Marks an open part as committed.</summary>
    /// <param name="node">The part.</param>
    private void MarkCommitted(INode node)
    {
        foreach (var entry in _nodes)
        {
            if (ReferenceEquals(entry.Node, node))
            {
                entry.IsCommitted = true;
            }
        }
    }

    /// <summary>Removes an open part.</summary>
    /// <param name="node">The part.</param>
    private void RemoveNode(INode node)
    {
        var index = _nodes.FindIndex(entry => ReferenceEquals(entry.Node, node));
        if (index < 0)
        {
            return;
        }

        _nodes.RemoveAt(index);
    }

    /// <summary>Fails when a page or a resource is still open.</summary>
    private void ConfirmCommitted()
    {
        foreach (var entry in _nodes)
        {
            if (!entry.IsCommitted && !IsPartialFlushAllowed(entry.Node))
            {
                throw new XpsPackagingException(XpsMessages.DependentsNotCommitted);
            }
        }
    }

    /// <summary>Counts the parts a flush writes, for the progress report.</summary>
    private struct FlushCounts
    {
        /// <summary>Gets the number of pages written.</summary>
        public int Pages { get; private set; }

        /// <summary>Gets the number of documents written.</summary>
        public int Documents { get; private set; }

        /// <summary>Gets a value indicating whether the sequence was written.</summary>
        public bool IsSequenceCommitted { get; private set; }

        /// <summary>Gets a value indicating whether the package was written.</summary>
        public bool IsPackageCommitted { get; private set; }

        /// <summary>Counts a written part.</summary>
        /// <param name="node">The part.</param>
        public void Count(INode node)
        {
            Pages += node is XpsFixedPageReaderWriter ? 1 : 0;
            Documents += node is XpsFixedDocumentReaderWriter ? 1 : 0;
            IsSequenceCommitted |= node is XpsFixedDocumentSequenceReaderWriter;
            IsPackageCommitted |= node is XpsDocument;
        }
    }

    /// <summary>An open part with its commit state.</summary>
    /// <param name="node">The part.</param>
    private sealed class InterleavingNode(INode node)
    {
        /// <summary>Gets the part.</summary>
        public INode Node { get; } = node;

        /// <summary>Gets or sets a value indicating whether the part has been committed and waits for its turn.</summary>
        public bool IsCommitted { get; set; }

        /// <summary>Gets or sets a value indicating whether the part has been written.</summary>
        public bool IsWritten { get; set; }
    }
}
