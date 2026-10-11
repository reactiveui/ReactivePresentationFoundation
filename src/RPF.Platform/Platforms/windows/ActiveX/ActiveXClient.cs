// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Calls the OLE methods of an ActiveX control through the function tables of its interfaces, without the built-in COM interop.</summary>
internal static unsafe class ActiveXClient
{
    /// <summary>Calls <c>IOleObject::SetClientSite</c>.</summary>
    /// <param name="self">The <c>IOleObject</c> interface.</param>
    /// <param name="site">The <c>IOleClientSite</c> interface of the site, or zero to take the site away.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int SetClientSite(nint self, nint site) =>
        ((delegate* unmanaged[Stdcall]<nint, nint, int>)Slot(self, ActiveXOle.ObjectSetClientSiteSlot))(self, site);

    /// <summary>Calls <c>IOleObject::DoVerb</c>.</summary>
    /// <param name="self">The <c>IOleObject</c> interface.</param>
    /// <param name="verb">The verb.</param>
    /// <param name="activeSite">The <c>IOleClientSite</c> interface of the site.</param>
    /// <param name="parentWindow">The window the control makes its window a child of.</param>
    /// <param name="position">The position of the control in the client area of the parent window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int DoVerb(nint self, int verb, nint activeSite, nint parentWindow, NativeRect position) =>
        ((delegate* unmanaged[Stdcall]<nint, int, Msg*, nint, int, nint, NativeRect*, int>)Slot(self, ActiveXOle.ObjectDoVerbSlot))(self, verb, null, activeSite, 0, parentWindow, &position);

    /// <summary>Calls <c>IOleObject::GetMiscStatus</c>.</summary>
    /// <param name="self">The <c>IOleObject</c> interface.</param>
    /// <param name="status">Receives the status bits of the content aspect.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetMiscStatus(nint self, out int status)
    {
        int bits = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, uint, int*, int>)Slot(self, ActiveXOle.ObjectGetMiscStatusSlot))(self, ActiveXOle.AspectContent, &bits);
        status = bits;
        return hr;
    }

    /// <summary>Calls <c>IOleWindow::GetWindow</c>, which <c>IOleInPlaceObject</c> and <c>IOleInPlaceActiveObject</c> inherit.</summary>
    /// <param name="self">The interface.</param>
    /// <param name="window">Receives the window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int GetWindow(nint self, out nint window)
    {
        nint found = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(self, ActiveXOle.WindowGetWindowSlot))(self, &found);
        window = found;
        return hr;
    }

    /// <summary>Calls <c>IOleInPlaceObject::InPlaceDeactivate</c>.</summary>
    /// <param name="self">The <c>IOleInPlaceObject</c> interface.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int InPlaceDeactivate(nint self) =>
        ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, ActiveXOle.InPlaceDeactivateSlot))(self);

    /// <summary>Calls <c>IOleInPlaceObject::UIDeactivate</c>.</summary>
    /// <param name="self">The <c>IOleInPlaceObject</c> interface.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int UIDeactivate(nint self) =>
        ((delegate* unmanaged[Stdcall]<nint, int>)Slot(self, ActiveXOle.InPlaceUIDeactivateSlot))(self);

    /// <summary>Calls <c>IOleInPlaceObject::SetObjectRects</c>.</summary>
    /// <param name="self">The <c>IOleInPlaceObject</c> interface.</param>
    /// <param name="position">The position of the control.</param>
    /// <param name="clip">The part of the control that shows.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int SetObjectRects(nint self, NativeRect position, NativeRect clip) =>
        ((delegate* unmanaged[Stdcall]<nint, NativeRect*, NativeRect*, int>)Slot(self, ActiveXOle.InPlaceSetObjectRectsSlot))(self, &position, &clip);

    /// <summary>Calls <c>IOleInPlaceActiveObject::TranslateAccelerator</c>.</summary>
    /// <param name="self">The <c>IOleInPlaceActiveObject</c> interface.</param>
    /// <param name="message">The keyboard message.</param>
    /// <returns>The <c>HRESULT</c>: <c>S_OK</c> when the control handled the message.</returns>
    internal static int TranslateAccelerator(nint self, Msg message) =>
        ((delegate* unmanaged[Stdcall]<nint, Msg*, int>)Slot(self, ActiveXOle.ActiveTranslateAcceleratorSlot))(self, &message);

    /// <summary>Calls <c>IConnectionPointContainer::FindConnectionPoint</c>.</summary>
    /// <param name="self">The <c>IConnectionPointContainer</c> interface.</param>
    /// <param name="iid">The interface the connection point serves.</param>
    /// <param name="point">Receives the <c>IConnectionPoint</c> interface.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int FindConnectionPoint(nint self, Guid iid, out nint point)
    {
        nint found = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, Guid*, nint*, int>)Slot(self, ActiveXOle.ContainerFindConnectionPointSlot))(self, &iid, &found);
        point = found;
        return hr;
    }

    /// <summary>Calls <c>IConnectionPoint::Advise</c>.</summary>
    /// <param name="self">The <c>IConnectionPoint</c> interface.</param>
    /// <param name="sink">The sink interface to connect.</param>
    /// <param name="cookie">Receives the connection.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Advise(nint self, nint sink, out uint cookie)
    {
        uint found = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, nint, uint*, int>)Slot(self, ActiveXOle.PointAdviseSlot))(self, sink, &found);
        cookie = found;
        return hr;
    }

    /// <summary>Calls <c>IConnectionPoint::Unadvise</c>.</summary>
    /// <param name="self">The <c>IConnectionPoint</c> interface.</param>
    /// <param name="cookie">The connection.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal static int Unadvise(nint self, uint cookie) =>
        ((delegate* unmanaged[Stdcall]<nint, uint, int>)Slot(self, ActiveXOle.PointUnadviseSlot))(self, cookie);

    /// <summary>Reads the function pointer in a slot of an interface.</summary>
    /// <param name="self">The interface pointer.</param>
    /// <param name="slot">The slot.</param>
    /// <returns>The function pointer.</returns>
    private static nint Slot(nint self, int slot) => (*(nint**)self)[slot];
}
