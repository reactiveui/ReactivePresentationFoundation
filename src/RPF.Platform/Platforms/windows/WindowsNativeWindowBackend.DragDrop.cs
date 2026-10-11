// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Takes part in the OLE drag and drop of Windows: drop targets for windows and the drag source loop.</summary>
internal sealed unsafe partial class WindowsNativeWindowBackend
{
    /// <summary>The drop targets that are registered with OLE, by window handle.</summary>
    private readonly Dictionary<ulong, (nint Window, WindowsDropTarget Target)> _dropTargets = [];

    /// <summary>The drop source of the drag that is running, or null.</summary>
    private WindowsDropSource? _activeDrag;

    /// <summary>Whether this backend initialized OLE on the thread that runs the windows.</summary>
    private bool _oleInitialized;

    /// <inheritdoc/>
    public bool SetDropTarget(ulong handle, INativeDropSink? sink)
    {
        RevokeDropTarget(handle);
        if (sink is null)
        {
            return true;
        }

        if (!_windows.TryGetValue(handle, out var window) || !window.IsOpen || window.Handle == 0 || !EnsureOle())
        {
            return false;
        }

        WindowsDropTarget target = new(window.Handle, sink, Win32OleServices.Instance, Win32ShellDragHelper.CreateForTarget());
        if (OleConstants.Failed(UnsafeNativeMethods.RegisterDragDrop(window.Handle, target.Callable.Pointer)))
        {
            _ = target.Callable.Release();
            return false;
        }

        _dropTargets[handle] = (window.Handle, target);
        return true;
    }

    /// <inheritdoc/>
    public bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink) =>
        BeginDrag(handle, records, [], allowedEffects, sink);

    /// <inheritdoc/>
    public bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, Dictionary<string, Func<byte[]>> renderers, DragDropEffects allowedEffects, INativeDragSourceSink sink)
    {
        if (_activeDrag is not null || !_windows.TryGetValue(handle, out var window) || !window.IsOpen || !EnsureOle())
        {
            return false;
        }

        var image = DragImageRecord.Extract(records);
        ManagedDataObject data = new(records, Win32OleServices.Instance, renderers);
        WindowsDropSource source = new(sink);
        _activeDrag = source;
        using var helper = CreateSourceHelper(image, data);
        uint effect = 0;
        int result;
        try
        {
            result = UnsafeNativeMethods.DoDragDrop(data.Callable.Pointer, source.Callable.Pointer, OleDragMapping.ToNative(allowedEffects), &effect);
        }
        finally
        {
            _activeDrag = null;
            _ = source.Callable.Release();
            _ = data.Callable.Release();
        }

        return OleDragMapping.Report(result, effect, sink);
    }

    /// <inheritdoc/>
    public void CancelDrag() => _activeDrag?.RequestCancel();

    /// <summary>Gives the shell the drag image, so Explorer shows it next to the pointer.</summary>
    /// <param name="image">The drag image, or null.</param>
    /// <param name="data">The data object of the drag, in which the shell stores its private formats.</param>
    /// <returns>The shell's helper, which the caller disposes, or null when there is no image or no helper.</returns>
    private static Win32ShellDragHelper? CreateSourceHelper(DragImageRecord? image, ManagedDataObject data)
    {
        if (image is not { } drawn)
        {
            return null;
        }

        var helper = Win32ShellDragHelper.CreateForSource();
        data.MarkInDragLoop();
        _ = helper?.InitializeSource(drawn, data.Callable.Pointer);
        return helper;
    }

    /// <summary>Stops OLE from sending drags to a window.</summary>
    /// <param name="handle">The native window handle.</param>
    private void RevokeDropTarget(ulong handle)
    {
        if (!_dropTargets.Remove(handle, out var registered))
        {
            return;
        }

        _ = UnsafeNativeMethods.RevokeDragDrop(registered.Window);
        registered.Target.Dispose();
        _ = registered.Target.Callable.Release();
    }

    /// <summary>Stops OLE from sending drags to every window and closes OLE when this backend opened it.</summary>
    private void ShutDownDragDrop()
    {
        foreach (var handle in new List<ulong>(_dropTargets.Keys))
        {
            RevokeDropTarget(handle);
        }

        if (!_oleInitialized)
        {
            return;
        }

        _oleInitialized = false;
        UnsafeNativeMethods.OleUninitialize();
    }

    /// <summary>Makes sure OLE is initialized as a single-threaded apartment on the calling thread, which a drop target and a drag source need.</summary>
    /// <returns><see langword="false"/> when the thread already runs in a multi-threaded apartment.</returns>
    private bool EnsureOle()
    {
        if (_oleInitialized)
        {
            return true;
        }

        var result = UnsafeNativeMethods.OleInitialize(0);
        if (OleConstants.Failed(result))
        {
            return false;
        }

        _oleInitialized = true;
        return true;
    }
}
