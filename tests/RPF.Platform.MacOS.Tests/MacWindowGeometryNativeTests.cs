// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using CoreGraphics;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Checks the bounds, the limits and the states of WPF windows against the Cocoa window.</summary>
[NotInParallel]
public sealed class MacWindowGeometryNativeTests
{
    /// <summary>The requested left edge.</summary>
    private const double Left = 140;

    /// <summary>The requested top edge.</summary>
    private const double Top = 120;

    /// <summary>The requested outer width.</summary>
    private const double Width = 420;

    /// <summary>The requested outer height.</summary>
    private const double Height = 310;

    /// <summary>A window opens at its requested bounds in each state, and restoring it brings those bounds back.</summary>
    /// <param name="state">The state the window opens in.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(WindowState.Normal)]
    [Arguments(WindowState.Maximized)]
    [Arguments(WindowState.Minimized)]
    public async Task InitialBoundsSurviveEveryState(WindowState state)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            var window = new Window { Title = "Bounds", Left = Left, Top = Top, Width = Width, Height = Height, WindowState = state };
            try
            {
                var native = WpfSession.Show(window);
                var reached = WpfSession.PumpUntil(() => IsIn(native, state));
                var restore = window.RestoreBounds;
                window.WindowState = WindowState.Normal;
                var restored = WpfSession.PumpUntil(() => IsIn(native, WindowState.Normal));
                WpfSession.Pump();
                return (reached, restore, restored, Frame: TopLeftFrame(native), window.WindowState);
            }
            finally
            {
                window.Close();
            }
        });

        var expected = new Rect(Left, Top, Width, Height);
        await Assert.That(result.reached).IsTrue();
        await Assert.That(result.restore).IsEqualTo(expected);
        await Assert.That(result.restored).IsTrue();
        await Assert.That(result.Frame).IsEqualTo(expected);
        await Assert.That(result.WindowState).IsEqualTo(WindowState.Normal);
    }

    /// <summary>Bounds that change while the window is maximized apply when it is restored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundsSetWhileMaximizedApplyOnRestore()
    {
        const double Moved = 25;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var window = new Window { Title = "Moved", Left = Left, Top = Top, Width = Width, Height = Height };
            try
            {
                var native = WpfSession.Show(window);
                window.WindowState = WindowState.Maximized;
                var zoomed = WpfSession.PumpUntil(() => native.IsZoomed);
                window.Left = Left + Moved;
                window.Top = Top + Moved;
                WpfSession.Pump();
                var stayed = native.IsZoomed;
                window.WindowState = WindowState.Normal;
                _ = WpfSession.PumpUntil(() => !native.IsZoomed);
                WpfSession.Pump();
                return (zoomed, stayed, Frame: TopLeftFrame(native));
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.zoomed).IsTrue();
        await Assert.That(result.stayed).IsTrue();
        await Assert.That(result.Frame).IsEqualTo(new(Left + Moved, Top + Moved, Width, Height));
    }

    /// <summary>The limits of a window bound its first size, its Cocoa limits and later changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LimitsBoundTheInitialAndLaterSizes()
    {
        const double Minimum = 300;
        const double Maximum = 500;
        const double TooSmall = 100;
        const double TooLarge = 900;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var window = new Window { Title = "Limits", Left = Left, Top = Top, Width = TooLarge, Height = TooSmall, MinHeight = Minimum, MaxWidth = Maximum };
            try
            {
                var native = WpfSession.Show(window);
                var first = TopLeftFrame(native);
                var limits = (Min: (double)native.MinSize.Height, Max: (double)native.MaxSize.Width);
                window.MinWidth = Maximum - 1;
                window.Width = TooSmall;
                WpfSession.Pump();
                var narrow = TopLeftFrame(native);
                window.MinHeight = Minimum + 1;
                WpfSession.Pump();
                return (first, limits, narrow, raised: TopLeftFrame(native));
            }
            finally
            {
                window.Close();
            }
        });

        await Assert.That(result.first).IsEqualTo(new(Left, Top, Maximum, Minimum));
        await Assert.That(result.limits).IsEqualTo((Minimum, Maximum));
        await Assert.That(result.narrow.Width).IsEqualTo(Maximum - 1);
        await Assert.That(result.raised.Height).IsEqualTo(Minimum + 1);
        await Assert.That(result.raised.TopLeft).IsEqualTo(new(Left, Top));
    }

    /// <summary>A window without resizing reports the state it has, although Cocoa calls such windows zoomed when they fill their screen.</summary>
    /// <param name="mode">The resize mode.</param>
    /// <param name="style">The window style.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ResizeMode.NoResize, WindowStyle.SingleBorderWindow)]
    [Arguments(ResizeMode.NoResize, WindowStyle.None)]
    [Arguments(ResizeMode.CanMinimize, WindowStyle.SingleBorderWindow)]
    [Arguments(ResizeMode.CanResize, WindowStyle.ToolWindow)]
    public async Task FixedWindowsStartNormalAndMaximize(ResizeMode mode, WindowStyle style)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            var window = new Window { Title = "Fixed", Left = Left, Top = Top, Width = Width, Height = Height, ResizeMode = mode, WindowStyle = style };
            try
            {
                var native = WpfSession.Show(window);
                var first = (window.WindowState, Frame: TopLeftFrame(native));
                window.WindowState = WindowState.Maximized;
                WpfSession.Pump();
                var large = (window.WindowState, Frame: TopLeftFrame(native));
                window.WindowState = WindowState.Normal;
                WpfSession.Pump();
                return (first, large, last: (window.WindowState, Frame: TopLeftFrame(native)));
            }
            finally
            {
                window.Close();
            }
        });

        var expected = (WindowState.Normal, new Rect(Left, Top, Width, Height));
        await Assert.That(result.first).IsEqualTo(expected);
        await Assert.That(result.large.WindowState).IsEqualTo(WindowState.Maximized);
        await Assert.That(result.large.Frame.Width).IsGreaterThan(Width);
        await Assert.That(result.last).IsEqualTo(expected);
    }

    /// <summary>A resizable Cocoa window has no border beside its content, so the resize border stays the portable size that custom chrome uses.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResizableFrameAddsNoBorder()
    {
        const double PortableBorder = 4;
        var result = await AppKitThread.RunAsync(static () =>
        {
            _ = WpfSession.Application;
            var content = new CGRect(0, 0, Width, Height);
            var resizable = NSWindow.FrameRectFor(content, NSWindowStyle.Titled | NSWindowStyle.Resizable);
            var borderless = NSWindow.FrameRectFor(content, NSWindowStyle.Resizable);
            return (Side: (double)resizable.Width - Width, Bottom: (double)(content.Y - resizable.Y), Borderless: borderless == content,
                Horizontal: SystemParameters.ResizeFrameHorizontalBorderHeight, Vertical: SystemParameters.ResizeFrameVerticalBorderWidth);
        });

        await Assert.That(result.Side).IsEqualTo(0);
        await Assert.That(result.Bottom).IsEqualTo(0);
        await Assert.That(result.Borderless).IsTrue();
        await Assert.That(result.Horizontal).IsEqualTo(PortableBorder);
        await Assert.That(result.Vertical).IsEqualTo(PortableBorder);
    }

    /// <summary>Converts the frame of a Cocoa window to the coordinates of WPF.</summary>
    /// <param name="window">The Cocoa window.</param>
    /// <returns>The outer bounds.</returns>
    private static Rect TopLeftFrame(NSWindow window)
    {
        CGRect frame = window.Frame;
        return new(frame.X, MacWindow.PrimaryScreenHeight() - frame.Y - frame.Height, frame.Width, frame.Height);
    }

    /// <summary>Checks the native state of a window.</summary>
    /// <param name="window">The Cocoa window.</param>
    /// <param name="state">The expected state.</param>
    /// <returns>Whether the window is in the state.</returns>
    private static bool IsIn(NSWindow window, WindowState state) => state switch
    {
        WindowState.Minimized => window.IsMiniaturized,
        WindowState.Maximized => window.IsZoomed && !window.IsMiniaturized,
        _ => !window.IsMiniaturized && !window.IsZoomed,
    };
}
