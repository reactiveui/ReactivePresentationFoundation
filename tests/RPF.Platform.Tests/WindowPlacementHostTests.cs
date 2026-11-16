// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Verifies the startup position, the show request, the icon and the client size reach the native window in the right order.</summary>
[NotInParallel]
public sealed class WindowPlacementHostTests
{
    /// <summary>The left edge a test window asks for.</summary>
    private const double AskedLeft = 40;

    /// <summary>The top edge a test window asks for.</summary>
    private const double AskedTop = 30;

    /// <summary>The width of the client area a test asks for.</summary>
    private const double AskedClientWidth = 200;

    /// <summary>The height of the client area a test asks for.</summary>
    private const double AskedClientHeight = 100;

    /// <summary>The width of the icon image in pixels.</summary>
    private const int IconWidth = 2;

    /// <summary>The height of the icon image in pixels.</summary>
    private const int IconHeight = 1;

    /// <summary>The bounds of the owner of a window.</summary>
    private static readonly NativeWindowBounds OwnerBounds = new(100, 100, 600, 400, 590, 370);

    /// <summary>The pixels of an icon image of two pixels, in red, green, blue and alpha order.</summary>
    private static readonly byte[] IconRgba = [10, 20, 30, 255, 40, 50, 60, 128];

    /// <summary>The same pixels in blue, green, red and alpha order.</summary>
    private static readonly byte[] IconBgra = [30, 20, 10, 255, 60, 50, 40, 128];

    /// <summary>The outer size a client size of 200 by 100 needs with the frame of a new test window, which is 10 by 30.</summary>
    private static readonly Size OuterSize = new(210, 130);

    /// <summary>Verifies Left and Top are sent before the window is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LeftAndTopArePlacedBeforeTheWindowIsShown()
    {
        var log = Show(new() { Left = AskedLeft, Top = AskedTop }, new());
        await Assert.That(string.Join(";", log)).IsEqualTo("create hidden;position 40,30;show activated");
    }

    /// <summary>Verifies CenterScreen centers the window in the work area of the monitor that holds the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterScreenUsesTheMonitorOfThePointer()
    {
        var log = Show(new() { WindowStartupLocation = WindowStartupLocation.CenterScreen }, new());
        await Assert.That(string.Join(";", log)).IsEqualTo("create hidden;position 350,320;show activated");
    }

    /// <summary>Verifies a manual startup location without Left and Top leaves the position to the system.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManualWithoutPositionLeavesItToTheSystem()
    {
        var log = Show(new(), new());
        await Assert.That(string.Join(";", log)).IsEqualTo("create hidden;show activated");
    }

    /// <summary>Verifies a window that does not take activation is shown without it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowActivatedFalseShowsWithoutActivation()
    {
        var log = Show(new() { ShowActivated = false }, new());
        await Assert.That(string.Join(";", log)).IsEqualTo("create hidden;show not activated");
    }

    /// <summary>Verifies the icon of the window is sent to the native window after the window is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IconIsSentWhenTheWindowOpens()
    {
        var backend = new PlacementWindowBackend();
        var icon = new RgbaBitmapSource(IconWidth, IconHeight, IconRgba);
        _ = Show(new() { Icon = icon }, backend);
        await Assert.That(string.Join(";", backend.Log)).IsEqualTo("create hidden;show activated;icon 2x1");
        await Assert.That(backend.LastIcon!.SequenceEqual(IconBgra)).IsTrue();
    }

    /// <summary>Verifies a window centered over its owner is placed over the bounds of the owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CenterOwnerUsesTheBoundsOfTheOwner()
    {
        var backend = new PlacementWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var owner = new Window();
        var window = new Window { WindowStartupLocation = WindowStartupLocation.CenterOwner };
        try
        {
            owner.Show();
            backend.Bounds[1] = OwnerBounds;
            window.Owner = owner;
            window.Show();
        }
        finally
        {
            window.Close();
            owner.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(backend.Log.Contains("position 250,200")).IsTrue();
    }

    /// <summary>Verifies a client size request adds the size of the frame, so that the client area gets the requested size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClientSizeRequestAddsTheFrame()
    {
        var backend = new PlacementWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        var factory = new Factory(backend);
        PresentationRuntime.HostFactory = factory;
        var window = new Window();
        try
        {
            window.Show();
            ((IWindowPlacementHost)factory.Host!).RequestNativeClientSize(AskedClientWidth, AskedClientHeight);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(backend.SizeRequests[^1]).IsEqualTo(OuterSize);
    }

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
        /// <summary>Gets the host that was created last.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Host = new(window, backend);
    }
}
