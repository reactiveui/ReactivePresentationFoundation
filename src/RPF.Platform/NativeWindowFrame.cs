// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform;

/// <summary>The values of the <see cref="WindowChrome"/> of a window that a host applies to its native frame. A window without a chrome has none.</summary>
/// <param name="GlassFrameThickness">The thickness of the glass frame in device-independent units; a negative side asks for glass over the whole window.</param>
/// <param name="NonClientFrameEdges">The edges that keep the frame of the system.</param>
/// <param name="UseAeroCaptionButtons">Whether the caption buttons of the system stay usable over the glass.</param>
/// <param name="CornerRadius">The corner radius of the window region in device-independent units.</param>
/// <param name="HitTester">Answers where a point of the window belongs to.</param>
internal sealed record NativeWindowFrame(
    Thickness GlassFrameThickness,
    NonClientFrameEdges NonClientFrameEdges,
    bool UseAeroCaptionButtons,
    CornerRadius CornerRadius,
    INativeChromeHitTester HitTester)
{
    /// <summary>Reads the frame values of a chrome.</summary>
    /// <param name="chrome">The chrome of the window, or null for the standard frame.</param>
    /// <param name="hitTester">Answers where a point of the window belongs to.</param>
    /// <returns>The frame values, or null when the window has no chrome.</returns>
    internal static NativeWindowFrame? Of(WindowChrome? chrome, INativeChromeHitTester hitTester) =>
        chrome is null ? null : new(chrome.GlassFrameThickness, chrome.NonClientFrameEdges, chrome.UseAeroCaptionButtons, chrome.CornerRadius, hitTester);
}
