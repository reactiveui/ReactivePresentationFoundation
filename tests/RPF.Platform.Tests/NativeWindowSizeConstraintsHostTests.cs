// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that native windows receive managed size constraints.</summary>
public sealed class NativeWindowSizeConstraintsHostTests
{
    /// <summary>Prepared and shown windows receive current limits before native events are pumped.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstraintsFollowChangesBeforeShowAndBeforePolling()
    {
        const double minimumWidth = 200;
        const double initialMinimumHeight = 300;
        const double updatedMinimumHeight = 400;
        const double maximumWidth = 900;
        const double initialMaximumHeight = 800;
        const double updatedMaximumHeight = 700;
        const double requestedHeight = 100;
        const int expectedChanges = 3;
        var window = new Window { Height = requestedHeight, MinWidth = minimumWidth, MinHeight = initialMinimumHeight, MaxWidth = maximumWidth, MaxHeight = initialMaximumHeight };
        var backend = new ConstraintBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.PrepareHidden();
        window.MinHeight = updatedMinimumHeight;
        host.Show();
        window.MaxHeight = updatedMaximumHeight;
        host.Pump();
        host.Pump();

        await Assert.That(backend.Changes.Count).IsEqualTo(expectedChanges);
        await Assert.That(backend.CreatedHeight).IsEqualTo((uint)initialMinimumHeight);
        await Assert.That(backend.Changes[0]).IsEqualTo((minimumWidth, initialMinimumHeight, maximumWidth, initialMaximumHeight));
        await Assert.That(backend.Changes[1]).IsEqualTo((minimumWidth, updatedMinimumHeight, maximumWidth, initialMaximumHeight));
        await Assert.That(backend.Changes[2]).IsEqualTo((minimumWidth, updatedMinimumHeight, maximumWidth, updatedMaximumHeight));
        await Assert.That(backend.ShowSawMinimum).IsEqualTo(updatedMinimumHeight);
        await Assert.That(backend.LastPollMaximum).IsEqualTo(updatedMaximumHeight);
    }

    /// <summary>A callback that closes the host during synchronization prevents native polling.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosingDuringConstraintUpdateStopsPolling()
    {
        const double changedMinimum = 400;
        var window = new Window();
        var backend = new ConstraintBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.PrepareHidden();
        host.Show();
        var previousPolls = backend.Polls;
        backend.OnConstraints = host.Dispose;
        window.MinHeight = changedMinimum;
        host.Pump();

        await Assert.That(host.IsOpen).IsFalse();
        await Assert.That(backend.Polls).IsEqualTo(previousPolls);
    }

    /// <summary>A prepared hidden native window accepts resize requests before it is shown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreparedWindowAcceptsResizeBeforeShow()
    {
        const double requestedWidth = 420;
        var window = new Window();
        var backend = new ConstraintBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.PrepareHidden();
        ((IWindowResizeHost)host).RequestSize(requestedWidth, double.NaN);

        await Assert.That(backend.RequestedWidth).IsEqualTo(requestedWidth);
        await Assert.That(double.IsNaN(backend.RequestedHeight)).IsTrue();
        await Assert.That(backend.Polls).IsEqualTo(0);
    }

    /// <summary>A backend without outer placement support keeps its own initial geometry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialSizeDoesNotOverrideBackendWithoutOuterBounds()
    {
        const double width = 420;
        const double height = 300;
        var window = new Window { Width = width, Height = height };
        var backend = new ConstraintBackend();
        using var host = new PlatformWpfWindow(window, backend);
        host.PrepareHidden();
        await Assert.That(backend.ResizeRequests).IsEqualTo(0);
    }

    /// <summary>Records constraints and ordering without opening a native window.</summary>
    private sealed class ConstraintBackend : InertWindowBackend, INativeWindowBackend, IHiddenNativeWindowBackend, INativeWindowSizeConstraintsBackend, INativeWindowResizeBackend
    {
        /// <summary>The fake identity.</summary>
        private const ulong Identity = 42;

        /// <summary>Gets each distinct set of limits.</summary>
        internal List<(double MinWidth, double MinHeight, double MaxWidth, double MaxHeight)> Changes { get; } = [];

        /// <summary>Gets the minimum observed at native show.</summary>
        internal double ShowSawMinimum { get; private set; }

        /// <summary>Gets the maximum observed at the latest poll.</summary>
        internal double LastPollMaximum { get; private set; }

        /// <summary>Gets the requested initial native height.</summary>
        internal uint CreatedHeight { get; private set; }

        /// <summary>Gets or sets an action invoked while constraints are applied.</summary>
        internal Action? OnConstraints { get; set; }

        /// <summary>Gets the number of native polls.</summary>
        internal int Polls { get; private set; }

        /// <summary>Gets the requested width.</summary>
        internal double RequestedWidth { get; private set; }

        /// <summary>Gets the requested height.</summary>
        internal double RequestedHeight { get; private set; }

        /// <summary>Gets the number of explicit native resize requests.</summary>
        internal int ResizeRequests { get; private set; }

        /// <inheritdoc />
        public ulong CreateHidden(ReadOnlySpan<byte> title, uint width, uint height)
        {
            CreatedHeight = height;
            return Identity;
        }

        /// <inheritdoc />
        public int ShowPrepared(ulong handle)
        {
            ShowSawMinimum = Changes[^1].MinHeight;
            return 0;
        }

        /// <inheritdoc />
        public new int SetTopmost(ulong handle, uint topmost) => 0;

        /// <inheritdoc />
        public override int Present(ulong handle, nint pixels, ulong count, uint width, uint height) => 0;

        /// <inheritdoc />
        public void SetSizeConstraints(ulong handle, double minWidth, double minHeight, double maxWidth, double maxHeight)
        {
            Changes.Add((minWidth, minHeight, maxWidth, maxHeight));
            OnConstraints?.Invoke();
        }

        /// <inheritdoc />
        public void SetRequestedSize(ulong handle, double width, double height)
        {
            ResizeRequests++;
            RequestedWidth = width;
            RequestedHeight = height;
        }

        /// <inheritdoc />
        public new int Poll(ulong handle, out NativeWindowState state)
        {
            Polls++;
            LastPollMaximum = Changes[^1].MaxHeight;
            state = new() { Open = 1 };
            return 0;
        }
    }
}
