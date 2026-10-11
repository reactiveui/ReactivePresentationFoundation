// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the translation of Cocoa mouse button numbers, which needs no Cocoa APIs.</summary>
public sealed class MacMouseButtonsTests
{
    /// <summary>Other-mouse button numbers map to the middle and extra buttons.</summary>
    /// <param name="buttonNumber">The Cocoa button number.</param>
    /// <param name="expected">The expected host identity.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(2L, 3U)]
    [Arguments(3L, 4U)]
    [Arguments(4L, 5U)]
    [Arguments(0L, 0U)]
    [Arguments(1L, 0U)]
    [Arguments(5L, 0U)]
    public async Task OtherButtonNumbersMapToHostIdentities(long buttonNumber, uint expected) =>
        await Assert.That(MacMouseButtons.FromOtherButtonNumber(buttonNumber)).IsEqualTo(expected);
}
