// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Verifies the packets of the pointer buttons against a scripted compositor.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>A window queues a press and a release packet that carry the identity of the button.</summary>
    /// <param name="evdev">The Linux button code.</param>
    /// <param name="host">The expected host identity.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0x111U, 2U)]
    [Arguments(0x112U, 3U)]
    [Arguments(0x113U, 4U)]
    [Arguments(0x114U, 5U)]
    public async Task WindowQueuesPacketsWithTheButtonIdentity(uint evdev, uint host)
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "buttons"u8, WindowSize, WindowSize);
        window.OnPointerButton(evdev, true);
        window.OnPointerButton(evdev, false);
        var pressedStatus = window.Input.TryDequeue(out var pressed);
        var releasedStatus = window.Input.TryDequeue(out var released);

        await Assert.That(pressedStatus).IsEqualTo(1);
        await Assert.That(pressed.Kind).IsEqualTo(InputPacket.PointerPressed);
        await Assert.That(pressed.Button).IsEqualTo(host);
        await Assert.That(releasedStatus).IsEqualTo(1);
        await Assert.That(released.Kind).IsEqualTo(InputPacket.PointerReleased);
        await Assert.That(released.Button).IsEqualTo(host);
    }
}
