// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>IDropTarget</c> for a window, callable from native code: it feeds the drags of the operating system to the window's drop sink.</summary>
internal sealed unsafe class WindowsDropTarget : IComTarget, IDisposable
{
    /// <summary>The function table shared by every drop target.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>The window handle.</summary>
    private readonly nint _window;

    /// <summary>Receives the drag events.</summary>
    private readonly INativeDropSink _sink;

    /// <summary>The operating system services.</summary>
    private readonly IOleServices _services;

    /// <summary>The shell's drag helper that draws the drag image over the window, or null when there is none.</summary>
    private readonly IShellDragHelper? _helper;

    /// <summary>The data of the drag that is over the window.</summary>
    private OleDropData? _data;

    /// <summary>The object that native code calls through, created when it is first needed.</summary>
    private ComCallable? _callable;

    /// <summary>Initializes a new instance of the <see cref="WindowsDropTarget"/> class.</summary>
    /// <param name="window">The window handle.</param>
    /// <param name="sink">Receives the drag events.</param>
    /// <param name="services">The operating system services.</param>
    /// <param name="helper">The shell's drag helper, which the target disposes, or null.</param>
    internal WindowsDropTarget(nint window, INativeDropSink sink, IOleServices services, IShellDragHelper? helper = null)
    {
        _window = window;
        _sink = sink;
        _services = services;
        _helper = helper;
    }

    /// <summary>Gets the object that native code calls through; the first caller owns its first reference.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == OleConstants.IDropTarget;

    /// <summary>Releases the data of the drag that is over the window.</summary>
    public void Dispose()
    {
        EndData();
        _helper?.Dispose();
    }

    /// <summary>A drag enters the window.</summary>
    /// <param name="dataObject">The system's <c>IDataObject</c>.</param>
    /// <param name="keyState">The <c>MK_</c> key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The allowed effects on entry; receives the effect that the window applies.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int DragEnter(nint dataObject, uint keyState, PointL point, uint* effect)
    {
        if (dataObject == 0 || effect is null)
        {
            return OleConstants.InvalidPointer;
        }

        EndData();
        _data = new(dataObject, _services);
        SetKeyStates(keyState);
        *effect = OleDragMapping.ToNative(_sink.DragEnter(_data, ToWindow(point), OleDragMapping.FromNative(*effect)));
        _helper?.TargetEnter(_window, dataObject, point, *effect);
        return OleConstants.Ok;
    }

    /// <summary>The drag moves over the window.</summary>
    /// <param name="keyState">The <c>MK_</c> key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The allowed effects; receives the effect that the window applies.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int DragOver(uint keyState, PointL point, uint* effect)
    {
        if (effect is null)
        {
            return OleConstants.InvalidPointer;
        }

        SetKeyStates(keyState);
        *effect = OleDragMapping.ToNative(_sink.DragOver(ToWindow(point), OleDragMapping.FromNative(*effect)));
        _helper?.TargetOver(point, *effect);
        return OleConstants.Ok;
    }

    /// <summary>The drag leaves the window.</summary>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int DragLeave()
    {
        try
        {
            _sink.DragLeave();
        }
        finally
        {
            EndData();
            _helper?.TargetLeave();
        }

        return OleConstants.Ok;
    }

    /// <summary>The data is dropped on the window.</summary>
    /// <param name="dataObject">The system's <c>IDataObject</c>.</param>
    /// <param name="keyState">The <c>MK_</c> key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The allowed effects; receives the effect that the window applied.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int Drop(nint dataObject, uint keyState, PointL point, uint* effect)
    {
        if (effect is null)
        {
            return OleConstants.InvalidPointer;
        }

        try
        {
            SetKeyStates(keyState);
            *effect = OleDragMapping.ToNative(_sink.Drop(ToWindow(point), OleDragMapping.FromNative(*effect)));
            _helper?.TargetDrop(dataObject, point, *effect);
        }
        finally
        {
            EndData();
        }

        return OleConstants.Ok;
    }

    /// <summary>Builds the function table of <c>IDropTarget</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(ComClient.DropTargetSlots);
        table[ComClient.TargetEnterSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, uint, PointL, uint*, int>)&DragEnterThunk;
        table[ComClient.TargetOverSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, PointL, uint*, int>)&DragOverThunk;
        table[ComClient.TargetLeaveSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&DragLeaveThunk;
        table[ComClient.TargetDropSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, uint, PointL, uint*, int>)&DropThunk;
        return table;
    }

    /// <summary>The <c>IDropTarget::DragEnter</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="dataObject">The data object.</param>
    /// <param name="keyState">The key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The effects.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DragEnterThunk(nint self, nint dataObject, uint keyState, PointL point, uint* effect)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropTarget>(self)?.DragEnter(dataObject, keyState, point, effect) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDropTarget::DragOver</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="keyState">The key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The effects.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DragOverThunk(nint self, uint keyState, PointL point, uint* effect)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropTarget>(self)?.DragOver(keyState, point, effect) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDropTarget::DragLeave</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DragLeaveThunk(nint self)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropTarget>(self)?.DragLeave() ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IDropTarget::Drop</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="dataObject">The data object.</param>
    /// <param name="keyState">The key state.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The effects.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DropThunk(nint self, nint dataObject, uint keyState, PointL point, uint* effect)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropTarget>(self)?.Drop(dataObject, keyState, point, effect) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>Ends the tracking of the data of the drag.</summary>
    private void EndData()
    {
        var data = _data;
        _data = null;
        data?.Dispose();
        (_sink as INativeDropKeyStates)?.SetNativeKeyStates(null);
    }

    /// <summary>Hands the key state of the call to a sink that wants it.</summary>
    /// <param name="keyState">The <c>MK_</c> key state.</param>
    private void SetKeyStates(uint keyState)
    {
        (_sink as INativeDropKeyStates)?.SetNativeKeyStates(OleDragMapping.ToKeyStates(keyState));
    }

    /// <summary>Converts a screen point to the window's device pixels.</summary>
    /// <param name="point">The screen point.</param>
    /// <returns>The point in the client area.</returns>
    private Point ToWindow(PointL point)
    {
        var client = _services.ScreenToClient(_window, point);
        return new(client.X, client.Y);
    }
}
