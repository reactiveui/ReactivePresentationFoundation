// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace RPF.Platform.Tests;

/// <summary>Verifies the window state and the window move reach the native window and come back from it.</summary>
[NotInParallel]
public sealed class WindowStateHostTests
{
    /// <summary>Setting the window state asks the operating system, and an equal state is not asked twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WindowStateChangeReachesTheBackend()
    {
        var backend = new ScriptedWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window();
        try
        {
            window.Show();
            window.WindowState = WindowState.Maximized;
            window.WindowState = WindowState.Minimized;
            window.WindowState = WindowState.Normal;
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(string.Join(",", backend.RequestedStates)).IsEqualTo("Maximized,Minimized,Normal");
    }

    /// <summary>A state set before the window is shown is applied when the native window exists.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateSetBeforeShowIsApplied()
    {
        var backend = new ScriptedWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window { WindowState = WindowState.Maximized };
        try
        {
            window.Show();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(string.Join(",", backend.RequestedStates)).IsEqualTo("Maximized");
    }

    /// <summary>A state change made by the operating system updates the property once and raises the state event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StateChangedByTheOperatingSystemUpdatesTheProperty()
    {
        var backend = new ScriptedWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window();
        var events = 0;
        window.StateChanged += (_, _) => events++;
        WindowState state;
        try
        {
            window.Show();
            backend.NativeState = WindowState.Maximized;
            var pump = typeof(Window).GetMethod("PumpHost", BindingFlags.Instance | BindingFlags.NonPublic)!;
            _ = pump.Invoke(window, null);
            _ = pump.Invoke(window, null);
            state = window.WindowState;
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(state).IsEqualTo(WindowState.Maximized);
        await Assert.That(events).IsEqualTo(1);
        await Assert.That(backend.RequestedStates.Count).IsEqualTo(0);
    }

    /// <summary>The window move starts a native move.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DragMoveStartsANativeMove()
    {
        var backend = new ScriptedWindowBackend();
        var previous = PresentationRuntime.HostFactory;
        PresentationRuntime.HostFactory = new Factory(backend);
        var window = new Window();
        try
        {
            window.Show();
            window.DragMove();
        }
        finally
        {
            window.Close();
            PresentationRuntime.HostFactory = previous;
        }

        await Assert.That(backend.Moves).IsEqualTo(1);
    }

    /// <summary>Creates the window host over the scripted backend.</summary>
    /// <param name="backend">The backend.</param>
    private sealed class Factory(ScriptedWindowBackend backend) : IPresentationHostFactory
    {
        /// <summary>Gets the host that was created.</summary>
        internal PlatformWpfWindow? Host { get; private set; }

        /// <inheritdoc />
        public IWindowHost Create(Window window) => Host = new(window, backend);
    }
}
