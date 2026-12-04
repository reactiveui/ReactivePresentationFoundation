// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>What the Cocoa window draws behind its content for a backdrop. It uses no AppKit type, so it is tested on every platform.</summary>
/// <param name="Visible">Whether a visual effect view is needed behind the content.</param>
/// <param name="Material">The raw value of the <c>NSVisualEffectMaterial</c>; zero when no view is needed.</param>
internal readonly record struct MacBackdropPlan(bool Visible, long Material)
{
    /// <summary>The <c>NSVisualEffectMaterialTitlebar</c> value.</summary>
    internal const long Titlebar = 3;

    /// <summary>The <c>NSVisualEffectMaterialPopover</c> value.</summary>
    internal const long Popover = 6;

    /// <summary>The <c>NSVisualEffectMaterialWindowBackground</c> value.</summary>
    internal const long WindowBackground = 12;

    /// <summary>Chooses what to draw: the window background material for the main window (Mica), the title bar one for tabs (Mica Alt), the popover one for a transient window (acrylic).</summary>
    /// <param name="kind">The backdrop.</param>
    /// <returns>The plan; <see cref="WindowBackdropKind.None"/> needs no view.</returns>
    internal static MacBackdropPlan Of(WindowBackdropKind kind) => kind switch
    {
        WindowBackdropKind.None => new(false, 0),
        WindowBackdropKind.TabbedWindow => new(true, Titlebar),
        WindowBackdropKind.TransientWindow => new(true, Popover),
        _ => new(true, WindowBackground),
    };
}
