// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>An <c>IDropSource</c> for a drag that starts in a window, callable from native code; it answers like WPF's <c>OleDragSource</c>.</summary>
internal sealed unsafe class WindowsDropSource : IComTarget
{
    /// <summary>The function table shared by every drop source.</summary>
    private static readonly nint* Vtable = BuildVtable();

    /// <summary>Receives the progress of the drag.</summary>
    private readonly INativeDragSourceSink _sink;

    /// <summary>The object that native code calls through, created when it is first needed.</summary>
    private ComCallable? _callable;

    /// <summary>Initializes a new instance of the <see cref="WindowsDropSource"/> class.</summary>
    /// <param name="sink">Receives the progress of the drag.</param>
    internal WindowsDropSource(INativeDragSourceSink sink)
    {
        _sink = sink;
    }

    /// <summary>Gets the object that native code calls through; the first caller owns its first reference.</summary>
    internal ComCallable Callable => _callable ??= new(this, Vtable);

    /// <summary>Gets whether the framework asked to cancel the drag.</summary>
    internal bool CancelRequested { get; private set; }

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == OleConstants.IDropSource;

    /// <summary>Makes the next <c>QueryContinueDrag</c> cancel the drag.</summary>
    internal void RequestCancel() => CancelRequested = true;

    /// <summary>Asks whether the drag goes on.</summary>
    /// <param name="escapePressed">Whether Escape is held down.</param>
    /// <param name="keyState">The <c>MK_</c> key state.</param>
    /// <returns><c>S_OK</c> to continue, <c>DRAGDROP_S_DROP</c> to drop, <c>DRAGDROP_S_CANCEL</c> to cancel.</returns>
    internal int QueryContinueDrag(bool escapePressed, uint keyState)
    {
        if (CancelRequested)
        {
            return OleConstants.DragDropCancel;
        }

        var keys = OleDragMapping.ToKeyStates(keyState);
        if (_sink is INativeDragSourceCallbacks callbacks)
        {
            return OleDragMapping.ToResult(callbacks.QueryContinueDrag(escapePressed, keys));
        }

        if (escapePressed)
        {
            return OleConstants.DragDropCancel;
        }

        return (keys & DragDropKeyStates.LeftMouseButton) == 0 ? OleConstants.DragDropDrop : OleConstants.Ok;
    }

    /// <summary>Shows feedback for the effect of the drag.</summary>
    /// <param name="effect">The <c>DROPEFFECT_</c> flags the target would apply.</param>
    /// <returns><c>DRAGDROP_S_USEDEFAULTCURSORS</c> when the system shows the standard cursors, otherwise <c>S_OK</c>.</returns>
    internal int GiveFeedback(uint effect)
    {
        var effects = OleDragMapping.FromNative(effect);
        if (_sink is not INativeDragSourceCallbacks callbacks)
        {
            _sink.EffectChanged(effects);
            return OleConstants.DragDropUseDefaultCursors;
        }

        return callbacks.GiveFeedback(effects) ? OleConstants.DragDropUseDefaultCursors : OleConstants.Ok;
    }

    /// <summary>Builds the function table of <c>IDropSource</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildVtable()
    {
        var table = ComCallable.NewVtable(ComClient.DropSourceSlots);
        table[ComClient.SourceQuerySlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int, uint, int>)&QueryContinueDragThunk;
        table[ComClient.SourceFeedbackSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, int>)&GiveFeedbackThunk;
        return table;
    }

    /// <summary>The <c>IDropSource::QueryContinueDrag</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="escapePressed">Nonzero when Escape is held down.</param>
    /// <param name="keyState">The key state.</param>
    /// <returns>The <c>HRESULT</c>; a drag that cannot ask is cancelled.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int QueryContinueDragThunk(nint self, int escapePressed, uint keyState)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropSource>(self)?.QueryContinueDrag(escapePressed != 0, keyState) ?? OleConstants.DragDropCancel;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.DragDropCancel;
        }
    }

    /// <summary>The <c>IDropSource::GiveFeedback</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="effect">The effect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GiveFeedbackThunk(nint self, uint effect)
    {
        try
        {
            return ComCallable.Resolve<WindowsDropSource>(self)?.GiveFeedback(effect) ?? OleConstants.DragDropUseDefaultCursors;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.DragDropUseDefaultCursors;
        }
    }
}
