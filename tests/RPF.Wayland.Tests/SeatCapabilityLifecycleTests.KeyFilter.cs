// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Exercises the key filter that an input method outside the compositor uses.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>The Linux code of the left Control key.</summary>
    private const uint LeftControlCode = 29;

    /// <summary>A key filter sees the keyboard focus and the keys before the window; a key that it takes reaches the window only when it is delivered.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task KeyFilterHoldsKeysUntilTheyAreDelivered()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "filter"u8, WindowSize, WindowSize);
        var filter = new RecordingKeyFilter();
        client.KeyFilter = filter;
        var keyboard = compositor.Snapshot().Keyboards[0];
        compositor.SendControlPress(keyboard, window.SurfaceId);
        Synchronize(client);
        await Assert.That(filter.Focus).IsEquivalentTo([window.SurfaceId]);
        await Assert.That(filter.Keys.Count).IsEqualTo(1);
        await Assert.That(filter.Keys[0].EvdevCode).IsEqualTo(LeftControlCode);
        await Assert.That(filter.Keys[0].Pressed).IsTrue();
        await Assert.That(filter.Keys[0].Modifiers).IsEqualTo(KeyMap.ControlFlag);
        await Assert.That(window.Input.Count).IsEqualTo(0);

        WaylandClient.Deliver(window, filter.Keys[0]);
        await Assert.That(window.Input.TryDequeue(out var delivered)).IsEqualTo(1);
        await Assert.That(delivered.Kind).IsEqualTo(InputPacket.KeyPressed);

        compositor.SendKeyboardLeave(keyboard, window.SurfaceId);
        Synchronize(client);
        await Assert.That(filter.Focus).IsEquivalentTo([window.SurfaceId, 0U]);
    }

    /// <summary>Records what a key filter sees and takes every key.</summary>
    private sealed class RecordingKeyFilter : IWaylandKeyFilter
    {
        /// <summary>Gets the keys.</summary>
        internal List<WaylandKeyEvent> Keys { get; } = [];

        /// <summary>Gets the keyboard focus changes.</summary>
        internal List<uint> Focus { get; } = [];

        /// <inheritdoc />
        public bool TryFilter(WaylandWindow window, in WaylandKeyEvent key)
        {
            Keys.Add(key);
            return true;
        }

        /// <inheritdoc />
        public void OnKeyboardFocus(uint surface) => Focus.Add(surface);

        /// <inheritdoc />
        public void OnKeyboardRedirect(uint surface, uint target)
        {
            // The window of these tests has no subsurface to hand its focus to.
        }
    }
}
