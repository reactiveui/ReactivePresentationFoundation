// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Tests;

/// <summary>Verifies that the backdrop and the dark title bar of a framework window reach the native backend through the host.</summary>
[NotInParallel]
public sealed class WindowBackdropHostTests
{
    /// <summary>The number of backdrop requests the check makes.</summary>
    private const int BackdropRequests = 2;

    /// <summary>A backdrop set on an open window reaches the backend, and an unsupported one is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BackdropReachesTheBackend()
    {
        var backend = new PlacementWindowBackend { Unsupported = WindowBackdropKind.TabbedWindow };
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window();
        bool main;
        bool tabbed;
        bool supportedTabbed;
        try
        {
            window.Show();
            var host = (IWindowBackdropHost)window.NativeHost!;
            supportedTabbed = host.IsBackdropSupported(WindowBackdropKind.TabbedWindow);
            main = host.SetBackdrop(WindowBackdropKind.MainWindow);
            tabbed = host.SetBackdrop(WindowBackdropKind.TabbedWindow);
            _ = host.SetImmersiveDarkMode(useDarkMode: true);
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        using (Assert.Multiple())
        {
            await Assert.That(supportedTabbed).IsFalse();
            await Assert.That(main).IsTrue();
            await Assert.That(tabbed).IsFalse();
            await Assert.That(backend.Backdrops.Count).IsEqualTo(BackdropRequests);
            await Assert.That(backend.Backdrops[0]).IsEqualTo(WindowBackdropKind.MainWindow);
            await Assert.That(backend.DarkModes.Count).IsEqualTo(1);
            await Assert.That(backend.DarkModes[0]).IsTrue();
        }
    }

    /// <summary>Creates the window host over the backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class Factory(PlacementWindowBackend backend) : IPresentationHostFactory
    {
        /// <inheritdoc />
        public IWindowHost Create(Window window) => new PlatformWpfWindow(window, backend);
    }
}
