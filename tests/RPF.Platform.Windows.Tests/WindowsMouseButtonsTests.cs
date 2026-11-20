// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Tests;

/// <summary>Checks the decoding of the extra mouse button messages, which needs no Windows APIs.</summary>
public class WindowsMouseButtonsTests
{
    /// <summary>The extra-button identity sits in the high word of the word parameter.</summary>
    /// <param name="wordParameter">The message word parameter.</param>
    /// <param name="expected">The expected host button identity.</param>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    [Arguments(0x00010000UL, 4U)]
    [Arguments(0x00020000UL, 5U)]
    [Arguments(0x00010008UL, 4U)]
    [Arguments(0x0002001CUL, 5U)]
    [Arguments(0x00000000UL, 0U)]
    [Arguments(0x00030000UL, 0U)]
    public async Task ExtraButtonDecodesFromTheHighWord(ulong wordParameter, uint expected)
    {
        await Assert.That(WindowsMouseButtons.ExtraButton((nuint)wordParameter)).IsEqualTo(expected);
    }
}
