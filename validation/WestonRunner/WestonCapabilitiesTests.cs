// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Tools;

namespace RPF.Tools.Tests;

/// <summary>Checks detection of the optional Weston headless seat.</summary>
public sealed class WestonCapabilitiesTests
{
    /// <summary>Uses the fake seat only when Weston lists the exact option.</summary>
    /// <param name="help">The compositor help text.</param>
    /// <param name="expected">Whether the option is supported.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments("  --fake-seat\tUse a fake seat for compatibility\n", true)]
    [Arguments("  --fake-seat\n", true)]
    [Arguments("  --fake-seatbelt\tAnother option\n", false)]
    [Arguments("  --width=WIDTH\tWidth of desktop\n", false)]
    [Arguments("", false)]
    public async Task DetectsExactFakeSeatOption(string help, bool expected) =>
        await Assert.That(WestonCapabilities.SupportsFakeSeat(help)).IsEqualTo(expected);
}
