// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The Win32 implementation of <see cref="IWindowsRegionApi"/>.</summary>
internal sealed class Win32RegionApi : IWindowsRegionApi
{
    /// <summary>The <c>RGN_OR</c> combine mode.</summary>
    private const int CombineOr = 2;

    /// <summary>The <c>ERROR</c> result of <c>CombineRgn</c>.</summary>
    private const int CombineError = 0;

    /// <summary>Gets the shared instance.</summary>
    internal static Win32RegionApi Instance { get; } = new();

    /// <inheritdoc />
    public nint CreateRectRegion(WindowRegionPiece piece) => UnsafeNativeMethods.CreateRectRgn(piece.Left, piece.Top, piece.Right, piece.Bottom);

    /// <inheritdoc />
    public nint CreateRoundRectRegion(WindowRegionPiece piece) =>
        UnsafeNativeMethods.CreateRoundRectRgn(piece.Left, piece.Top, piece.Right, piece.Bottom, piece.Radius, piece.Radius);

    /// <inheritdoc />
    public bool Union(nint destination, nint other) => UnsafeNativeMethods.CombineRgn(destination, destination, other, CombineOr) != CombineError;

    /// <inheritdoc />
    public bool SetWindowRegion(nint window, nint region, bool redraw) => UnsafeNativeMethods.SetWindowRgn(window, region, redraw ? 1 : 0) != 0;

    /// <inheritdoc />
    public void DeleteRegion(nint region) => _ = UnsafeNativeMethods.DeleteObject(region);
}
