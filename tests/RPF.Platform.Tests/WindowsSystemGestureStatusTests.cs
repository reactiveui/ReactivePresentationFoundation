// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.Windows;

namespace RPF.Platform.Tests;

/// <summary>Verifies the answer of the system gesture status query of Windows.</summary>
public sealed class WindowsSystemGestureStatusTests
{
    /// <summary>With every feature on only the touch feedback bit is set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllFeaturesOnForcesTouchUiOn() =>
        await Assert.That(WindowsSystemGestureStatus.ToAnswer(NativeSystemGestureOptions.All)).IsEqualTo(WindowsSystemGestureStatus.TouchUiForceOn);

    /// <summary>With every feature off all the disable bits and the force off bit are set.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllFeaturesOffDisablesEverything() =>
        await Assert.That(WindowsSystemGestureStatus.ToAnswer(NativeSystemGestureOptions.None)).IsEqualTo(
            WindowsSystemGestureStatus.PressAndHoldDisabled | WindowsSystemGestureStatus.TapFeedbackDisabled
            | WindowsSystemGestureStatus.TouchUiForceOff | WindowsSystemGestureStatus.FlicksDisabled);

    /// <summary>Turning off flicks alone sets only the flicks bit.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FlicksOffSetsTheFlicksBit() =>
        await Assert.That(WindowsSystemGestureStatus.ToAnswer(NativeSystemGestureOptions.All & ~NativeSystemGestureOptions.Flicks)).IsEqualTo(
            WindowsSystemGestureStatus.FlicksDisabled | WindowsSystemGestureStatus.TouchUiForceOn);
}
