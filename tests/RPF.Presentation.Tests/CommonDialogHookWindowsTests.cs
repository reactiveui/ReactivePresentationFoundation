// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the legacy dialog hook against native Windows window geometry.</summary>
[NotInParallel]
public sealed partial class CommonDialogHookWindowsTests
{
    /// <summary>The hook centers only after presentation has supplied an owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitializeCentersOnOwnersMonitor()
    {
        if (!OperatingSystem.IsWindows() || !Environment.UserInteractive)
        {
            Skip.Test("Requires an interactive Windows desktop.");
            return;
        }

        const int width = 201;
        const int height = 101;
        const int left = 10;
        const int top = 20;
        const int initialize = 0x110;
        const double divisor = 2;
        var window = NativeMethods.CreateWindowEx(0, "STATIC", string.Empty, 0, left, top, width, height, 0, 0, 0, 0);
        if (window == 0)
        {
            throw new InvalidOperationException("Unable to create the hidden test window.");
        }

        NativeRect before = default;
        NativeRect after = default;
        NativeRect work = default;
        nint firstResult;
        nint otherResult;
        bool? shown;
        try
        {
            ProbeDialog? dialog = null;
            dialog = new(owner =>
            {
                work = GetWorkArea(owner);
                _ = dialog!.Hook(window, initialize);
                _ = NativeMethods.GetWindowRect(window, out after);
                return true;
            });
            firstResult = dialog.Hook(window, initialize);
            _ = NativeMethods.GetWindowRect(window, out before);
            otherResult = dialog.Hook(window, 0);
            shown = dialog.ShowDialog();
        }
        finally
        {
            _ = NativeMethods.DestroyWindow(window);
        }

        await Assert.That(firstResult).IsEqualTo((nint)1);
        await Assert.That(otherResult).IsEqualTo((nint)0);
        await Assert.That(before.Left).IsEqualTo(left);
        await Assert.That(before.Top).IsEqualTo(top);
        await Assert.That(shown).IsTrue();
        await Assert.That(after.Left).IsEqualTo((int)Math.Round(work.Left + ((work.Right - work.Left - width) / divisor)));
        await Assert.That(after.Top).IsEqualTo((int)Math.Round(work.Top + ((work.Bottom - work.Top - height) / divisor)));
        await Assert.That(after.Right - after.Left).IsEqualTo(width);
        await Assert.That(after.Bottom - after.Top).IsEqualTo(height);
    }

    /// <summary>Reads the owner monitor's work area.</summary>
    /// <param name="owner">The native owner.</param>
    /// <returns>The monitor work area.</returns>
    private static NativeRect GetWorkArea(nint owner)
    {
        const uint nearestMonitor = 2;
        var monitor = NativeMethods.MonitorFromWindow(owner, nearestMonitor);
        var info = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || NativeMethods.GetMonitorInfo(monitor, ref info) == 0)
        {
            throw new InvalidOperationException("Unable to read the owner monitor.");
        }

        return info.Work;
    }

    /// <summary>A native rectangle in screen coordinates.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        /// <summary>Gets or sets the left edge.</summary>
        internal int Left { get; set; }

        /// <summary>Gets or sets the top edge.</summary>
        internal int Top { get; set; }

        /// <summary>Gets or sets the right edge.</summary>
        internal int Right { get; set; }

        /// <summary>Gets or sets the bottom edge.</summary>
        internal int Bottom { get; set; }
    }

    /// <summary>A native monitor information structure.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        /// <summary>Gets or sets the structure size.</summary>
        internal uint Size { get; set; }

        /// <summary>Gets or sets the monitor bounds.</summary>
        internal NativeRect Monitor { get; set; }

        /// <summary>Gets or sets the work area.</summary>
        internal NativeRect Work { get; set; }

        /// <summary>Gets or sets the native flags.</summary>
        internal uint Flags { get; set; }
    }

    /// <summary>Windows APIs used by the geometry probe.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a hidden native test window.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "CreateWindowExW", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial nint CreateWindowEx(
            uint exStyle, string className, string title, uint style, int x, int y, int width, int height,
            nint parent, nint menu, nint instance, nint parameter);

        /// <summary>Destroys a native test window.</summary>
        /// <param name="window">The test window.</param>
        /// <returns>Nonzero on success.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int DestroyWindow(nint window);

        /// <summary>Finds the owner's nearest monitor.</summary>
        /// <param name="window">The owner window.</param>
        /// <param name="flags">The native fallback policy.</param>
        /// <returns>The monitor handle.</returns>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial nint MonitorFromWindow(nint window, uint flags);

        /// <summary>Reads monitor information.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        internal static partial int GetMonitorInfo(nint monitor, ref MonitorInfo info);

        /// <summary>Reads a native window rectangle.</summary>
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [LibraryImport("user32.dll")]
        internal static partial int GetWindowRect(nint window, out NativeRect rect);
    }

    /// <summary>Exposes the protected compatibility hook.</summary>
    /// <param name="operation">The native presentation probe.</param>
    private sealed class ProbeDialog(Func<nint, bool> operation) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <summary>Invokes the base hook.</summary>
        /// <param name="window">The native dialog.</param>
        /// <param name="message">The Windows message.</param>
        /// <returns>The hook result.</returns>
        internal nint Hook(nint window, int message) => HookProc(window, message, 0, 0);

        /// <inheritdoc />
        protected override bool RunDialog(nint hwndOwner) => operation(hwndOwner);
    }
}
