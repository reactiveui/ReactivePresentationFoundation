// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Tests;

/// <summary>Verifies that every Linux pointer button maps to its own host identity.</summary>
public sealed class PointerButtonCodeTests
{
    /// <summary>Each evdev button code maps to the host identity of the matching mouse button.</summary>
    /// <param name="evdev">The Linux button code.</param>
    /// <param name="host">The expected host identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x110U, 1U)]
    [Arguments(0x111U, 2U)]
    [Arguments(0x112U, 3U)]
    [Arguments(0x113U, 4U)]
    [Arguments(0x114U, 5U)]
    [Arguments(0x115U, 0U)]
    [Arguments(0x14bU, 0U)]
    public async Task EvdevCodesMapToHostIdentities(uint evdev, uint host) => await Assert.That(KeyMap.HostButton(evdev)).IsEqualTo(host);
}
