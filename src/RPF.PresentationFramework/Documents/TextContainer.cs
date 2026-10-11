// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace System.Windows.Documents;

/// <summary>Owns pointer identity and snapshots independently of logical parentage.</summary>
internal sealed class TextContainer
{
    /// <summary>Controls opportunistic removal of expired detached positions.</summary>
    private const int AnchorCleanupInterval = 128;

    /// <summary>The document host, when this is an attached document container.</summary>
    private readonly FlowDocument? _document;

    /// <summary>The inline host, when this container belongs to a text block.</summary>
    private readonly TextBlock? _textBlock;

    /// <summary>The dispatching context survives an orphan root's removal.</summary>
    private readonly Threading.Dispatcher? _dispatcher;

    /// <summary>Detached live pointers without extending their lifetime.</summary>
    private readonly List<WeakReference<TextPointer>> _pointers = [];

    /// <summary>The detached root until it is inserted into another container.</summary>
    private TextElement? _root;

    /// <summary>The mutation generation of a detached container.</summary>
    private long _generation;

    /// <summary>Initializes a new instance of the <see cref="TextContainer"/> class for a document.</summary>
    /// <param name="document">The attached host.</param>
    internal TextContainer(FlowDocument document)
    {
        _document = document;
        _dispatcher = document.Dispatcher;
    }

    /// <summary>Initializes a new instance of the <see cref="TextContainer"/> class for a detached root.</summary>
    /// <param name="root">The detached physical root.</param>
    internal TextContainer(TextElement root)
    {
        _root = root;
        _dispatcher = root.Dispatcher;
    }

    /// <summary>Initializes a new instance of the <see cref="TextContainer"/> class for an inline host.</summary>
    /// <param name="textBlock">The host.</param>
    internal TextContainer(TextBlock textBlock)
    {
        _textBlock = textBlock;
        _dispatcher = textBlock.Dispatcher;
    }

    /// <summary>Gets the highlights of the annotations of this container, or null while no annotation highlights text of it.</summary>
    internal MS.Internal.Annotations.Component.AnnotationHighlightLayer? HighlightLayer { get; private set; }

    /// <summary>Gets the actual document host, when present.</summary>
    internal FlowDocument? Document => _document;

    /// <summary>Gets the inline host, when present, without checking dispatcher access.</summary>
    internal TextBlock? TextBlock => _textBlock;

    /// <summary>Gets a generation for range endpoint normalization.</summary>
    internal long Generation => _document?.LayoutGeneration ?? _generation;

    /// <summary>Gets the highlights of the annotations of this container, and creates the layer when there is none.</summary>
    /// <returns>The layer.</returns>
    internal MS.Internal.Annotations.Component.AnnotationHighlightLayer GetOrCreateHighlightLayer() => HighlightLayer ??= new();

    /// <summary>Captures the current connected or detached symbols.</summary>
    /// <returns>The immutable symbol snapshot.</returns>
    internal TextSymbolSnapshot GetSnapshot()
    {
        VerifyAccess();
        return _document?.GetSymbolSnapshot() ?? (_textBlock is { } host
            ? TextSymbolSnapshot.CreateTextBlock(host)
            : TextSymbolSnapshot.CreateDetached(_root));
    }

    /// <summary>Checks the owning dispatcher.</summary>
    internal void VerifyAccess() => _dispatcher?.VerifyAccess();

    /// <summary>Gets one of an element's distinct boundaries in this container.</summary>
    /// <param name="element">The element.</param>
    /// <param name="end">Whether to select the end.</param>
    /// <param name="outside">Whether to select the external edge.</param>
    /// <returns>The live position.</returns>
    internal TextPointer GetElementPointer(TextElement element, bool end, bool outside)
    {
        if (_document is not null)
        {
            return _document.GetElementSymbolPointer(element, end, outside);
        }

        var edges = GetSnapshot().GetElementOffsets(element);
        var start = outside ? edges.ElementStart : edges.ContentStart;
        var finish = outside ? edges.ElementEnd : edges.ContentEnd;
        var offset = end ? finish : start;
        return TextPointer.CreateSymbol(this, offset, outside == end ? LogicalDirection.Backward : LogicalDirection.Forward);
    }

    /// <summary>Tracks a live position in this container.</summary>
    /// <param name="pointer">The position to track.</param>
    internal void RegisterPointer(TextPointer pointer)
    {
        if (_document is not null)
        {
            _document.RegisterPointer(pointer);
            return;
        }

        if (_pointers.Count % AnchorCleanupInterval == 0)
        {
            _ = _pointers.RemoveAll(static reference => !reference.TryGetTarget(out _));
        }

        _pointers.Add(new(pointer));
    }

    /// <summary>Resolves live positions before a later collection mutation can reuse an element identity.</summary>
    internal void SynchronizePointers()
    {
        if (_document is not null)
        {
            // A document that no live position points into has nothing to resolve, so its topology is not built for it.
            if (_document.HasLivePointers)
            {
                _document.SynchronizeTextPointers(GetSnapshot());
            }

            return;
        }

        var snapshot = GetSnapshot();
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.SynchronizeTo(snapshot);
            }
        }
    }

    /// <summary>Records a precise physical run replacement for existing orphan pointers.</summary>
    /// <param name="run">The run being changed.</param>
    /// <param name="before">The old physical text.</param>
    /// <param name="offset">The replacement start.</param>
    /// <param name="removed">The number of removed characters.</param>
    /// <param name="inserted">The number of inserted characters.</param>
    internal void PrepareRunEdit(Run run, string before, int offset, int removed, int inserted)
    {
        var snapshot = _textBlock is { } host
            ? TextSymbolSnapshot.CreateTextBlock(host, run, before)
            : TextSymbolSnapshot.CreateDetached(_root, run, before);
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunEdit(snapshot, run, offset, removed, inserted);
            }
        }
    }

    /// <summary>Retains character identities while a hosted run is divided.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="after">The trailing shell.</param>
    /// <param name="offset">The physical character split boundary.</param>
    internal void PrepareRunSplit(Run run, Run after, int offset)
    {
        var snapshot = GetSnapshot();
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunSplit(snapshot, run, after, offset);
            }
        }
    }

    /// <summary>Retains outer boundaries before a hosted trailing shell is lifted.</summary>
    /// <param name="run">The original run.</param>
    /// <param name="after">The trailing shell.</param>
    internal void PrepareRunSplitEdges(Run run, Run after)
    {
        var snapshot = GetSnapshot();
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareRunSplitEdges(snapshot, run, after);
            }
        }
    }

    /// <summary>Retains the characters enclosed by a hosted run before its inner shell is removed.</summary>
    /// <param name="first">The expanded surviving shell.</param>
    /// <param name="second">The nested shell whose characters survive.</param>
    internal void PrepareHostedRunMerge(Run first, Run second)
    {
        var snapshot = GetSnapshot();
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareHostedRunMerge(snapshot, first, second);
            }
        }
    }

    /// <summary>Retains existing hosted anchors while physical text changes owners.</summary>
    /// <param name="source">The previous character owner.</param>
    /// <param name="target">The independent surviving character owner.</param>
    /// <param name="extracting">Whether the target has no element tags.</param>
    internal void PrepareHostedRunTransfer(Run source, Run target, bool extracting)
    {
        var snapshot = GetSnapshot();
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer))
            {
                pointer.PrepareHostedRunTransfer(snapshot, source, target, extracting);
            }
        }
    }

    /// <summary>Invalidates detached range state after a content mutation.</summary>
    internal void Invalidate() => _generation++;

    /// <summary>Retains private mnemonic pointers at the outer scope during a complete text setter.</summary>
    /// <param name="snapshot">The graph before the private scope is removed.</param>
    /// <param name="mnemonic">The removed private scope.</param>
    /// <param name="outer">The surviving outer run.</param>
    /// <returns>The pointers whose temporary anchors must be released after publication.</returns>
    internal TextPointer[] PrepareAccessTextRunRemoval(TextSymbolSnapshot snapshot, Run mnemonic, Run outer)
    {
        List<TextPointer> captured = [];
        foreach (var reference in _pointers)
        {
            if (reference.TryGetTarget(out var pointer) && pointer.PrepareAccessTextRunRemoval(snapshot, mnemonic, outer))
            {
                captured.Add(pointer);
            }
        }

        return [.. captured];
    }

    /// <summary>Leaves the old orphan container empty when its root moves elsewhere.</summary>
    internal void ReleaseRoot()
    {
        _root = null;
        Invalidate();
    }
}
