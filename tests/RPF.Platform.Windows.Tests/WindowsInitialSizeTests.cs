// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks initial managed and native dimensions against genuine WPF behavior.</summary>
[NotInParallel]
public sealed class WindowsInitialSizeTests
{
    /// <summary>The reason these tests require Windows.</summary>
    private const string WindowsOnly = "The Win32 backend runs only on Windows.";

    /// <summary>The requested initial width in device-independent units.</summary>
    private const double RequestedWidth = 720;

    /// <summary>The requested initial height in device-independent units.</summary>
    private const double RequestedHeight = 780;

    /// <summary>The content width in device-independent units.</summary>
    private const double ContentWidth = 300;

    /// <summary>The content height in device-independent units.</summary>
    private const double ContentHeight = 200;

    /// <summary>The minimum outer width for the content-sizing constraint case.</summary>
    private const double MinimumWidth = 500;

    /// <summary>Ensuring a handle applies explicit dimensions to the outer window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnsureHandleUsesExplicitOuterDimensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
        }

        var result = await Task.Run(static () => Observe(prepared: true));
        await Assert.That(result.OuterWidth).IsEqualTo(RequestedWidth).Within(1);
        await Assert.That(result.OuterHeight).IsEqualTo(RequestedHeight).Within(1);
        await Assert.That(result.Width).IsEqualTo(RequestedWidth).Within(1);
        await Assert.That(result.Height).IsEqualTo(RequestedHeight).Within(1);
    }

    /// <summary>Showing directly applies explicit dimensions to the outer window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectShowUsesExplicitOuterDimensions()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
        }

        var result = await Task.Run(static () => Observe(prepared: false));
        await Assert.That(result.OuterWidth).IsEqualTo(RequestedWidth).Within(1);
        await Assert.That(result.OuterHeight).IsEqualTo(RequestedHeight).Within(1);
        await Assert.That(result.Width).IsEqualTo(RequestedWidth).Within(1);
        await Assert.That(result.Height).IsEqualTo(RequestedHeight).Within(1);
    }

    /// <summary>Content sizing preserves client dimensions and publishes outer dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeToContentUsesClientContentAndOuterProperties()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
        }

        var result = await Task.Run(static () => ObserveContentSize(constrained: false));
        await Assert.That(result.ClientWidth).IsEqualTo(ContentWidth).Within(1);
        await Assert.That(result.ClientHeight).IsEqualTo(ContentHeight).Within(1);
        await Assert.That(result.Width).IsEqualTo(result.OuterWidth).Within(1);
        await Assert.That(result.Height).IsEqualTo(result.OuterHeight).Within(1);
    }

    /// <summary>Content sizing applies the minimum to the outer window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SizeToContentMinimumConstrainsOuterWidth()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
        }

        var result = await Task.Run(static () => ObserveContentSize(constrained: true));
        await Assert.That(result.OuterWidth).IsEqualTo(MinimumWidth).Within(1);
        await Assert.That(result.ClientWidth).IsLessThan(result.OuterWidth);
        await Assert.That(result.Width).IsEqualTo(result.OuterWidth).Within(1);
    }

    /// <summary>A content-sized axis preserves the other outer dimension and its sizing mode.</summary>
    /// <param name="mode">The axis that follows the content.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SizeToContent.Width)]
    [Arguments(SizeToContent.Height)]
    public async Task OneAxisSizeToContentKeepsModeAndOtherDimension(SizeToContent mode)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
        }

        var result = await Task.Run(() => ObserveAxisSize(mode));
        await Assert.That(result.Mode).IsEqualTo(mode);
        if (mode == SizeToContent.Width)
        {
            await Assert.That(result.ClientWidth).IsEqualTo(ContentWidth).Within(1);
            await Assert.That(result.OuterHeight).IsEqualTo(RequestedHeight).Within(1);
        }
        else
        {
            await Assert.That(result.ClientHeight).IsEqualTo(ContentHeight).Within(1);
            await Assert.That(result.OuterWidth).IsEqualTo(RequestedWidth).Within(1);
        }
    }

    /// <summary>Measures one-axis content sizing.</summary>
    /// <param name="mode">The axis that follows content.</param>
    /// <returns>The sizing mode and native dimensions.</returns>
    private static unsafe AxisObservation ObserveAxisSize(SizeToContent mode)
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        var window = new Window
        {
            Width = RequestedWidth,
            Height = RequestedHeight,
            SizeToContent = mode,
            ShowInTaskbar = false,
            Content = new Border { Width = ContentWidth, Height = ContentHeight },
        };
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            window.Show();
            var handle = new WindowInteropHelper(window).Handle;
            NativeRect outer = default;
            NativeRect client = default;
            if (UnsafeNativeMethods.GetWindowRect(handle, &outer) == 0 || UnsafeNativeMethods.GetClientRect(handle, &client) == 0)
            {
                throw new InvalidOperationException("Unable to read the window geometry.");
            }

            var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
            return new(window.SizeToContent, outer.Width / scale, outer.Height / scale, client.Width / scale, client.Height / scale);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Creates and measures a content-sized window on its owning thread.</summary>
    /// <param name="constrained">Whether a minimum outer width is requested.</param>
    /// <returns>The native client, outer and managed dimensions.</returns>
    private static unsafe ContentObservation ObserveContentSize(bool constrained)
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
        if (constrained)
        {
            window.MinWidth = MinimumWidth;
        }

        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            window.Show();
            var handle = new WindowInteropHelper(window).Handle;
            NativeRect outer = default;
            NativeRect client = default;
            if (UnsafeNativeMethods.GetWindowRect(handle, &outer) == 0 || UnsafeNativeMethods.GetClientRect(handle, &client) == 0)
            {
                throw new InvalidOperationException("Unable to read the window geometry.");
            }

            var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
            return new(window.Width, window.Height, outer.Width / scale, outer.Height / scale, client.Width / scale, client.Height / scale);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Creates and measures a window on its owning thread.</summary>
    /// <param name="prepared">Whether to prepare a handle before measuring.</param>
    /// <returns>The native and managed dimensions.</returns>
    private static unsafe Observation Observe(bool prepared)
    {
        using var backend = new WindowsNativeWindowBackend();
        var previousFactory = PresentationRuntime.HostFactory;
        var window = new Window { Width = RequestedWidth, Height = RequestedHeight, ShowInTaskbar = false };
        try
        {
            PresentationRuntime.HostFactory = new PlatformWpfBootstrap.RustPresentationHostFactory(backend);
            var helper = new WindowInteropHelper(window);
            if (prepared)
            {
                _ = helper.EnsureHandle();
            }
            else
            {
                window.Show();
            }

            var handle = helper.Handle;
            NativeRect bounds = default;
            if (UnsafeNativeMethods.GetWindowRect(handle, &bounds) == 0)
            {
                throw new InvalidOperationException("Unable to read the window bounds.");
            }

            var scale = UnsafeNativeMethods.GetDpiForWindow(handle) / Win32.DefaultDpi;
            return new(window.Width, window.Height, (bounds.Right - bounds.Left) / scale, (bounds.Bottom - bounds.Top) / scale);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previousFactory;
        }
    }

    /// <summary>Records managed and outer dimensions in device-independent units.</summary>
    /// <param name="Width">The managed width.</param>
    /// <param name="Height">The managed height.</param>
    /// <param name="OuterWidth">The outer width.</param>
    /// <param name="OuterHeight">The outer height.</param>
    private readonly record struct Observation(double Width, double Height, double OuterWidth, double OuterHeight);

    /// <summary>Records managed, outer and client dimensions.</summary>
    /// <param name="Width">The managed width.</param>
    /// <param name="Height">The managed height.</param>
    /// <param name="OuterWidth">The native outer width.</param>
    /// <param name="OuterHeight">The native outer height.</param>
    /// <param name="ClientWidth">The native client width.</param>
    /// <param name="ClientHeight">The native client height.</param>
    private readonly record struct ContentObservation(double Width, double Height, double OuterWidth, double OuterHeight, double ClientWidth, double ClientHeight);

    /// <summary>Records the result of a one-axis content sizing request.</summary>
    /// <param name="Mode">The active sizing mode.</param>
    /// <param name="OuterWidth">The native outer width.</param>
    /// <param name="OuterHeight">The native outer height.</param>
    /// <param name="ClientWidth">The native client width.</param>
    /// <param name="ClientHeight">The native client height.</param>
    private readonly record struct AxisObservation(SizeToContent Mode, double OuterWidth, double OuterHeight, double ClientWidth, double ClientHeight);
}
