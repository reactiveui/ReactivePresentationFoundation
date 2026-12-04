// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function tables of the interfaces of <see cref="ActiveXSite"/>.</summary>
internal sealed unsafe partial class ActiveXSite
{
    /// <summary>The slot of <c>IOleClientSite::GetContainer</c>.</summary>
    private const int ClientGetContainerSlot = 5;

    /// <summary>The slot of <c>IOleClientSite::ShowObject</c>.</summary>
    private const int ClientShowObjectSlot = 6;

    /// <summary>The slot of <c>IOleClientSite::OnShowWindow</c>.</summary>
    private const int ClientOnShowWindowSlot = 7;

    /// <summary>The slot of <c>IOleClientSite::SaveObject</c>.</summary>
    private const int ClientSaveObjectSlot = 3;

    /// <summary>The slot of <c>IOleClientSite::GetMoniker</c>.</summary>
    private const int ClientGetMonikerSlot = 4;

    /// <summary>The slot of <c>IOleClientSite::RequestNewObjectLayout</c>.</summary>
    private const int ClientRequestLayoutSlot = 8;

    /// <summary>The slot of <c>IOleWindow::ContextSensitiveHelp</c>.</summary>
    private const int WindowContextHelpSlot = 4;

    /// <summary>The slot of <c>IOleInPlaceSite::CanInPlaceActivate</c>.</summary>
    private const int InPlaceCanActivateSlot = 5;

    /// <summary>The slot of <c>IOleInPlaceSite::OnInPlaceActivate</c>.</summary>
    private const int InPlaceOnActivateSlot = 6;

    /// <summary>The slot of <c>IOleInPlaceSite::OnUIActivate</c>.</summary>
    private const int InPlaceOnUIActivateSlot = 7;

    /// <summary>The slot of <c>IOleInPlaceSite::GetWindowContext</c>.</summary>
    private const int InPlaceGetWindowContextSlot = 8;

    /// <summary>The slot of <c>IOleInPlaceSite::Scroll</c>.</summary>
    private const int InPlaceScrollSlot = 9;

    /// <summary>The slot of <c>IOleInPlaceSite::OnUIDeactivate</c>.</summary>
    private const int InPlaceOnUIDeactivateSlot = 10;

    /// <summary>The slot of <c>IOleInPlaceSite::OnInPlaceDeactivate</c>.</summary>
    private const int InPlaceOnDeactivateSlot = 11;

    /// <summary>The slot of <c>IOleInPlaceSite::DiscardUndoState</c>.</summary>
    private const int InPlaceDiscardUndoSlot = 12;

    /// <summary>The slot of <c>IOleInPlaceSite::DeactivateAndUndo</c>.</summary>
    private const int InPlaceDeactivateAndUndoSlot = 13;

    /// <summary>The slot of <c>IOleInPlaceSite::OnPosRectChange</c>.</summary>
    private const int InPlaceOnPosRectChangeSlot = 14;

    /// <summary>The slot of <c>IOleControlSite::OnControlInfoChanged</c>.</summary>
    private const int ControlInfoChangedSlot = 3;

    /// <summary>The slot of <c>IOleControlSite::LockInPlaceActive</c>.</summary>
    private const int ControlLockSlot = 4;

    /// <summary>The slot of <c>IOleControlSite::GetExtendedControl</c>.</summary>
    private const int ControlGetExtendedSlot = 5;

    /// <summary>The slot of <c>IOleControlSite::TransformCoords</c>.</summary>
    private const int ControlTransformSlot = 6;

    /// <summary>The slot of <c>IOleControlSite::TranslateAccelerator</c>.</summary>
    private const int ControlTranslateSlot = 7;

    /// <summary>The slot of <c>IOleControlSite::OnFocus</c>.</summary>
    private const int ControlOnFocusSlot = 8;

    /// <summary>The slot of <c>IOleControlSite::ShowPropertyFrame</c>.</summary>
    private const int ControlShowFrameSlot = 9;

    /// <summary>The slot of <c>IPropertyNotifySink::OnChanged</c>.</summary>
    private const int SinkOnChangedSlot = 3;

    /// <summary>The slot of <c>IPropertyNotifySink::OnRequestEdit</c>.</summary>
    private const int SinkOnRequestEditSlot = 4;

    /// <summary>The function table of <c>IOleClientSite</c>.</summary>
    private static readonly nint* ClientSiteTable = BuildClientSiteTable();

    /// <summary>The function table of <c>IOleInPlaceSite</c>.</summary>
    private static readonly nint* InPlaceSiteTable = BuildInPlaceSiteTable();

    /// <summary>The function table of <c>IOleControlSite</c>.</summary>
    private static readonly nint* ControlSiteTable = BuildControlSiteTable();

    /// <summary>The function table of <c>IPropertyNotifySink</c>.</summary>
    private static readonly nint* NotifySinkTable = BuildNotifySinkTable();

    /// <summary>Builds the function table of <c>IOleClientSite</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildClientSiteTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.ClientSiteSlots);
        table[ClientSaveObjectSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        table[ClientGetMonikerSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint, int>)&ActiveXThunks.NotImplemented3;
        table[ClientGetContainerSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetContainerThunk;
        table[ClientShowObjectSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ShowObjectThunk;
        table[ClientOnShowWindowSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.Ok1;
        table[ClientRequestLayoutSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        return table;
    }

    /// <summary>Builds the function table of <c>IOleInPlaceSite</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildInPlaceSiteTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.InPlaceSiteSlots);
        table[ActiveXOle.WindowGetWindowSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindowThunk;
        table[WindowContextHelpSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[InPlaceCanActivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.Ok0;
        table[InPlaceOnActivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&OnInPlaceActivateThunk;
        table[InPlaceOnUIActivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&OnUIActivateThunk;
        table[InPlaceGetWindowContextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, nint*, NativeRect*, NativeRect*, OleInPlaceFrameInfo*, int>)&GetWindowContextThunk;
        table[InPlaceScrollSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, long, int>)&ActiveXThunks.ScrollThunk;
        table[InPlaceOnUIDeactivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&OnUIDeactivateThunk;
        table[InPlaceOnDeactivateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&OnInPlaceDeactivateThunk;
        table[InPlaceDiscardUndoSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.Ok0;
        table[InPlaceDeactivateAndUndoSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&DeactivateAndUndoThunk;
        table[InPlaceOnPosRectChangeSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, NativeRect*, int>)&OnPosRectChangeThunk;
        return table;
    }

    /// <summary>Builds the function table of <c>IOleControlSite</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildControlSiteTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.ControlSiteSlots);
        table[ControlInfoChangedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.Ok0;
        table[ControlLockSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[ControlGetExtendedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetExtendedControlThunk;
        table[ControlTransformSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, PointL*, PointF*, uint, int>)&TransformCoordsThunk;
        table[ControlTranslateSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, int>)&ActiveXThunks.False2;
        table[ControlOnFocusSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.Ok1;
        table[ControlShowFrameSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, int>)&ActiveXThunks.NotImplemented0;
        return table;
    }

    /// <summary>Builds the function table of <c>IPropertyNotifySink</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildNotifySinkTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.NotifySinkSlots);
        table[SinkOnChangedSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.Ok1;
        table[SinkOnRequestEditSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.Ok1;
        return table;
    }

    /// <summary>The <c>IOleClientSite::GetContainer</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="container">Receives the container.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetContainerThunk(nint self, nint* container)
    {
        try
        {
            return ComCallable.Resolve<ActiveXSite>(self)?.GetContainer(container) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IOleClientSite::ShowObject</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ShowObjectThunk(nint self) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.ShowObject());

    /// <summary>The <c>IOleWindow::GetWindow</c> call of the in-place site.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="window">Receives the parent window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetWindowThunk(nint self, nint* window)
    {
        try
        {
            return ComCallable.Resolve<ActiveXSite>(self)?.GetWindow(window) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IOleInPlaceSite::OnInPlaceActivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnInPlaceActivateThunk(nint self) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.OnInPlaceActivate());

    /// <summary>The <c>IOleInPlaceSite::OnUIActivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnUIActivateThunk(nint self) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.OnUIActivate());

    /// <summary>The <c>IOleInPlaceSite::GetWindowContext</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="frame">Receives the frame.</param>
    /// <param name="document">Receives the document window, which is none.</param>
    /// <param name="position">Receives the position of the control.</param>
    /// <param name="clip">Receives the clip rectangle.</param>
    /// <param name="frameInfo">Receives the frame information.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetWindowContextThunk(nint self, nint* frame, nint* document, NativeRect* position, NativeRect* clip, OleInPlaceFrameInfo* frameInfo)
    {
        try
        {
            return ComCallable.Resolve<ActiveXSite>(self)?.GetWindowContext(frame, document, position, clip, frameInfo) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IOleInPlaceSite::OnUIDeactivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="undoable">Whether the deactivation can be undone.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnUIDeactivateThunk(nint self, nint undoable) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.OnUIDeactivate());

    /// <summary>The <c>IOleInPlaceSite::OnInPlaceDeactivate</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnInPlaceDeactivateThunk(nint self) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.OnInPlaceDeactivate());

    /// <summary>The <c>IOleInPlaceSite::DeactivateAndUndo</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int DeactivateAndUndoThunk(nint self) => ActiveXThunks.Run<ActiveXSite>(self, static site => site.DeactivateAndUndo());

    /// <summary>The <c>IOleInPlaceSite::OnPosRectChange</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="position">The new position.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int OnPosRectChangeThunk(nint self, NativeRect* position)
    {
        try
        {
            return ComCallable.Resolve<ActiveXSite>(self)?.OnPosRectChange(position) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IOleControlSite::GetExtendedControl</c> call, which answers that there is no extended control.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="dispatch">Receives zero.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetExtendedControlThunk(nint self, nint* dispatch)
    {
        if (dispatch is not null)
        {
            *dispatch = 0;
        }

        return OleConstants.NotImplemented;
    }

    /// <summary>The <c>IOleControlSite::TransformCoords</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="himetric">The point in HIMETRIC units.</param>
    /// <param name="container">The point in pixels.</param>
    /// <param name="flags">The direction and the kind of the point.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int TransformCoordsThunk(nint self, PointL* himetric, PointF* container, uint flags)
    {
        try
        {
            return ComCallable.Resolve<ActiveXSite>(self)?.TransformCoords(himetric, container, flags) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }
}
