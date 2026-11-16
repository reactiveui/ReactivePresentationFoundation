// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies the chrome of a window reaches the native window when it is created and when it changes, and that transparent windows keep their alpha.</summary>
[NotInParallel]
public sealed class WindowChromeHostTests
{
    /// <summary>The offset of the alpha byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The number of chrome properties the test changes after the window opened.</summary>
    private const int ChangedProperties = 3;

    /// <summary>The offset of the red byte in a pixel of blue, green, red and alpha bytes.</summary>
    private const int RedOffset = 2;

    /// <summary>The alpha of the translucent background.</summary>
    private const byte TranslucentAlpha = 128;

    /// <summary>The opaque alpha.</summary>
    private const byte OpaqueAlpha = 255;

    /// <summary>The chrome of the window that is created with a transparent surface.</summary>
    private static readonly NativeWindowChrome TransparentChrome = new(WindowStyle.None, ResizeMode.NoResize, false, true);

    /// <summary>The chrome that the window has after its properties changed.</summary>
    private static readonly NativeWindowChrome ToolChrome = new(WindowStyle.ToolWindow, ResizeMode.CanMinimize, false, false);

    /// <summary>The window is created with the chrome of its properties, hidden so that it can be placed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowIsCreatedWithItsChrome()
    {
        var backend = new PlacementWindowBackend();
        var window = new Window { WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, AllowsTransparency = true };
        _ = Show(window, backend);
        await Assert.That(backend.Created.Count).IsEqualTo(1);
        await Assert.That(backend.Created[0].Chrome).IsEqualTo(TransparentChrome);
        await Assert.That(backend.Created[0].Hidden).IsTrue();
    }

    /// <summary>A change of the border style, the resize mode or the taskbar setting after the window opened reaches the native window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChromeChangesReachTheNativeWindow()
    {
        var backend = new PlacementWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window();
        try
        {
            window.Show();
            window.WindowStyle = WindowStyle.ToolWindow;
            window.ResizeMode = ResizeMode.CanMinimize;
            window.ShowInTaskbar = false;
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(backend.Chromes.Count).IsEqualTo(ChangedProperties);
        await Assert.That(backend.Chromes[^1]).IsEqualTo(ToolChrome);
    }

    /// <summary>A transparent window keeps the alpha of its content in the frame that it presents, with premultiplied colour.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TransparentWindowPresentsPremultipliedAlpha()
    {
        var backend = new PlacementWindowBackend();
        _ = Show(Translucent(), backend);
        await Assert.That(backend.LastFrame![AlphaOffset]).IsEqualTo(TranslucentAlpha);
        await Assert.That(backend.LastFrame[RedOffset]).IsEqualTo(TranslucentAlpha);
    }

    /// <summary>Creates a window with a translucent red background.</summary>
    /// <returns>The window.</returns>
    private static Window Translucent() => new()
    {
        WindowStyle = WindowStyle.None,
        AllowsTransparency = true,
        Background = new SolidColorBrush(Color.FromArgb(TranslucentAlpha, OpaqueAlpha, 0, 0)),
    };

    /// <summary>Shows a window over a backend and returns what the backend saw.</summary>
    /// <param name="window">The window.</param>
    /// <param name="backend">The backend.</param>
    /// <returns>The requests the backend received.</returns>
    private static List<string> Show(Window window, PlacementWindowBackend backend)
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        try
        {
            window.Show();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        return backend.Log;
    }

    /// <summary>Creates the window host over the backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class Factory(PlacementWindowBackend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }
}
