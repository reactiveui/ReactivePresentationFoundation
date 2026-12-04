// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;

namespace RPF.Platform.MacOS;

/// <summary>Receives the drags of the system on the content view and starts the drags of the window.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The source of the drag that runs, or null.</summary>
    private MacDraggingSource? _dragSource;

    /// <summary>Whether a drag session of the window runs.</summary>
    private bool _dragging;

    /// <summary>Lets the system send drags to the window, or stops it.</summary>
    /// <param name="sink">Receives the drags, or null to stop receiving them.</param>
    /// <returns>Whether the window can receive drags.</returns>
    internal bool SetDropTarget(INativeDropSink? sink)
    {
        if (_view is not { } view)
        {
            return false;
        }

        if (sink is null)
        {
            view.UnregisterDraggedTypes();
            view.DropTarget = null;
            return true;
        }

        view.DropTarget = new(sink);
        view.RegisterForDraggedTypes([.. MacDragFormats.RegisteredTypes]);
        return true;
    }

    /// <summary>Starts a drag session that follows the pointer press in progress.</summary>
    /// <param name="records">The dragged data as names of data formats and bytes.</param>
    /// <param name="allowedEffects">The effects the source allows.</param>
    /// <param name="sink">Receives the progress of the drag.</param>
    /// <returns>Whether AppKit started the session.</returns>
    internal bool BeginDrag(List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink)
    {
        _ = DragImageRecord.Extract(records);
        if (_view is not { } view || _dragging || _lastPress is not { } press || !LeftButtonDown || MacDragOperations.ToMask(allowedEffects) == 0)
        {
            return false;
        }

        var items = MacDragItems.Create(MacDragPlan.Build(records), view.ConvertPointFromView(press.LocationInWindow, null));
        _dragSource?.Dispose();
        _dragSource = new(allowedEffects, sink, OnDragEnded);
        _dragging = true;
        _ = view.BeginDraggingSession(items, press, _dragSource);
        return true;
    }

    /// <summary>Cancels the drag that runs.</summary>
    internal void CancelDrag() => _dragSource?.Cancel();

    /// <summary>Tells whether an event is a pointer event that AppKit takes for the drag that runs, so the content does not see it.</summary>
    /// <param name="nativeEvent">The event.</param>
    /// <returns>Whether a drag runs and the event is a mouse event.</returns>
    private bool IsDraggedPointerEvent(NSEvent nativeEvent) =>
        _dragging && nativeEvent.Type is NSEventType.LeftMouseDown or NSEventType.LeftMouseUp or NSEventType.LeftMouseDragged
            or NSEventType.MouseMoved or NSEventType.RightMouseDown or NSEventType.RightMouseUp or NSEventType.OtherMouseDown or NSEventType.OtherMouseUp;

    /// <summary>Forgets the drag that ended, and the button that started it.</summary>
    private void OnDragEnded()
    {
        _dragging = false;
        LeftButtonDown = false;
    }
}
