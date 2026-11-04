// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;

namespace RPF.Platform.Tests;

/// <summary>Checks propagation of a window's enabled state to its native input queue.</summary>
public sealed class WindowInputSuppressionTests
{
    /// <summary>The test surface extent.</summary>
    private const uint Extent = 40;

    /// <summary>The native pointer input category.</summary>
    private const uint PointerCategory = 2;

    /// <summary>The native pointer press kind.</summary>
    private const uint PointerPress = 4;

    /// <summary>The native pointer release kind.</summary>
    private const uint PointerRelease = 5;

    /// <summary>A disabled window starts suppressed, resumes input when enabled, and detaches on disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HostSynchronizesEnabledStateAndDetaches()
    {
        var window = new Window { IsEnabled = false };
        var backend = new SuppressionBackend();
        var host = new PlatformWpfWindow(window, backend);
        host.Show();
        window.IsEnabled = true;
        window.IsEnabled = false;
        host.Dispose();
        window.IsEnabled = true;
        await Assert.That(backend.States).IsEquivalentTo([true, false, true], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Disabling a host cancels a pressed gesture before its native release can be discarded.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisablingHostCancelsActivePointerGesture()
    {
        var button = new Button();
        var clicks = 0;
        button.Click += (_, _) => clicks++;
        var window = new Window { Content = button, Width = Extent, Height = Extent, Visibility = Visibility.Visible };
        var backend = new SuppressionBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.Show();
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerPress, X = 1, Y = 1, Button = 1 });
        host.Pump();
        var pressed = button.IsPressed;
        window.IsEnabled = false;
        var cancelled = !button.IsPressed;
        window.IsEnabled = true;
        backend.Events.Enqueue(new() { Version = 1, Category = PointerCategory, Kind = PointerRelease, X = 1, Y = 1, Button = 1 });
        host.Pump();
        await Assert.That(pressed).IsTrue();
        await Assert.That(cancelled).IsTrue();
        await Assert.That(clicks).IsEqualTo(0);
    }

    /// <summary>Reports a live host and records native input admission changes.</summary>
    private sealed class SuppressionBackend : InertWindowBackend, INativeWindowBackend, IInputSuppressionBackend
    {
        /// <summary>Gets the requested suppression states.</summary>
        public List<bool> States { get; } = [];

        /// <summary>Gets the pending fake native packets.</summary>
        public Queue<NativeWindowEvent> Events { get; } = new();

        /// <inheritdoc />
        public new ulong Create(ReadOnlySpan<byte> title, uint width, uint height) => 1;

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            state = new() { Open = 1, Width = Extent, Height = Extent };
            return 0;
        }

        /// <inheritdoc />
        public new int NextEvent(ulong handle, uint version, uint size, out NativeWindowEvent input) => Events.TryDequeue(out input) ? 1 : 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetInputSuppressed(ulong handle, bool suppressed) => States.Add(suppressed);
    }
}
