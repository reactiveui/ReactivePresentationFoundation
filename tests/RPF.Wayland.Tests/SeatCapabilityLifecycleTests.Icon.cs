// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Exercises the window icon against a scripted compositor that does not offer the xdg-toplevel-icon protocol.</summary>
public partial class SeatCapabilityLifecycleTests
{
    /// <summary>The side of the icon image that the check sets.</summary>
    private const int IconPixels = 4;

    /// <summary>The bytes in one pixel of the icon image.</summary>
    private const int IconPixelBytes = 4;

    /// <summary>A compositor without the icon protocol gets no request, and the window reports that no icon is shown.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WindowIconSendsNothingWithoutTheIconProtocol()
    {
        if (!OperatingSystem.IsLinux())
        {
            return;
        }

        using var compositor = new ScriptedCompositor(CurrentSeatVersion);
        using var client = new WaylandClient(new WaylandConnection(compositor.Connect()));
        using var window = WaylandWindow.Open(client, "owner"u8, WindowSize, WindowSize);
        client.Connection.Flush();
        var before = client.Connection.Writer.Length;

        var shown = window.SetIcon(IconPixels, IconPixels, new byte[IconPixels * IconPixels * IconPixelBytes]);
        var cleared = window.SetIcon(0, 0, null);

        await Assert.That(client.SupportsToplevelIcons).IsFalse();
        await Assert.That(client.GetToplevelIconManager()).IsNull();
        await Assert.That(shown).IsFalse();
        await Assert.That(cleared).IsFalse();
        await Assert.That(client.Connection.Writer.Length).IsEqualTo(before);
    }
}
