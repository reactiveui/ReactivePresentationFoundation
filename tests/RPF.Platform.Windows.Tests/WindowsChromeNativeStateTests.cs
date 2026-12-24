// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks chrome menu and region writes against hidden native windows.</summary>
[NotInParallel]
public partial class WindowsChromeNativeStateTests
{
    /// <summary>The WindowWidth value used by the native fixture.</summary>
    private const int WindowWidth = 320;

    /// <summary>The WindowHeight value used by the native fixture.</summary>
    private const int WindowHeight = 200;

    /// <summary>The SecondCenter value used by the native fixture.</summary>
    private const int SecondCenter = 150;

    /// <summary>The RegionEdge value used by the native fixture.</summary>
    private const int RegionEdge = 100;

    /// <summary>The LowerCenter value used by the native fixture.</summary>
    private const int LowerCenter = 75;

    /// <summary>The HalfEdge value used by the native fixture.</summary>
    private const int HalfEdge = 50;

    /// <summary>The DisabledMask value used by the native fixture.</summary>
    private const int DisabledMask = 3;

    /// <summary>The QuarterEdge value used by the native fixture.</summary>
    private const int QuarterEdge = 25;

    /// <summary>Native menu items reflect assumed chrome states without showing the window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MenuStateIsWrittenToNativeMenu()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Win32.");
        }

        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Chrome menu verification"u8, WindowWidth, WindowHeight);
        var handle = backend.GetWindowHandle(identity);
        await Assert.That(handle).IsNotEqualTo(nint.Zero);
        var updater = new WindowsSystemMenuUpdater(Win32SystemMenuApi.Instance);
        updater.Update(handle, WindowState.Maximized);
        var menu = NativeMethods.GetSystemMenu(handle, 0);
        await Assert.That(menu).IsNotEqualTo(nint.Zero);
        await Assert.That(NativeMethods.GetMenuState(menu, WindowsSystemMenuTable.CommandRestore, 0) & DisabledMask).IsEqualTo(0U);
        await Assert.That(NativeMethods.GetMenuState(menu, WindowsSystemMenuTable.CommandMove, 0) & DisabledMask).IsNotEqualTo(0U);
        await Assert.That(NativeMethods.GetMenuState(menu, WindowsSystemMenuTable.CommandMaximize, 0) & DisabledMask).IsNotEqualTo(0U);
        updater.Update(handle, WindowState.Normal);
        await Assert.That(NativeMethods.GetMenuState(menu, WindowsSystemMenuTable.CommandRestore, 0) & DisabledMask).IsNotEqualTo(0U);
        await Assert.That(NativeMethods.GetMenuState(menu, WindowsSystemMenuTable.CommandMove, 0) & DisabledMask).IsEqualTo(0U);
        await Assert.That(NativeMethods.IsWindowVisible(handle)).IsEqualTo(0);
    }

    /// <summary>A composed native region contains both pieces and can be cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomRegionIsAssignedAndCleared()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Requires Win32.");
        }

        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Chrome region verification"u8, WindowWidth, WindowHeight);
        var handle = backend.GetWindowHandle(identity);
        WindowRegionPiece[] pieces = [new(0, 0, RegionEdge, RegionEdge, 0), new(RegionEdge, HalfEdge, WindowHeight, RegionEdge, 0)];
        await Assert.That(WindowsRegionWriter.Shared.Apply(handle, pieces, false)).IsTrue();
        var region = NativeMethods.CreateRectRgn(0, 0, 0, 0);
        try
        {
            await Assert.That(region).IsNotEqualTo(nint.Zero);
            await Assert.That(NativeMethods.GetWindowRgn(handle, region)).IsNotEqualTo(0);
            await Assert.That(NativeMethods.PtInRegion(region, HalfEdge, QuarterEdge)).IsNotEqualTo(0);
            await Assert.That(NativeMethods.PtInRegion(region, SecondCenter, LowerCenter)).IsNotEqualTo(0);
            await Assert.That(NativeMethods.PtInRegion(region, SecondCenter, QuarterEdge)).IsEqualTo(0);
            await Assert.That(WindowsRegionWriter.Shared.Clear(handle, false)).IsTrue();
            await Assert.That(NativeMethods.GetWindowRgn(handle, region)).IsEqualTo(0);
            await Assert.That(NativeMethods.IsWindowVisible(handle)).IsEqualTo(0);
        }
        finally
        {
            _ = NativeMethods.DeleteObject(region);
        }
    }

    /// <summary>Native Windows inspection calls.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="window">The native window argument.</param>
        /// <param name="revert">The native revert argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint GetSystemMenu(nint window, int revert);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="menu">The native menu argument.</param>
        /// <param name="item">The native item argument.</param>
        /// <param name="flags">The native flags argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial uint GetMenuState(nint menu, uint item, uint flags);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="window">The native window argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int IsWindowVisible(nint window);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="window">The native window argument.</param>
        /// <param name="region">The native region argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int GetWindowRgn(nint window, nint region);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="left">The native left argument.</param>
        /// <param name="top">The native top argument.</param>
        /// <param name="right">The native right argument.</param>
        /// <param name="bottom">The native bottom argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint CreateRectRgn(int left, int top, int right, int bottom);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="region">The native region argument.</param>
        /// <param name="x">The native x argument.</param>
        /// <param name="y">The native y argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int PtInRegion(nint region, int x, int y);

        /// <summary>Calls the native Windows inspection API.</summary>
        /// <param name="value">The native value argument.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("gdi32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int DeleteObject(nint value);
    }
}
