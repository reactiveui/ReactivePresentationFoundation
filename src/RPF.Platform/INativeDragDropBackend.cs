// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Takes part in the drag and drop of the operating system. A backend that does not implement it runs drags inside the process.</summary>
internal interface INativeDragDropBackend
{
    /// <summary>Makes a window receive the drags of the operating system.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <param name="sink">Receives the drag events of the window, or null to stop receiving them.</param>
    /// <returns><see langword="true"/> when the window can receive drags.</returns>
    bool SetDropTarget(ulong handle, INativeDropSink? sink);

    /// <summary>Starts a drag from a window.</summary>
    /// <param name="handle">The native window handle.</param>
    /// <param name="records">The dragged data, as names of data formats and bytes.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <param name="sink">Receives the progress of the drag.</param>
    /// <returns><see langword="true"/> when the operating system started the drag.</returns>
    bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink);

    /// <summary>Cancels the drag that was started from a window.</summary>
    void CancelDrag();
}
