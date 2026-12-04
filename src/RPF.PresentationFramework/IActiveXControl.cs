// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;

namespace RPF.Presentation;

/// <summary>An ActiveX control object that an <see cref="ActiveXHost"/> drives through its OLE interfaces. This interface is an RPF addition to WPF.</summary>
/// <remarks>The Windows backend implements it over <c>IOleObject</c>, <c>IOleInPlaceObject</c> and <c>IOleInPlaceActiveObject</c>; the methods keep the names of the OLE calls they make.</remarks>
public interface IActiveXControl : IDisposable
{
    /// <summary>Gets whether the control asks to receive its client site before it runs (<c>OLEMISC_SETCLIENTSITEFIRST</c>).</summary>
    bool NeedsClientSiteFirst { get; }

    /// <summary>Gets whether the control is a windowless in-place object.</summary>
    bool IsWindowless { get; }

    /// <summary>Gives the control its client site, or takes it away.</summary>
    /// <param name="attach"><see langword="true"/> to set the site of the host, <see langword="false"/> to set none.</param>
    void SetClientSite(bool attach);

    /// <summary>Puts the control into the running state.</summary>
    void Run();

    /// <summary>Asks the control to perform a verb.</summary>
    /// <param name="verb">The verb, such as <c>OLEIVERB_INPLACEACTIVATE</c> (-5) or <c>OLEIVERB_UIACTIVATE</c> (-4).</param>
    /// <param name="parentWindow">The window the control makes its own window a child of.</param>
    /// <param name="bounds">The position of the control in the client area of the parent window.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int DoVerb(int verb, nint parentWindow, ActiveXBounds bounds);

    /// <summary>Deactivates the control in place.</summary>
    void InPlaceDeactivate();

    /// <summary>Takes the user interface of the control away.</summary>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int UIDeactivate();

    /// <summary>Gets the window of the in-place control.</summary>
    /// <param name="window">Receives the window handle.</param>
    /// <returns>The <c>HRESULT</c> of the call.</returns>
    int GetWindow(out nint window);

    /// <summary>Tells the in-place control where it is and what part of it shows.</summary>
    /// <param name="bounds">The position of the control, which is also the clip rectangle.</param>
    void SetObjectRects(ActiveXBounds bounds);

    /// <summary>Makes the window of the control a child of the window of the host.</summary>
    /// <param name="window">The window of the control.</param>
    /// <param name="parent">The parent window.</param>
    void SetWindowParent(nint window, nint parent);

    /// <summary>Offers a keyboard message to the active control.</summary>
    /// <param name="message">The message.</param>
    /// <returns><see langword="true"/> if the control handled the message.</returns>
    bool TranslateAccelerator(ref MSG message);

    /// <summary>Starts to listen to the property change notifications of the control.</summary>
    void StartEvents();

    /// <summary>Stops listening to the property change notifications of the control.</summary>
    void StopEvents();
}
