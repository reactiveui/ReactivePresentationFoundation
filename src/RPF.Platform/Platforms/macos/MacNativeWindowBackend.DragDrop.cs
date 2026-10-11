// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Takes part in the drag and drop of AppKit.</summary>
internal sealed partial class MacNativeWindowBackend : INativeDragDropBackend
{
    /// <summary>The window that started the drag that runs, or null.</summary>
    private MacWindow? _dragWindow;

    /// <inheritdoc />
    public bool SetDropTarget(ulong handle, INativeDropSink? sink) => _windows.TryGetValue(handle, out var window) && window.SetDropTarget(sink);

    /// <inheritdoc />
    public bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(sink);
        if (!_windows.TryGetValue(handle, out var window) || !window.BeginDrag(records, allowedEffects, sink))
        {
            return false;
        }

        _dragWindow = window;
        return true;
    }

    /// <inheritdoc />
    public void CancelDrag()
    {
        _dragWindow?.CancelDrag();
        _dragWindow = null;
    }
}
