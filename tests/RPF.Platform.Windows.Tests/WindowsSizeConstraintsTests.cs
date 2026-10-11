// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Exercises Win32 tracking constraints on a native window.</summary>
[NotInParallel]
public class WindowsSizeConstraintsTests
{
    /// <summary>Reason for skipping native Windows tests elsewhere.</summary>
    private const string WindowsOnlyReason = "The Win32 backend runs only on Windows.";

    /// <summary>Initial window width.</summary>
    private const int InitialWidth = 320;

    /// <summary>Initial window height.</summary>
    private const int InitialHeight = 200;

    /// <summary>Requested minimum width in device-independent units.</summary>
    private const double MinWidth = 401.2;

    /// <summary>Requested minimum height in device-independent units.</summary>
    private const double MinHeight = 302.4;

    /// <summary>Requested maximum width in device-independent units.</summary>
    private const double MaxWidth = 1200.7;

    /// <summary>Requested maximum height in device-independent units.</summary>
    private const double MaxHeight = 900.9;

    /// <summary>Replacement minimum height in device-independent units.</summary>
    private const int UpdatedMinHeight = 700;

    /// <summary>Increased minimum width.</summary>
    private const int LargerWidth = 600;

    /// <summary>Increased minimum height.</summary>
    private const int LargerHeight = 500;

    /// <summary>Reduced maximum width.</summary>
    private const int SmallerWidth = 300;

    /// <summary>Reduced maximum height.</summary>
    private const int SmallerHeight = 250;

    /// <summary>Win32 minimize show command.</summary>
    private const int MinimizeCommand = 2;

    /// <summary>Requested width before testing the limits.</summary>
    private const int RequestedWidth = 500;

    /// <summary>Minimum requested size.</summary>
    private const int RequestedMinimum = 400;

    /// <summary>Maximum requested size.</summary>
    private const int RequestedMaximum = 700;

    /// <summary>Tracking limits use the current DPI and update without recreating the window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TrackingLimitsRespectDpiDefaultsAndUpdates()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnlyReason);
        }

        var result = await Task.Run(ObserveTrackingLimits);
        var scale = result.Dpi / Win32.DefaultDpi;

        await Assert.That(result.Constrained.MinTrackSize.X).IsEqualTo(Math.Max(result.Initial.MinTrackSize.X, (int)Math.Ceiling(MinWidth * scale)));
        await Assert.That(result.Constrained.MinTrackSize.Y).IsEqualTo(Math.Max(result.Initial.MinTrackSize.Y, (int)Math.Ceiling(MinHeight * scale)));
        await Assert.That(result.Constrained.MaxTrackSize.X).IsEqualTo(Math.Max(result.Constrained.MinTrackSize.X, (int)Math.Floor(MaxWidth * scale)));
        await Assert.That(result.Constrained.MaxTrackSize.Y).IsEqualTo(Math.Max(result.Constrained.MinTrackSize.Y, (int)Math.Floor(MaxHeight * scale)));
        await Assert.That(result.Constrained.MaxSize).IsEqualTo(result.Initial.MaxSize);
        await Assert.That(result.Constrained.MaxPosition).IsEqualTo(result.Initial.MaxPosition);
        await Assert.That(result.Updated.MinTrackSize.X).IsEqualTo(result.Initial.MinTrackSize.X);
        await Assert.That(result.Updated.MaxTrackSize.X).IsEqualTo(result.Initial.MaxTrackSize.X);
        await Assert.That(result.Updated.MinTrackSize.Y).IsEqualTo(Math.Max(result.Initial.MinTrackSize.Y, (int)Math.Ceiling(UpdatedMinHeight * scale)));
        await Assert.That(result.Updated.MaxTrackSize.Y).IsEqualTo(result.Updated.MinTrackSize.Y);
        await Assert.That(result.HandleUnchanged).IsTrue();
    }

    /// <summary>Fractional DPI conversion rounds inward and keeps native bounds ordered.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task TrackingConversionRoundsAndSaturates()
    {
        const double fractionalMinimum = 100.1;
        const double fractionalMaximum = 200.9;
        const double dpiScale = 1.25;
        const int roundedMinimum = 126;
        const int roundedMaximum = 251;
        var minimum = 50;
        var maximum = 1000;
        WindowsWindow.ApplyTrackSize(ref minimum, ref maximum, fractionalMinimum, fractionalMaximum, dpiScale);
        await Assert.That(minimum).IsEqualTo(roundedMinimum);
        await Assert.That(maximum).IsEqualTo(roundedMaximum);

        WindowsWindow.ApplyTrackSize(ref minimum, ref maximum, double.PositiveInfinity, 1, dpiScale);
        await Assert.That(minimum).IsEqualTo(int.MaxValue);
        await Assert.That(maximum).IsEqualTo(int.MaxValue);
    }

    /// <summary>Changing limits immediately constrains the outer rectangle without moving or activating the window.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ConstraintChangesResizeNormalWindow()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnlyReason);
        }

        var result = await Task.Run(ObserveConstraintResizing);
        await Assert.That(result.Larger.Width).IsEqualTo((int)Math.Ceiling(LargerWidth * result.Scale));
        await Assert.That(result.Larger.Height).IsEqualTo((int)Math.Ceiling(LargerHeight * result.Scale));
        await Assert.That(result.Smaller.Width).IsEqualTo((int)Math.Floor(SmallerWidth * result.Scale));
        await Assert.That(result.Smaller.Height).IsEqualTo((int)Math.Floor(SmallerHeight * result.Scale));
        await Assert.That(result.Larger.Left).IsEqualTo(result.Before.Left);
        await Assert.That(result.Larger.Top).IsEqualTo(result.Before.Top);
        await Assert.That(result.Smaller.Left).IsEqualTo(result.Before.Left);
        await Assert.That(result.Smaller.Top).IsEqualTo(result.Before.Top);
        await Assert.That(result.WithinLimits).IsEqualTo(result.Smaller);
        await Assert.That(result.ActiveUnchanged).IsTrue();
        await Assert.That(result.PreviousUnchanged).IsTrue();
    }

    /// <summary>Requested outer sizes use the current DPI and retain position, activation and the other dimension.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task RequestedOuterSizeRespectsDpiAndConstraints()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnlyReason);
        }

        var result = await Task.Run(ObserveRequestedResizing);
        await Assert.That(result.WidthOnly.Width).IsEqualTo((int)Math.Round(RequestedWidth * result.Scale));
        await Assert.That(result.WidthOnly.Height).IsEqualTo(result.Before.Height);
        await Assert.That(result.Constrained.Width).IsEqualTo((int)Math.Floor(RequestedMaximum * result.Scale));
        await Assert.That(result.Constrained.Height).IsEqualTo((int)Math.Ceiling(RequestedMinimum * result.Scale));
        await Assert.That(result.Constrained.Left).IsEqualTo(result.Before.Left);
        await Assert.That(result.Constrained.Top).IsEqualTo(result.Before.Top);
        await Assert.That(result.ActiveUnchanged).IsTrue();
        await Assert.That(result.PreviousUnchanged).IsTrue();
    }

    /// <summary>Changing limits leaves minimized and maximized windows in their current state and rectangle.</summary>
    /// <param name="showCommand">The Win32 minimize or maximize command.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(MinimizeCommand)]
    [Arguments(3)]
    public async Task ConstraintChangesPreserveNonNormalWindow(int showCommand)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnlyReason);
        }

        var result = await Task.Run(() => ObserveNonNormalWindow(showCommand));
        await Assert.That(result.StateBefore).IsNotEqualTo(0);
        await Assert.That(result.StateAfter).IsNotEqualTo(0);
        await Assert.That(result.After).IsEqualTo(result.Before);
    }

    /// <summary>Measures independent and constrained outer-size requests.</summary>
    /// <returns>The resulting geometry and window relationships.</returns>
    private static RequestedResizeObservation ObserveRequestedResizing()
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Requested size"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        const int left = 120;
        const int top = 140;
        const int initialSize = 450;
        _ = UnsafeNativeMethods.SetWindowPos(handle, 0, left, top, initialSize, initialSize, Win32.SwpNoZOrder | Win32.SwpNoActivate);
        backend.SetSizeConstraints(identity, RequestedMinimum, RequestedMinimum, RequestedMaximum, RequestedMaximum);
        var before = GetRect(handle);
        var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
        var activeBefore = UnsafeNativeMethods.GetActiveWindow();
        const uint previousWindow = 3;
        var previousBefore = UnsafeNativeMethods.GetWindow(handle, previousWindow);
        backend.SetRequestedSize(identity, RequestedWidth, double.NaN);
        var widthOnly = GetRect(handle);
        const int oversizedWidth = 1000;
        const int undersizedHeight = 100;
        backend.SetRequestedSize(identity, oversizedWidth, undersizedHeight);
        backend.SetRequestedSize(ulong.MaxValue, undersizedHeight, undersizedHeight);
        return new(before, widthOnly, GetRect(handle), scale, activeBefore == UnsafeNativeMethods.GetActiveWindow(), previousBefore == UnsafeNativeMethods.GetWindow(handle, previousWindow));
    }

    /// <summary>Measures the window as its constraints grow and shrink.</summary>
    /// <returns>The resulting geometry and window relationships.</returns>
    private static ResizeObservation ObserveConstraintResizing()
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Resize constraints"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        const int left = 120;
        const int top = 140;
        const int width = 450;
        const int height = 350;
        _ = UnsafeNativeMethods.SetWindowPos(handle, 0, left, top, width, height, Win32.SwpNoZOrder | Win32.SwpNoActivate);
        var before = GetRect(handle);
        var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
        var activeBefore = UnsafeNativeMethods.GetActiveWindow();
        const uint previousWindow = 3;
        var previousBefore = UnsafeNativeMethods.GetWindow(handle, previousWindow);
        backend.SetSizeConstraints(identity, LargerWidth, LargerHeight, double.PositiveInfinity, double.PositiveInfinity);
        var larger = GetRect(handle);
        backend.SetSizeConstraints(identity, 0, 0, SmallerWidth, SmallerHeight);
        var smaller = GetRect(handle);
        const int relaxedMaximum = 800;
        backend.SetSizeConstraints(identity, 0, 0, relaxedMaximum, relaxedMaximum);
        return new(before, larger, smaller, GetRect(handle), scale, activeBefore == UnsafeNativeMethods.GetActiveWindow(), previousBefore == UnsafeNativeMethods.GetWindow(handle, previousWindow));
    }

    /// <summary>Measures a minimized or maximized window while its limits change.</summary>
    /// <param name="showCommand">The Win32 minimize or maximize command.</param>
    /// <returns>The resulting geometry and state.</returns>
    private static NonNormalObservation ObserveNonNormalWindow(int showCommand)
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Non-normal constraints"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        _ = UnsafeNativeMethods.ShowWindow(handle, showCommand);
        var before = GetRect(handle);
        var stateBefore = showCommand == MinimizeCommand ? UnsafeNativeMethods.IsIconic(handle) : UnsafeNativeMethods.IsZoomed(handle);
        const int minimum = 1000;
        const int maximum = 1100;
        backend.SetSizeConstraints(identity, minimum, minimum, maximum, maximum);
        var stateAfter = showCommand == MinimizeCommand ? UnsafeNativeMethods.IsIconic(handle) : UnsafeNativeMethods.IsZoomed(handle);
        return new(before, GetRect(handle), stateBefore, stateAfter);
    }

    /// <summary>Gets the native outer rectangle.</summary>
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

    /// <summary>Sends tracking messages with known native defaults on the window's thread.</summary>
    /// <returns>The native observations.</returns>
    private static Observation ObserveTrackingLimits()
    {
        using var backend = new WindowsNativeWindowBackend();
        var identity = backend.CreateHidden("Size constraints"u8, InitialWidth, InitialHeight);
        var handle = backend.GetWindowHandle(identity);
        var initial = Query(handle);
        backend.SetSizeConstraints(identity, MinWidth, MinHeight, MaxWidth, MaxHeight);
        var constrained = Query(handle);
        const int updatedMaxHeight = 100;
        backend.SetSizeConstraints(identity, 0, UpdatedMinHeight, double.PositiveInfinity, updatedMaxHeight);
        var updated = Query(handle);
        const int invalidMaximum = 2;
        backend.SetSizeConstraints(ulong.MaxValue, 1, 1, invalidMaximum, invalidMaximum);
        return new(initial, constrained, updated, UnsafeNativeMethods.GetDpiForWindow(handle), handle == backend.GetWindowHandle(identity));
    }

    /// <summary>Sends a tracking message with representative Windows defaults.</summary>
    /// <param name="handle">The native window.</param>
    /// <returns>The resulting tracking information.</returns>
    private static unsafe NativeMinMaxInfo Query(nint handle)
    {
        const int screenWidth = 1920;
        const int screenHeight = 1080;
        const int maximizedOffset = -8;
        const int minimumWidth = 80;
        const int minimumHeight = 60;
        const int maximumWidth = 3000;
        const int maximumHeight = 2000;
        var info = new NativeMinMaxInfo
        {
            MaxSize = new NativePoint { X = screenWidth, Y = screenHeight },
            MaxPosition = new NativePoint { X = maximizedOffset, Y = maximizedOffset },
            MinTrackSize = new NativePoint { X = minimumWidth, Y = minimumHeight },
            MaxTrackSize = new NativePoint { X = maximumWidth, Y = maximumHeight },
        };
        _ = UnsafeNativeMethods.SendMessage(handle, Win32.WmGetMinMaxInfo, 0, (nint)(&info));
        return info;
    }

    /// <summary>The measurements from the native window.</summary>
    /// <param name="Initial">The default tracking information.</param>
    /// <param name="Constrained">The first requested limits.</param>
    /// <param name="Updated">The replacement limits.</param>
    /// <param name="Dpi">The window DPI.</param>
    /// <param name="HandleUnchanged">Whether the native handle remained unchanged.</param>
    private sealed record Observation(NativeMinMaxInfo Initial, NativeMinMaxInfo Constrained, NativeMinMaxInfo Updated, uint Dpi, bool HandleUnchanged);

    /// <summary>Geometry and window relationships before and after constraint changes.</summary>
    /// <param name="Before">The initial rectangle.</param>
    /// <param name="Larger">The rectangle after increasing the minimum.</param>
    /// <param name="Smaller">The rectangle after reducing the maximum.</param>
    /// <param name="WithinLimits">The rectangle after relaxing the maximum.</param>
    /// <param name="Scale">The window DPI scale.</param>
    /// <param name="ActiveUnchanged">Whether the active window remained unchanged.</param>
    /// <param name="PreviousUnchanged">Whether the previous window remained unchanged.</param>
    private sealed record ResizeObservation(
        NativeRect Before,
        NativeRect Larger,
        NativeRect Smaller,
        NativeRect WithinLimits,
        double Scale,
        bool ActiveUnchanged,
        bool PreviousUnchanged);

    /// <summary>Geometry and window relationships after requested size changes.</summary>
    /// <param name="Before">The initial rectangle.</param>
    /// <param name="WidthOnly">The rectangle after updating only the width.</param>
    /// <param name="Constrained">The rectangle after requesting dimensions outside the limits.</param>
    /// <param name="Scale">The window DPI scale.</param>
    /// <param name="ActiveUnchanged">Whether the active window remained unchanged.</param>
    /// <param name="PreviousUnchanged">Whether the previous window remained unchanged.</param>
    private sealed record RequestedResizeObservation(NativeRect Before, NativeRect WidthOnly, NativeRect Constrained, double Scale, bool ActiveUnchanged, bool PreviousUnchanged);

    /// <summary>Geometry and state of a minimized or maximized window.</summary>
    /// <param name="Before">The initial rectangle.</param>
    /// <param name="After">The rectangle after changing the limits.</param>
    /// <param name="StateBefore">The initial window state.</param>
    /// <param name="StateAfter">The window state after changing the limits.</param>
    private sealed record NonNormalObservation(NativeRect Before, NativeRect After, int StateBefore, int StateAfter);
}
