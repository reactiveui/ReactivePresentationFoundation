// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>What the site of an ActiveX control asks of the <see cref="System.Windows.Interop.ActiveXHost"/> that owns it. This interface is an RPF addition to WPF.</summary>
public interface IActiveXControlOwner
{
    /// <summary>Gets the handle of the window the control window is a child of.</summary>
    nint ParentHandle { get; }

    /// <summary>Gets the handle of the window of the control, or zero.</summary>
    nint ControlHandle { get; }

    /// <summary>Gets or sets the position of the control in the client area of the parent window, in device pixels.</summary>
    ActiveXBounds Bounds { get; set; }

    /// <summary>Gets or sets the state of the activation of the control.</summary>
    ActiveXHostState State { get; set; }

    /// <summary>Makes a window the window of the control.</summary>
    /// <param name="window">The window handle.</param>
    void AttachWindow(nint window);
}
