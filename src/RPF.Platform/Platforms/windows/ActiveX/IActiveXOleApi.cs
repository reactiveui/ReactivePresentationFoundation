// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>The operating system calls that hosting an ActiveX control makes outside the interfaces of the control; tests replace it.</summary>
internal interface IActiveXOleApi
{
    /// <summary>Gets the pixels per logical inch of the screen, horizontally.</summary>
    int LogPixelsX { get; }

    /// <summary>Gets the pixels per logical inch of the screen, vertically.</summary>
    int LogPixelsY { get; }

    /// <summary>Creates the object of a class and returns its <c>IUnknown</c> interface.</summary>
    /// <param name="clsid">The class identifier.</param>
    /// <param name="unknown">Receives the interface pointer, which the caller owns.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int CreateInstance(Guid clsid, out nint unknown);

    /// <summary>Puts an embedded object into the running state.</summary>
    /// <param name="unknown">The <c>IUnknown</c> interface pointer of the object.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    int Run(nint unknown);

    /// <summary>Makes a window a child of another window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="parent">The new parent.</param>
    void SetParent(nint window, nint parent);
}
