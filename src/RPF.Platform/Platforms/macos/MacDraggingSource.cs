// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>The <c>NSDraggingSource</c> of a drag that starts in a window: it tells AppKit which operations the source allows and reports the progress and the end of the drag.</summary>
[Register("RpfDraggingSource")]
internal sealed class MacDraggingSource : NSObject, INSDraggingSource
{
    /// <summary>The operations the source allows, as <c>NSDragOperation</c>.</summary>
    private readonly ulong _mask;

    /// <summary>The effects the source allows, which the source reports while the drag runs because AppKit does not tell the source what the destination would do.</summary>
    private readonly DragDropEffects _allowed;

    /// <summary>The progress of the drag, which raises the query-continue and give-feedback events.</summary>
    private readonly INativeDragSourceSink _sink;

    /// <summary>The action that runs when the drag has ended.</summary>
    private readonly Action _ended;

    /// <summary>Whether the framework cancelled the drag.</summary>
    private bool _cancelled;

    /// <summary>Initializes a new instance of the <see cref="MacDraggingSource"/> class.</summary>
    /// <param name="allowed">The effects the source allows.</param>
    /// <param name="sink">Receives the progress of the drag.</param>
    /// <param name="ended">The action that runs when the drag has ended.</param>
    internal MacDraggingSource(DragDropEffects allowed, INativeDragSourceSink sink, Action ended)
    {
        _allowed = allowed;
        _mask = MacDragOperations.ToMask(allowed);
        _sink = sink;
        _ended = ended;
    }

    /// <summary>Cancels the drag: AppKit has no call that stops a drag session, so the source offers no operation from now on and the destinations refuse the drop.</summary>
    internal void Cancel() => _cancelled = true;

    /// <summary>Handles <c>draggingSession:sourceOperationMaskForDraggingContext:</c>.</summary>
    /// <param name="session">The session.</param>
    /// <param name="context">Whether the drag is over this application or outside it.</param>
    /// <returns>The operations the source allows; none once the drag was cancelled.</returns>
    [Export("draggingSession:sourceOperationMaskForDraggingContext:")]
    internal NSDragOperation SourceOperationMask(NSDraggingSession session, NSDraggingContext context) =>
        _cancelled ? NSDragOperation.None : (NSDragOperation)_mask;

    /// <summary>Handles <c>draggingSession:movedToPoint:</c>, which is where the framework asks whether the drag continues and gives its feedback.</summary>
    /// <param name="session">The session.</param>
    /// <param name="screenPoint">The position of the drag in screen coordinates.</param>
    [Export("draggingSession:movedToPoint:")]
    internal void MovedTo(NSDraggingSession session, CGPoint screenPoint)
    {
        if (_cancelled)
        {
            return;
        }

        _sink.EffectChanged(_allowed);
    }

    /// <summary>Handles <c>draggingSession:endedAtPoint:operation:</c>.</summary>
    /// <param name="session">The session.</param>
    /// <param name="screenPoint">The position where the drag ended in screen coordinates.</param>
    /// <param name="operation">The operation the destination performed, or none when the drag was cancelled or refused.</param>
    [Export("draggingSession:endedAtPoint:operation:")]
    internal void Ended(NSDraggingSession session, CGPoint screenPoint, NSDragOperation operation)
    {
        _ended();
        if (_cancelled || operation == NSDragOperation.None)
        {
            _sink.Cancelled();
            return;
        }

        _sink.Completed(MacDragOperations.ToEffect((ulong)operation));
    }
}
