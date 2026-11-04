// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally identifies an X11 window for parenting a native dialog.</summary>
/// <remarks>The window must remain alive while the dialog is shown. This RPF extension is not part of WPF.</remarks>
public interface IX11DialogParentHost : IWindowHost
{
    /// <summary>Gets the X11 window ID, or zero when unavailable.</summary>
    ulong X11WindowId { get; }

    /// <summary>Gets the canonical GDK display name for the window, or null when unavailable.</summary>
    string? X11DisplayName { get; }
}
