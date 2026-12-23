// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using RPF.Platform.Windows.Interop;
using TUnit.Core.Enums;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises clipping and reparenting of a real layered child without showing a desktop window.</summary>
[NotInParallel]
[RunOn(OS.Windows)]
[SupportedOSPlatform("windows")]
public sealed partial class LayeredChildWindowTests
{
    /// <summary>WS_POPUP creates an independent parent.</summary>
    private const uint Popup = 0x80000000;

    /// <summary>WS_CHILD makes the window relative to its parent.</summary>
    private const uint Child = 0x40000000;

    /// <summary>WS_EX_LAYERED enables constant-alpha composition.</summary>
    private const uint Layered = 0x80000;

    /// <summary>LWA_ALPHA enables the alpha parameter.</summary>
    private const uint UseAlpha = 2;

    /// <summary>The opacity retained through clipping and reparenting.</summary>
    private const byte Opacity = 127;

    /// <summary>The width and height of the test surfaces.</summary>
    private const int Side = 32;

    /// <summary>The visible half of the surface.</summary>
    private const int Half = Side / 2;

    /// <summary>Checks the actual HWND state after moving a clipped translucent child between hosts.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClippedChildRetainsOpacityAcrossReparenting()
    {
        var first = Create(Popup, 0, 0);
        var second = Create(Popup, 0, 0);
        var child = Create(Child, Layered, first);
        var region = UnsafeNativeMethods.CreateRectRgn(0, 0, 0, 0);
        var manager = new WindowsChildWindows(new Win32ChildApi());
        NativeChildAttachResult initial;
        NativeChildAttachResult moved;
        int applied;
        int inside;
        int outside;
        int retained;
        int cleared;
        int read;
        byte opacity;
        uint flags;
        bool reparented;
        try
        {
            applied = NativeMethods.SetLayeredWindowAttributes(child, 0, Opacity, UseAlpha);
            initial = manager.Attach(first, child, null);
            manager.SetBounds(child, 0, 0, Side, Side);
            manager.SetClip(child, 0, 0, Half, Side);
            _ = NativeMethods.GetWindowRgn(child, region);
            inside = NativeMethods.PtInRegion(region, Half - 1, Half);
            outside = NativeMethods.PtInRegion(region, Half, Half);
            manager.Detach(child);
            moved = manager.Attach(second, child, null);
            reparented = second != 0 && UnsafeNativeMethods.GetParent(child) == second;
            read = NativeMethods.GetLayeredWindowAttributes(child, out _, out opacity, out flags);
            retained = NativeMethods.GetWindowRgn(child, region);
            manager.ClearClip(child);
            cleared = NativeMethods.GetWindowRgn(child, region);
        }
        finally
        {
            manager.Detach(child);
            _ = UnsafeNativeMethods.DeleteObject(region);
            _ = UnsafeNativeMethods.DestroyWindow(child);
            _ = UnsafeNativeMethods.DestroyWindow(second);
            _ = UnsafeNativeMethods.DestroyWindow(first);
        }

        await Assert.That(applied).IsNotEqualTo(0);
        await Assert.That(initial).IsEqualTo(NativeChildAttachResult.Attached);
        await Assert.That(inside).IsNotEqualTo(0);
        await Assert.That(outside).IsEqualTo(0);
        await Assert.That(moved).IsEqualTo(NativeChildAttachResult.Attached);
        await Assert.That(reparented).IsTrue();
        await Assert.That(read).IsNotEqualTo(0);
        await Assert.That(opacity).IsEqualTo(Opacity);
        await Assert.That(flags).IsEqualTo(UseAlpha);
        await Assert.That(retained).IsEqualTo(0);
        await Assert.That(cleared).IsEqualTo(0);
    }

    /// <summary>Creates an initially hidden standard window.</summary>
    /// <param name="style">The window style.</param>
    /// <param name="extended">The extended style.</param>
    /// <param name="parent">The parent for child windows.</param>
    /// <returns>The native handle.</returns>
    private static nint Create(uint style, uint extended, nint parent) =>
        UnsafeNativeMethods.CreateWindowEx(extended, "STATIC", "RPF-Layered179", style, 0, 0, Side, Side, parent, 0, 0, 0);

    /// <summary>Windows APIs for opacity and region inspection.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Sets the constant opacity of a layered window.</summary>
        /// <param name="window">The child handle.</param>
        /// <param name="key">The color key.</param>
        /// <param name="alpha">The constant opacity.</param>
        /// <param name="flags">The active layered attributes.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int SetLayeredWindowAttributes(nint window, uint key, byte alpha, uint flags);

        /// <summary>Reads the opacity configuration of a layered window.</summary>
        /// <param name="window">The child handle.</param>
        /// <param name="key">The color key.</param>
        /// <param name="alpha">The constant opacity.</param>
        /// <param name="flags">The active layered attributes.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int GetLayeredWindowAttributes(nint window, out uint key, out byte alpha, out uint flags);

        /// <summary>Copies the window region into a caller-owned region.</summary>
        /// <param name="window">The child handle.</param>
        /// <param name="region">The region handle.</param>
        /// <returns>The region type or zero for an absent region.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int GetWindowRgn(nint window, nint region);

        /// <summary>Tests a point against a region in window coordinates.</summary>
        /// <param name="region">The region handle.</param>
        /// <param name="x">The horizontal coordinate.</param>
        /// <param name="y">The vertical coordinate.</param>
        /// <returns>Nonzero for a point inside the region.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("gdi32.dll")]
        internal static partial int PtInRegion(nint region, int x, int y);
    }
}
