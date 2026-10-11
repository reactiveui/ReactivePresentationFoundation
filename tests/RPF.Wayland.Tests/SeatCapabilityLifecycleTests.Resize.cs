// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Exercises logical size requests against a scripted compositor.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>Gets the title used by the resize tests.</summary>
    private static ReadOnlySpan<byte> ResizeTitle => "resize"u8;

    /// <summary>Each unspecified axis retains its current size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestedSizePreservesUnspecifiedAxis()
    {
        const int requestedWidth = 120;
        const int requestedHeight = 90;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetRequestedSize(requestedWidth, double.NaN);
        await Assert.That(window.Width).IsEqualTo(requestedWidth);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
        window.SetRequestedSize(double.NaN, requestedHeight);
        await Assert.That(window.Width).IsEqualTo(requestedWidth);
        await Assert.That(window.Height).IsEqualTo(requestedHeight);
    }

    /// <summary>Requested dimensions obey the committed size limits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestedSizeHonorsConstraints()
    {
        const int minimum = 40;
        const int maximum = 100;
        const int oversizedHeight = 200;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetSizeConstraints(minimum, minimum, maximum, maximum);
        Synchronize(client);
        window.SetRequestedSize(1, oversizedHeight);
        await Assert.That(window.Width).IsEqualTo(minimum);
        await Assert.That(window.Height).IsEqualTo(maximum);
    }

    /// <summary>A request between the two configure events supersedes the stale proposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RequestedSizeSupersedesPendingConfigure()
    {
        const int proposed = 80;
        const int requested = 120;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(proposed, proposed, false);
        Synchronize(client);
        window.SetRequestedSize(requested, double.NaN);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(requested);
        await Assert.That(window.Height).IsEqualTo(proposed);
    }

    /// <summary>An activation echo of the old dimensions does not cancel an unpresented request.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActivationEchoPreservesRequestedSize()
    {
        const int requestedWidth = 120;
        const int requestedHeight = 90;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetRequestedSize(requestedWidth, requestedHeight);
        compositor.SendSizeProposal(WindowSize, WindowSize, false, true);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(requestedWidth);
        await Assert.That(window.Height).IsEqualTo(requestedHeight);
        await Assert.That(window.IsActive).IsTrue();
    }

    /// <summary>A different compositor resize still takes effect during activation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ActivationWithNewSizeAppliesCompositorProposal()
    {
        const int requested = 120;
        const int proposed = 150;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetRequestedSize(requested, requested);
        compositor.SendSizeProposal(proposed, proposed, false, true);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(proposed);
        await Assert.That(window.Height).IsEqualTo(proposed);
    }

    /// <summary>A non-activation resize can return to the previous dimensions.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonActivationProposalCanRestorePreviousSize()
    {
        const int requested = 120;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetRequestedSize(requested, requested);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
    }

    /// <summary>Once a requested frame is presented, a later activation may propose the old size.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PresentedRequestDoesNotMaskLaterActivationResize()
    {
        const int requested = 120;
        const int bytesPerPixel = 4;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        window.SetRequestedSize(requested, requested);
        var pixels = System.Runtime.InteropServices.Marshal.AllocHGlobal(requested * requested * bytesPerPixel);
        try
        {
            await Assert.That(window.Present(pixels, requested, requested)).IsTrue();
        }
        finally
        {
            System.Runtime.InteropServices.Marshal.FreeHGlobal(pixels);
        }

        compositor.SendSizeProposal(WindowSize, WindowSize, false, true);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
    }

    /// <summary>Requests made while maximized are applied when normal sizing resumes.</summary>
    /// <param name="restoredProposal">The compositor's proposed size on restore.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(180)]
    public async Task RequestedSizeIsRestoredAfterCompositorSizing(int restoredProposal)
    {
        const int maximized = 300;
        const int requestedWidth = 120;
        const int requestedHeight = 90;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        window.SetRequestedSize(requestedWidth, requestedHeight);
        await Assert.That(window.Width).IsEqualTo(maximized);
        await Assert.That(window.Height).IsEqualTo(maximized);
        compositor.SendSizeProposal(restoredProposal, restoredProposal, false);
        compositor.SendSurfaceConfigure();
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(requestedWidth);
        await Assert.That(window.Height).IsEqualTo(requestedHeight);
    }

    /// <summary>Sends independent top-level and surface configure events.</summary>
    private sealed partial class ScriptedCompositor
    {
        /// <summary>Sends the size proposal, optionally with the maximized state.</summary>
        /// <param name="width">The proposed width.</param>
        /// <param name="height">The proposed height.</param>
        /// <param name="maximized">Whether the compositor controls the size.</param>
        /// <param name="activated">Whether the compositor activates the window.</param>
        internal void SendSizeProposal(int width, int height, bool maximized, bool activated = false)
        {
            const uint wordSize = 4;
            const uint twoStatesSize = 8;
            const uint maximizedState = 1;
            const uint activatedState = 4;
            uint toplevel;
            lock (_gate)
            {
                toplevel = _toplevel;
            }

            if (maximized && activated)
            {
                Send(toplevel, 0, (uint)width, (uint)height, twoStatesSize, maximizedState, activatedState);
            }
            else if (maximized)
            {
                Send(toplevel, 0, (uint)width, (uint)height, wordSize, maximizedState);
            }
            else if (activated)
            {
                Send(toplevel, 0, (uint)width, (uint)height, wordSize, activatedState);
            }
            else
            {
                Send(toplevel, 0, (uint)width, (uint)height, 0);
            }
        }

        /// <summary>Confirms the last proposal.</summary>
        internal void SendSurfaceConfigure() => Send(_xdgSurface, 0, FirstSerial);
    }
}
