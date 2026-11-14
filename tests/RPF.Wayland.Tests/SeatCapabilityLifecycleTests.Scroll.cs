// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Verifies framed wheel input against a scripted compositor.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>Discrete and high-resolution wheel units replace their paired continuous distance.</summary>
    /// <param name="highResolution">Whether the seat supports axis_value120.</param>
    /// <param name="wheelFirst">Whether the wheel event precedes the continuous axis event.</param>
    /// <param name="axis">The vertical or horizontal axis.</param>
    /// <param name="steps">The signed wheel step count.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, 0U, 1)]
    [Arguments(false, true, 0U, -1)]
    [Arguments(false, false, 1U, -2)]
    [Arguments(false, true, 1U, 2)]
    [Arguments(true, false, 0U, 1)]
    [Arguments(true, true, 0U, -1)]
    [Arguments(true, false, 1U, -2)]
    [Arguments(true, true, 1U, 2)]
    public async Task WheelFramesPreferDetentsWithoutDoubleCounting(bool highResolution, bool wheelFirst, uint axis, int steps)
    {
        const int detent = 120;
        const int followingDistance = 5;
        const int expectedFrames = 2;
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(highResolution ? CurrentSeatVersion : SeatReleaseVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "wheel-owner"u8, WindowSize, WindowSize);
        var pointer = compositor.Snapshot().Pointers[0];
        compositor.SendWheelFrame(pointer, window.SurfaceId, axis, steps, highResolution, wheelFirst);
        Synchronize(client);
        var packets = new List<InputPacket>();
        while (window.Input.TryDequeue(out var packet) == 1)
        {
            if (packet.Category == InputPacket.WheelCategory)
            {
                packets.Add(packet);
            }
        }

        await Assert.That(packets.Count).IsEqualTo(expectedFrames);
        await Assert.That(packets[0].Horizontal).IsEqualTo(axis == 1 ? -steps * detent : 0);
        await Assert.That(packets[0].Vertical).IsEqualTo(axis == 0 ? -steps * detent : 0);
        await Assert.That(packets[1].Horizontal).IsEqualTo(axis == 1 ? -followingDistance : 0);
        await Assert.That(packets[1].Vertical).IsEqualTo(axis == 0 ? -followingDistance : 0);
    }

    /// <summary>Provides scroll wire events using the shared scripted compositor.</summary>
    private sealed partial class ScriptedCompositor
    {
        /// <summary>Sends a wheel frame and a subsequent continuous-only frame.</summary>
        /// <param name="pointer">The pointer id.</param>
        /// <param name="surface">The focused surface id.</param>
        /// <param name="axis">The scroll axis.</param>
        /// <param name="steps">The signed detent count.</param>
        /// <param name="highResolution">Whether to send axis_value120.</param>
        /// <param name="wheelFirst">Whether to send the wheel event first.</param>
        internal void SendWheelFrame(uint pointer, uint surface, uint axis, int steps, bool highResolution, bool wheelFirst)
        {
            const int axisEvent = 4;
            const int motionEvent = 2;
            const int frameEvent = 5;
            const int discreteEvent = 8;
            const int value120Event = 9;
            const int fixedScale = 256;
            const int detent = 120;
            const int distance = 10;
            const int followingDistance = 5;
            Send(pointer, 0, FirstSerial, surface, 0, 0);
            var opcode = highResolution ? value120Event : discreteEvent;
            var value = unchecked((uint)(steps * (highResolution ? detent : 1)));
            if (wheelFirst)
            {
                Send(pointer, opcode, axis, value);
            }

            Send(pointer, axisEvent, 0, axis, distance * fixedScale);
            if (!wheelFirst)
            {
                Send(pointer, opcode, axis, value);
            }

            Send(pointer, frameEvent);
            Send(pointer, motionEvent, 0, fixedScale, 0);
            Send(pointer, axisEvent, 0, axis, followingDistance * fixedScale);
            Send(pointer, frameEvent);
        }
    }
}
