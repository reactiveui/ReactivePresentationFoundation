// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Calls the methods of the interfaces of a site through their function tables, as a native control does, and returns what they wrote.</summary>
internal static unsafe class ActiveXCalls
{
    /// <summary>Calls a method that takes no arguments.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int slot) => ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, slot))(self);

    /// <summary>Calls a method that takes one integer argument.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot of the method.</param>
    /// <param name="argument">The argument.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Call(nint self, int slot, uint argument) => ((delegate* unmanaged[Stdcall]<nint, uint, int>)Slot(self, slot))(self, argument);

    /// <summary>Calls a method that takes one pointer argument and passes a null pointer.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int CallWithNull(nint self, int slot) => ((delegate* unmanaged[Stdcall]<nint, void*, int>)Slot(self, slot))(self, null);

    /// <summary>Calls a method that takes one pointer to a pointer and returns what it wrote.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot of the method.</param>
    /// <returns>The <c>HRESULT</c> and the pointer the method wrote.</returns>
    internal static (int Result, nint Value) CallForPointer(nint self, int slot)
    {
        nint value = 0;
        var result = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(self, slot))(self, &value);
        return (result, value);
    }

    /// <summary>Calls <c>IOleInPlaceSite::GetWindowContext</c>.</summary>
    /// <param name="self">The in-place site.</param>
    /// <param name="withInfo">Whether to pass a frame information structure.</param>
    /// <param name="expectedFrame">The frame that the site is expected to hand out.</param>
    /// <returns>What the call wrote; the frame it handed out is released.</returns>
    internal static WindowContext GetWindowContext(nint self, bool withInfo, nint expectedFrame)
    {
        nint* handles = stackalloc nint[2];
        handles[0] = 0;
        handles[1] = -1;
        NativeRect position = default;
        NativeRect clip = default;
        OleInPlaceFrameInfo info = default;
        var call = (delegate* unmanaged[Stdcall]<nint, nint*, nint*, NativeRect*, NativeRect*, OleInPlaceFrameInfo*, int>)Slot(self, ActiveXSiteSlots.GetWindowContext);
        var result = call(self, &handles[0], &handles[1], &position, &clip, withInfo ? &info : null);
        var frameIsExpected = handles[0] == expectedFrame;
        if (handles[0] != 0)
        {
            _ = ComClient.Release(handles[0]);
        }

        return new(result, frameIsExpected, handles[1] == 0, position, clip, info);
    }

    /// <summary>Calls <c>IOleInPlaceSite::OnPosRectChange</c>.</summary>
    /// <param name="self">The in-place site.</param>
    /// <param name="position">The position the control asks for.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int OnPosRectChange(nint self, NativeRect position) =>
        ((delegate* unmanaged[Stdcall]<nint, NativeRect*, int>)Slot(self, ActiveXSiteSlots.OnPosRectChange))(self, &position);

    /// <summary>Calls <c>IOleControlSite::TransformCoords</c>.</summary>
    /// <param name="self">The control site.</param>
    /// <param name="himetric">The point in HIMETRIC units.</param>
    /// <param name="container">The point in pixels.</param>
    /// <param name="flags">The flags.</param>
    /// <returns>The <c>HRESULT</c> and the two points after the call.</returns>
    internal static (int Result, PointL Himetric, PointF Container) TransformCoords(nint self, PointL himetric, PointF container, uint flags)
    {
        var result = ((delegate* unmanaged[Stdcall]<nint, PointL*, PointF*, uint, int>)Slot(self, ActiveXSiteSlots.TransformCoords))(self, &himetric, &container, flags);
        return (result, himetric, container);
    }

    /// <summary>Calls <c>IOleContainer::EnumObjects</c>.</summary>
    /// <param name="self">The container.</param>
    /// <param name="flags">The <c>OLECONTF_</c> flags.</param>
    /// <returns>The <c>HRESULT</c> and the enumerator.</returns>
    internal static (int Result, nint Enumerator) EnumObjects(nint self, uint flags)
    {
        nint enumerator = 0;
        var result = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Slot(self, ActiveXSiteSlots.EnumObjects))(self, flags, &enumerator);
        return (result, enumerator);
    }

    /// <summary>Calls <c>IOleContainer::EnumObjects</c> with a null result pointer.</summary>
    /// <param name="self">The container.</param>
    /// <param name="flags">The <c>OLECONTF_</c> flags.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int EnumObjectsWithNull(nint self, uint flags) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Slot(self, ActiveXSiteSlots.EnumObjects))(self, flags, null);

    /// <summary>Calls <c>IEnumUnknown::Next</c> for one object.</summary>
    /// <param name="self">The enumerator.</param>
    /// <param name="reportCount">Whether to pass the pointer that receives the number of objects.</param>
    /// <returns>The <c>HRESULT</c>, the object and the number of objects reported.</returns>
    internal static (int Result, nint Item, uint Fetched) Next(nint self, bool reportCount)
    {
        nint item = 0;
        uint fetched = uint.MaxValue;
        var result = ((delegate* unmanaged[Stdcall]<nint, uint, nint*, uint*, int>)Slot(self, ActiveXSiteSlots.EnumNext))(self, 1, &item, reportCount ? &fetched : null);
        return (result, item, fetched);
    }

    /// <summary>Asks an object for an interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="iid">The interface id.</param>
    /// <returns>The interface pointer, or zero.</returns>
    internal static nint QueryInterface(nint self, Guid iid) => ComClient.QueryInterface(self, iid, out var found) >= 0 ? found : 0;

    /// <summary>Reads the function pointer in a slot of an interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    private static nint Slot(nint self, int slot) => (*(nint**)self)[slot];

    /// <summary>What <c>IOleInPlaceSite::GetWindowContext</c> wrote.</summary>
    /// <param name="Result">The <c>HRESULT</c>.</param>
    /// <param name="FrameIsExpected">Whether the frame is the expected one.</param>
    /// <param name="HasNoDocument">Whether no document window was handed out.</param>
    /// <param name="Position">The position.</param>
    /// <param name="Clip">The clip rectangle.</param>
    /// <param name="Info">The frame information.</param>
    internal readonly record struct WindowContext(int Result, bool FrameIsExpected, bool HasNoDocument, NativeRect Position, NativeRect Clip, OleInPlaceFrameInfo Info);
}
