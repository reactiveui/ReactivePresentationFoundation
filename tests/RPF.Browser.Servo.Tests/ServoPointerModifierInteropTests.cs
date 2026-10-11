// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo.Tests;

/// <summary>Checks the distinct modifier-aware native input exports.</summary>
public sealed class ServoPointerModifierInteropTests
{
    /// <summary>The native invalid handle status.</summary>
    private const int InvalidHandleStatus = -4;

    /// <summary>Both new exports reject missing sessions without requiring an engine.</summary>
    /// <param name="handle">The nonexistent session handle.</param>
    /// <param name="modifiers">The captured supported mask.</param>
    /// <returns>The native status assertions.</returns>
    [Test]
    [Arguments(0UL, 0U)]
    [Arguments(0UL, 15U)]
    [Arguments(ulong.MaxValue, 0U)]
    [Arguments(ulong.MaxValue, 15U)]
    public async Task ModifierExportsRejectInvalidHandles(ulong handle, uint modifiers)
    {
        await Assert.That(NativeMethods.PointerWithModifiers(handle, 0, 0, 0, 0, modifiers)).IsEqualTo(InvalidHandleStatus);
        await Assert.That(NativeMethods.WheelWithModifiers(handle, 0, 0, 0, 0, 0, modifiers)).IsEqualTo(InvalidHandleStatus);
    }
}
