// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Checks configure sequences that carry no new toplevel state.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>Explains why scripted compositor cases cannot run on other platforms.</summary>
    private const string LinuxRequired = "The scripted Wayland compositor requires Linux.";

    /// <summary>The second serial sent after the initial configure.</summary>
    private const uint SecondConfigureSerial = FirstSerial + 2;

    /// <summary>The third serial sent after the initial configure.</summary>
    private const uint ThirdConfigureSerial = FirstSerial + 3;

    /// <summary>A surface-only configure must not replay an earlier size proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurfaceOnlyConfigureDoesNotReplayEarlierSize()
    {
        const int proposed = 80;
        const int minimum = 100;
        const uint proposalSerial = FirstSerial + 1;
        const uint emptySerial = FirstSerial + 2;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(proposed, proposed, false, true);
        compositor.SendSurfaceConfigureSerial(proposalSerial);
        Synchronize(client);
        window.SetSizeConstraints(minimum, minimum, double.PositiveInfinity, double.PositiveInfinity);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(minimum);
        await Assert.That(window.Height).IsEqualTo(minimum);
        window.SetSizeConstraints(0, 0, double.PositiveInfinity, double.PositiveInfinity);
        Synchronize(client);
        compositor.SendSurfaceConfigureSerial(emptySerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(minimum);
        await Assert.That(window.Height).IsEqualTo(minimum);
        await Assert.That(window.IsActive).IsTrue();
    }

    /// <summary>The last toplevel event in a batch supplies the committed size and activation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatestToplevelProposalWinsBeforeSurfaceConfigure()
    {
        const int first = 80;
        const int last = 120;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(first, first, false);
        compositor.SendSizeProposal(last, last, false, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(last);
        await Assert.That(window.Height).IsEqualTo(last);
        await Assert.That(window.IsActive).IsTrue();
    }

    /// <summary>Maximized state changes only when the surface commits its configure batch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MaximizedStateWaitsForSurfaceConfigure()
    {
        const int maximized = 300;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsTrue();
        await Assert.That(window.Width).IsEqualTo(maximized);
        await Assert.That(window.Height).IsEqualTo(maximized);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsTrue();
        await Assert.That(window.Width).IsEqualTo(maximized);
        await Assert.That(window.Height).IsEqualTo(maximized);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsTrue();
        await Assert.That(window.Width).IsEqualTo(maximized);
        await Assert.That(window.Height).IsEqualTo(maximized);
        compositor.SendSurfaceConfigureSerial(ThirdConfigureSerial);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
    }

    /// <summary>The final pending role state replaces an earlier maximize proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatestToplevelStateWinsBeforeSurfaceConfigure()
    {
        const int proposed = 120;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(proposed, proposed, true);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(window.Width).IsEqualTo(WindowSize);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
    }

    /// <summary>A newer application size request supersedes one retained during a discarded maximize proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewRequestSupersedesRestoreFromReplacedMaximizeProposal()
    {
        const int maximized = 300;
        const int firstRequest = 120;
        const int secondRequest = 140;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        Synchronize(client);
        window.SetRequestedSize(firstRequest, double.NaN);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        window.SetRequestedSize(secondRequest, double.NaN);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(secondRequest);
        await Assert.That(window.Height).IsEqualTo(WindowSize);
        await Assert.That(window.IsMaximized).IsFalse();
    }

    /// <summary>A newer request replaces only its axis when a maximize proposal is discarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewWidthRetainsIndependentPendingHeight()
    {
        const int maximized = 300;
        const int firstWidth = 120;
        const int retainedHeight = 130;
        const int secondWidth = 140;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        Synchronize(client);
        window.SetRequestedSize(firstWidth, retainedHeight);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        window.SetRequestedSize(secondWidth, double.NaN);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(secondWidth);
        await Assert.That(window.Height).IsEqualTo(retainedHeight);
    }

    /// <summary>A newer height retains a pending width when a maximize proposal is discarded.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NewHeightRetainsIndependentPendingWidth()
    {
        const int maximized = 300;
        const int retainedWidth = 120;
        const int firstHeight = 130;
        const int secondHeight = 140;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        Synchronize(client);
        window.SetRequestedSize(retainedWidth, firstHeight);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        window.SetRequestedSize(double.NaN, secondHeight);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(retainedWidth);
        await Assert.That(window.Height).IsEqualTo(secondHeight);
    }

    /// <summary>A later maximize and zero-sized restore retain the latest application-requested width.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LatestRequestSurvivesSubsequentMaximizeAndUnspecifiedRestore()
    {
        const int maximized = 300;
        const int firstRequest = 120;
        const int secondRequest = 140;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        compositor.SendSizeProposal(maximized, maximized, true);
        Synchronize(client);
        window.SetRequestedSize(firstRequest, double.NaN);
        compositor.SendSizeProposal(WindowSize, WindowSize, false);
        Synchronize(client);
        window.SetRequestedSize(secondRequest, double.NaN);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        compositor.SendSizeProposal(0, 0, false);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(secondRequest);
        await Assert.That(window.IsMaximized).IsFalse();
    }

    /// <summary>An unspecified restore proposal returns to the last normal dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnspecifiedRestoreRetainsNormalDimensions()
    {
        const int normalWidth = 120;
        const int normalHeight = 90;
        const int maximized = 300;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, normalWidth, normalHeight);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(maximized);
        await Assert.That(window.Height).IsEqualTo(maximized);
        compositor.SendSizeProposal(0, 0, false);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(normalWidth);
        await Assert.That(window.Height).IsEqualTo(normalHeight);
    }

    /// <summary>A restore proposal can specify one axis while retaining the other normal dimension.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RestoreUsesSpecifiedAndUnspecifiedAxesIndependently()
    {
        const int normalWidth = 120;
        const int normalHeight = 90;
        const int maximized = 300;
        const int proposedWidth = 180;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, normalWidth, normalHeight);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        compositor.SendSizeProposal(proposedWidth, 0, false);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(proposedWidth);
        await Assert.That(window.Height).IsEqualTo(normalHeight);
    }

    /// <summary>An activation change does not discard an explicit restore proposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActivatedRestoreAppliesExplicitSizeAfterUnpresentedRequest()
    {
        const int original = 100;
        const int requested = 120;
        const int maximized = 300;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, original, original);
        window.SetRequestedSize(requested, requested);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        compositor.SendSizeProposal(original, original, false, true);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(original);
        await Assert.That(window.Height).IsEqualTo(original);
        await Assert.That(window.IsActive).IsTrue();
    }

    /// <summary>Restore fallback obeys limits changed while the compositor owns the size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnspecifiedRestoreHonorsChangedMinimumDimensions()
    {
        const int normalWidth = 120;
        const int normalHeight = 90;
        const int minimumWidth = 130;
        const int minimumHeight = 110;
        const int maximized = 300;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, normalWidth, normalHeight);
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        window.SetSizeConstraints(minimumWidth, minimumHeight, double.PositiveInfinity, double.PositiveInfinity);
        compositor.SendSizeProposal(0, 0, false);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(minimumWidth);
        await Assert.That(window.Height).IsEqualTo(minimumHeight);
    }

    /// <summary>Moving between fullscreen and maximized retains the original normal dimensions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FullscreenThenMaximizeRetainsNormalDimensions()
    {
        const int normalWidth = 120;
        const int normalHeight = 90;
        const int fullscreen = 400;
        const int maximized = 300;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, ResizeTitle, normalWidth, normalHeight);
        compositor.SendFullscreenProposal(fullscreen, fullscreen);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsFalse();
        compositor.SendSizeProposal(maximized, maximized, true);
        compositor.SendSurfaceConfigureSerial(SecondConfigureSerial);
        Synchronize(client);
        await Assert.That(window.IsMaximized).IsTrue();
        compositor.SendSizeProposal(0, 0, false);
        compositor.SendSurfaceConfigureSerial(ThirdConfigureSerial);
        Synchronize(client);
        await Assert.That(window.Width).IsEqualTo(normalWidth);
        await Assert.That(window.Height).IsEqualTo(normalHeight);
        await Assert.That(window.IsMaximized).IsFalse();
    }

    /// <summary>A popup proposal still takes effect when the surface batch is committed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupProposalIsAppliedOnSurfaceConfigure()
    {
        const int width = 80;
        const int height = 90;
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test(LinuxRequired);
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var owner = WaylandWindow.Open(client, ResizeTitle, WindowSize, WindowSize);
        using var popup = WaylandWindow.OpenPopup(client, owner, new(0, 0, WindowSize, WindowSize));
        compositor.SendPopupSizeProposal(width, height);
        compositor.SendSurfaceConfigureSerial(FirstSerial + 1);
        Synchronize(client);
        await Assert.That(popup.Width).IsEqualTo(width);
        await Assert.That(popup.Height).IsEqualTo(height);
    }

    /// <summary>Sends explicit serials for surface configure sequences.</summary>
    private sealed partial class ScriptedCompositor
    {
        /// <summary>The most recently created popup role.</summary>
        private uint _configuredPopup;

        /// <summary>Sends a fullscreen toplevel proposal.</summary>
        /// <param name="width">The proposed width.</param>
        /// <param name="height">The proposed height.</param>
        internal void SendFullscreenProposal(int width, int height)
        {
            const uint stateBytes = 4;
            const uint fullscreenState = 2;
            uint toplevel;
            lock (_gate)
            {
                toplevel = _toplevel;
            }

            Send(toplevel, 0, (uint)width, (uint)height, stateBytes, fullscreenState);
        }

        /// <summary>Sends a popup placement proposal.</summary>
        /// <param name="width">The proposed width.</param>
        /// <param name="height">The proposed height.</param>
        internal void SendPopupSizeProposal(int width, int height)
        {
            uint popup;
            lock (_gate)
            {
                popup = _configuredPopup;
            }

            Send(popup, 0, 0, 0, (uint)width, (uint)height);
        }

        /// <summary>Sends a surface configure without an additional toplevel event.</summary>
        /// <param name="serial">The new configure serial.</param>
        internal void SendSurfaceConfigureSerial(uint serial) => Send(_xdgSurface, 0, serial);
    }
}
