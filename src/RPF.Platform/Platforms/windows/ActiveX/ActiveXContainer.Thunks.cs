// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The function tables of the interfaces of <see cref="ActiveXContainer"/>.</summary>
internal sealed unsafe partial class ActiveXContainer
{
    /// <summary>The slot of <c>IParseDisplayName::ParseDisplayName</c>.</summary>
    private const int ParseDisplayNameSlot = 3;

    /// <summary>The slot of <c>IOleContainer::EnumObjects</c>.</summary>
    private const int EnumObjectsSlot = 4;

    /// <summary>The slot of <c>IOleContainer::LockContainer</c>.</summary>
    private const int LockContainerSlot = 5;

    /// <summary>The slot of <c>IOleWindow::ContextSensitiveHelp</c>.</summary>
    private const int ContextHelpSlot = 4;

    /// <summary>The slot of <c>IOleInPlaceUIWindow::GetBorder</c>.</summary>
    private const int GetBorderSlot = 5;

    /// <summary>The slot of <c>IOleInPlaceUIWindow::RequestBorderSpace</c>.</summary>
    private const int RequestBorderSpaceSlot = 6;

    /// <summary>The slot of <c>IOleInPlaceUIWindow::SetBorderSpace</c>.</summary>
    private const int SetBorderSpaceSlot = 7;

    /// <summary>The slot of <c>IOleInPlaceUIWindow::SetActiveObject</c>.</summary>
    private const int SetActiveObjectSlot = 8;

    /// <summary>The slot of <c>IOleInPlaceFrame::InsertMenus</c>.</summary>
    private const int InsertMenusSlot = 9;

    /// <summary>The slot of <c>IOleInPlaceFrame::SetMenu</c>.</summary>
    private const int SetMenuSlot = 10;

    /// <summary>The slot of <c>IOleInPlaceFrame::RemoveMenus</c>.</summary>
    private const int RemoveMenusSlot = 11;

    /// <summary>The slot of <c>IOleInPlaceFrame::SetStatusText</c>.</summary>
    private const int SetStatusTextSlot = 12;

    /// <summary>The slot of <c>IOleInPlaceFrame::EnableModeless</c>.</summary>
    private const int EnableModelessSlot = 13;

    /// <summary>The slot of <c>IOleInPlaceFrame::TranslateAccelerator</c>.</summary>
    private const int TranslateAcceleratorSlot = 14;

    /// <summary>The function table of <c>IOleContainer</c>.</summary>
    private static readonly nint* ContainerTable = BuildContainerTable();

    /// <summary>The function table of <c>IOleInPlaceFrame</c>.</summary>
    private static readonly nint* FrameTable = BuildFrameTable();

    /// <summary>Builds the function table of <c>IOleContainer</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildContainerTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.ContainerSlots);
        table[ParseDisplayNameSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint*, nint*, int>)&ParseDisplayNameThunk;
        table[EnumObjectsSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&EnumObjectsThunk;
        table[LockContainerSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        return table;
    }

    /// <summary>Builds the function table of <c>IOleInPlaceFrame</c>.</summary>
    /// <returns>The table.</returns>
    private static nint* BuildFrameTable()
    {
        var table = ComCallable.NewVtable(ActiveXOle.FrameSlots);
        table[ActiveXOle.WindowGetWindowSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&GetWindowThunk;
        table[ContextHelpSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.Ok1;
        table[GetBorderSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[RequestBorderSpaceSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[SetBorderSpaceSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[SetActiveObjectSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, int>)&ActiveXThunks.Ok2;
        table[InsertMenusSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, int>)&ActiveXThunks.Ok2;
        table[SetMenuSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, nint, int>)&ActiveXThunks.NotImplemented3;
        table[RemoveMenusSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[SetStatusTextSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[EnableModelessSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, int>)&ActiveXThunks.NotImplemented1;
        table[TranslateAcceleratorSlot] = (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint, int>)&ActiveXThunks.False2;
        return table;
    }

    /// <summary>The <c>IParseDisplayName::ParseDisplayName</c> call, which is not supported.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="bindContext">The bind context.</param>
    /// <param name="displayName">The display name.</param>
    /// <param name="eaten">Receives the number of characters parsed.</param>
    /// <param name="moniker">Receives zero.</param>
    /// <returns><c>E_NOTIMPL</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int ParseDisplayNameThunk(nint self, nint bindContext, nint displayName, nint* eaten, nint* moniker)
    {
        if (moniker is not null)
        {
            *moniker = 0;
        }

        return OleConstants.NotImplemented;
    }

    /// <summary>The <c>IOleContainer::EnumObjects</c> call.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="flags">The <c>OLECONTF_</c> flags.</param>
    /// <param name="enumerator">Receives the enumerator.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int EnumObjectsThunk(nint self, uint flags, nint* enumerator)
    {
        try
        {
            return ComCallable.Resolve<ActiveXContainer>(self)?.EnumObjects(flags, enumerator) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }

    /// <summary>The <c>IOleWindow::GetWindow</c> call of the frame.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="window">Receives the frame window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
    private static int GetWindowThunk(nint self, nint* window)
    {
        try
        {
            return ComCallable.Resolve<ActiveXContainer>(self)?.GetWindow(window) ?? OleConstants.InvalidPointer;
        }
        catch (Exception error) when (ComCallable.Swallow(error))
        {
            return OleConstants.Unexpected;
        }
    }
}
