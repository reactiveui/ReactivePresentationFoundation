// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>Settings shared by the platform accessibility backends.</summary>
public class AccessibilityOptions
{
    /// <summary>Gets or sets the name the application reports to screen readers; null uses the entry assembly name.</summary>
    public string? ApplicationName { get; set; }

    /// <summary>Gets or sets the screen position of the window coordinate origin, in pixels.</summary>
    /// <remarks>
    /// Wayland does not tell an application where its windows are on the screen, so the default of zero makes screen coordinates equal window
    /// coordinates. That is what GTK reports on Wayland too. A host that knows the window position can supply it.
    /// </remarks>
    public int OriginX { get; set; }

    /// <summary>Gets or sets the vertical screen position of the window coordinate origin, in pixels.</summary>
    public int OriginY { get; set; }
}
