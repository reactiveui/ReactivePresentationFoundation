// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises requested sizes for minimized and maximized Win32 windows.</summary>
[NotInParallel]
public class WindowsRestoreSizeTests
{
    /// <summary>Win32 minimize show command.</summary>
    private const int MinimizeCommand = 2;

    /// <summary>Win32 restore show command.</summary>
    private const int RestoreCommand = 9;

    /// <summary>Initial window width.</summary>
    private const int InitialWidth = 320;

    /// <summary>Initial window height.</summary>
    private const int InitialHeight = 200;

    /// <summary>Initial horizontal position.</summary>
    private const int WindowLeft = 120;

    /// <summary>Initial vertical position.</summary>
    private const int WindowTop = 140;

    /// <summary>Initial outer width.</summary>
    private const int WindowWidth = 450;

    /// <summary>Initial outer height.</summary>
    private const int WindowHeight = 350;

    /// <summary>Minimum constrained size.</summary>
    private const int MinimumSize = 300;

    /// <summary>Maximum constrained size.</summary>
    private const int MaximumSize = 700;

    /// <summary>Requested width within the limits.</summary>
    private const int RequestedWidth = 500;

    /// <summary>Requested height within the limits.</summary>
    private const int RequestedHeight = 400;

    /// <summary>Requested width above the maximum.</summary>
    private const int OversizedWidth = 1000;

    /// <summary>Requested height below the minimum.</summary>
    private const int UndersizedHeight = 100;

    /// <summary>Requested sizes update restore bounds while retaining the current window state.</summary>
    /// <param name="showCommand">The Win32 minimize or maximize command.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    public async Task RequestedSizeUpdatesRestoreBounds(int showCommand)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
        }

        var result = await Task.Run(() => ObserveRestoreSize(showCommand));
        await Assert.That(result.StateBefore).IsNotEqualTo(0);
        await Assert.That(result.StateAfter).IsNotEqualTo(0);
        await Assert.That(result.CurrentAfter).IsEqualTo(result.CurrentBefore);
        await Assert.That(result.WidthOnly.Left).IsEqualTo(result.NormalBefore.Left);
        await Assert.That(result.WidthOnly.Top).IsEqualTo(result.NormalBefore.Top);
        await Assert.That(result.WidthOnly.Width).IsEqualTo((int)Math.Round(RequestedWidth * result.Scale));
        await Assert.That(result.WidthOnly.Height).IsEqualTo(result.NormalBefore.Height);
        await Assert.That(result.HeightOnly.Width).IsEqualTo(result.WidthOnly.Width);
        await Assert.That(result.HeightOnly.Height).IsEqualTo((int)Math.Round(RequestedHeight * result.Scale));
        await Assert.That(result.Constrained.Width).IsEqualTo((int)Math.Floor(MaximumSize * result.Scale));
        await Assert.That(result.Constrained.Height).IsEqualTo((int)Math.Ceiling(MinimumSize * result.Scale));
        await Assert.That(result.Restored.Width).IsEqualTo(result.Constrained.Width);
        await Assert.That(result.Restored.Height).IsEqualTo(result.Constrained.Height);
        await Assert.That(result.ActiveUnchanged).IsTrue();
    }

    /// <summary>Updating a hidden non-normal window does not show it.</summary>
    /// <param name="showCommand">The Win32 minimize or maximize command.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(2)]
    [Arguments(3)]
    public async Task RequestedSizeKeepsHiddenWindowHidden(int showCommand)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("The Win32 backend runs only on Windows.");
        }

        var result = await Task.Run(() => ObserveHiddenRestoreSize(showCommand));
        await Assert.That(result.VisibleBefore).IsEqualTo(0);
        await Assert.That(result.VisibleAfter).IsEqualTo(0);
        await Assert.That(result.Placement.Width).IsEqualTo((int)Math.Round(RequestedWidth * result.Scale));
    }

    /// <summary>Measures requests and the restored window on the owning thread.</summary>
    /// <param name="showCommand">The native show command.</param>
    /// <returns>The observed rectangles and state.</returns>
    private static RestoreObservation ObserveRestoreSize(int showCommand)
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Restore size"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        _ = UnsafeNativeMethods.SetWindowPos(handle, 0, WindowLeft, WindowTop, WindowWidth, WindowHeight, Win32.SwpNoZOrder | Win32.SwpNoActivate);
        backend.SetSizeConstraints(identity, MinimumSize, MinimumSize, MaximumSize, MaximumSize);
        _ = UnsafeNativeMethods.ShowWindow(handle, showCommand);
        var before = GetPlacement(handle).NormalPosition;
        var current = GetRect(handle);
        var stateBefore = State(handle, showCommand);
        var activeBefore = UnsafeNativeMethods.GetActiveWindow();
        var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
        backend.SetRequestedSize(identity, RequestedWidth, double.NaN);
        var widthOnly = GetPlacement(handle).NormalPosition;
        backend.SetRequestedSize(identity, double.NaN, RequestedHeight);
        var heightOnly = GetPlacement(handle).NormalPosition;
        backend.SetRequestedSize(identity, OversizedWidth, UndersizedHeight);
        var constrained = GetPlacement(handle).NormalPosition;
        var currentAfter = GetRect(handle);
        var stateAfter = State(handle, showCommand);
        var activeUnchanged = activeBefore == UnsafeNativeMethods.GetActiveWindow();
        _ = UnsafeNativeMethods.ShowWindow(handle, RestoreCommand);
        return new(before, widthOnly, heightOnly, constrained, current, currentAfter, GetRect(handle), stateBefore, stateAfter, scale, activeUnchanged);
    }

    /// <summary>Measures visibility and placement after resizing a hidden window.</summary>
    /// <param name="showCommand">The native show command.</param>
    /// <returns>The observed visibility, placement, and scale.</returns>
    private static HiddenObservation ObserveHiddenRestoreSize(int showCommand)
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Hidden restore size"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        _ = UnsafeNativeMethods.ShowWindow(handle, showCommand);
        _ = UnsafeNativeMethods.ShowWindow(handle, 0); // SW_HIDE
        var visibleBefore = UnsafeNativeMethods.IsWindowVisible(handle);
        var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
        backend.SetRequestedSize(identity, RequestedWidth, double.NaN);
        return new(visibleBefore, UnsafeNativeMethods.IsWindowVisible(handle), GetPlacement(handle).NormalPosition, scale);
    }

    /// <summary>Reads the current non-normal state.</summary>
    /// <param name="handle">The native window.</param>
    /// <param name="showCommand">The native show command.</param>
    /// <returns>Nonzero if the requested state is active.</returns>
    private static int State(nint handle, int showCommand) => showCommand == MinimizeCommand ? UnsafeNativeMethods.IsIconic(handle) : UnsafeNativeMethods.IsZoomed(handle);

    /// <summary>Reads the restore placement.</summary>
    /// <param name="handle">The native window.</param>
    /// <returns>The native placement.</returns>
    private static unsafe NativeWindowPlacement GetPlacement(nint handle)
    {
        NativeWindowPlacement placement = new() { Length = (uint)sizeof(NativeWindowPlacement) };
        if (UnsafeNativeMethods.GetWindowPlacement(handle, &placement) == 0)
        {
            throw new InvalidOperationException("Unable to obtain the window placement.");
        }

        return placement;
    }

    /// <summary>Reads the current outer rectangle.</summary>
    /// <param name="handle">The native window.</param>
    /// <returns>The outer rectangle.</returns>
    private static unsafe NativeRect GetRect(nint handle)
    {
        NativeRect rect = default;
        if (UnsafeNativeMethods.GetWindowRect(handle, &rect) == 0)
        {
            throw new InvalidOperationException("Unable to obtain the window rectangle.");
        }

        return rect;
    }

    /// <summary>The observations made while resizing a non-normal window.</summary>
    /// <param name="NormalBefore">The initial restore rectangle.</param>
    /// <param name="WidthOnly">The restore rectangle after changing the width.</param>
    /// <param name="HeightOnly">The restore rectangle after changing the height.</param>
    /// <param name="Constrained">The restore rectangle after requesting sizes outside the limits.</param>
    /// <param name="CurrentBefore">The initial current rectangle.</param>
    /// <param name="CurrentAfter">The current rectangle after the size requests.</param>
    /// <param name="Restored">The rectangle after restoring the window.</param>
    /// <param name="StateBefore">The initial window state.</param>
    /// <param name="StateAfter">The window state after the size requests.</param>
    /// <param name="Scale">The window DPI scale.</param>
    /// <param name="ActiveUnchanged">Whether the active window remained unchanged.</param>
    private readonly record struct RestoreObservation(
        NativeRect NormalBefore,
        NativeRect WidthOnly,
        NativeRect HeightOnly,
        NativeRect Constrained,
        NativeRect CurrentBefore,
        NativeRect CurrentAfter,
        NativeRect Restored,
        int StateBefore,
        int StateAfter,
        double Scale,
        bool ActiveUnchanged);

    /// <summary>The observations made while resizing a hidden window.</summary>
    /// <param name="VisibleBefore">The initial visibility.</param>
    /// <param name="VisibleAfter">The visibility after the size request.</param>
    /// <param name="Placement">The resulting restore rectangle.</param>
    /// <param name="Scale">The window DPI scale.</param>
    private readonly record struct HiddenObservation(int VisibleBefore, int VisibleAfter, NativeRect Placement, double Scale);
}
