// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the WPF window properties, events and dialog members.</summary>
[NotInParallel]
public sealed class WindowParityTests
{
    /// <summary>A sample location used by the tests.</summary>
    private const double SampleLocation = 40;

    /// <summary>A location value that is not defined.</summary>
    private const WindowStartupLocation InvalidLocation = (WindowStartupLocation)99;

    /// <summary>Verifies the WPF default property values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var window = new Window();

        await Assert.That(window.Title).IsEqualTo(string.Empty);
        await Assert.That(window.WindowStyle).IsEqualTo(WindowStyle.SingleBorderWindow);
        await Assert.That(window.ResizeMode).IsEqualTo(ResizeMode.CanResize);
        await Assert.That(window.ShowInTaskbar).IsTrue();
        await Assert.That(window.ShowActivated).IsTrue();
        await Assert.That(window.AllowsTransparency).IsFalse();
        await Assert.That(window.IsActive).IsFalse();
        await Assert.That(window.WindowStartupLocation).IsEqualTo(WindowStartupLocation.Manual);
        await Assert.That(double.IsNaN(window.Left)).IsTrue();
    }

    /// <summary>Verifies a location change raises its event, and that a state set before the window is shown raises none, as in WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LocationAndStateChangesRaiseEvents()
    {
        var window = new Window();
        var locations = 0;
        var states = 0;
        window.LocationChanged += (_, _) => locations++;
        window.StateChanged += (_, _) => states++;

        window.Left = SampleLocation;
        window.WindowState = WindowState.Maximized;

        await Assert.That(locations).IsEqualTo(1);
        await Assert.That(states).IsEqualTo(0);
        await Assert.That(window.WindowState).IsEqualTo(WindowState.Maximized);
    }

    /// <summary>Verifies the invalid-use exceptions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidUseIsRejected()
    {
        var window = new Window();

        await Assert.That(() => window.DialogResult = true).Throws<InvalidOperationException>();
        await Assert.That(static () => Window.GetWindow(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => window.WindowStartupLocation = InvalidLocation).Throws<InvalidEnumArgumentException>();
        await Assert.That(window.Activate()).IsFalse();
    }

    /// <summary>Verifies an element resolves its containing window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetWindowFindsContainingWindow()
    {
        var window = new Window();
        var button = new Button();
        window.Content = button;

        await Assert.That(Window.GetWindow(button)).IsSameReferenceAs(window);
        await Assert.That(Window.GetWindow(new Button())).IsNull();
    }

    /// <summary>Verifies ShowDialog returns the assigned dialog result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowDialogReturnsDialogResult()
    {
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new HostFactory();
        try
        {
            var window = new Window();
            var rendered = 0;
            window.ContentRendered += (_, _) => rendered++;
            _ = window.Dispatcher.BeginInvoke(() => window.DialogResult = true);

            var result = window.ShowDialog();

            await Assert.That(result.GetValueOrDefault()).IsTrue();
            await Assert.That(rendered).IsEqualTo(1);
        }
        finally
        {
            PresentationRuntime.HostFactory = previous;
        }
    }

    /// <summary>Creates fixture hosts.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host();
    }

    /// <summary>A minimal host.</summary>
    private sealed class Host : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }
}
