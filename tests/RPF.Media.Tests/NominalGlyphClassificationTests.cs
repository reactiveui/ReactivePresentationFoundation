// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.TextFormatting;

namespace RPF.Media.Tests;

/// <summary>
/// Checks the characters that keep text off the simple text line, as WPF 11's native character attribute table flags them complex. The expected
/// values were read from that table through <c>MS.Internal.Classification</c> on Windows.
/// </summary>
public sealed class NominalGlyphClassificationTests
{
    /// <summary>The edges of the complex ranges of the native table decide whether a character is simple.</summary>
    /// <param name="character">The code unit.</param>
    /// <param name="simple">Whether WPF's table leaves the character simple.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x0041, true)]
    [Arguments(0x0009, false)]
    [Arguments(0x001F, false)]
    [Arguments(0x007E, true)]
    [Arguments(0x007F, false)]
    [Arguments(0x00A0, false)]
    [Arguments(0x00A1, true)]
    [Arguments(0x00AD, false)]
    [Arguments(0x0100, true)]
    [Arguments(0x0300, false)]
    [Arguments(0x0370, true)]
    [Arguments(0x0482, true)]
    [Arguments(0x0483, false)]
    [Arguments(0x0489, false)]
    [Arguments(0x048A, true)]
    [Arguments(0x0590, false)]
    [Arguments(0x10A0, true)]
    [Arguments(0x1100, false)]
    [Arguments(0x1680, true)]
    [Arguments(0x1E00, true)]
    [Arguments(0x200B, false)]
    [Arguments(0x2010, true)]
    [Arguments(0x20AA, false)]
    [Arguments(0x20AC, true)]
    [Arguments(0x3006, false)]
    [Arguments(0x3041, true)]
    [Arguments(0x3099, false)]
    [Arguments(0x4DC0, true)]
    [Arguments(0x9FFF, true)]
    [Arguments(0xA000, false)]
    [Arguments(0xAC00, false)]
    [Arguments(0xD800, false)]
    [Arguments(0xF8FF, false)]
    [Arguments(0xF900, true)]
    [Arguments(0xFB1D, false)]
    [Arguments(0xFE30, true)]
    [Arguments(0xFF01, true)]
    [Arguments(0xFF04, false)]
    [Arguments(0xFFE0, true)]
    [Arguments(0xFFFF, false)]
    public async Task TheComplexRangesOfTheNativeTableDecideWhetherACharacterIsSimple(int character, bool simple) =>
        await Assert.That(NominalGlyphs.IsSimple((char)character)).IsEqualTo(simple);

    /// <summary>A text is simple only when every character is; one control character or soft hyphen makes it complex.</summary>
    /// <param name="text">The text.</param>
    /// <param name="simple">Whether the text is simple.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Abc déf", true)]
    [Arguments("ab­cd", false)]
    [Arguments("ab cd", false)]
    [Arguments("一䷀あ", true)]
    [Arguments("ab​cd", false)]
    public async Task ATextIsSimpleWhenEveryCharacterIs(string text, bool simple) =>
        await Assert.That(NominalGlyphs.AreSimple(text)).IsEqualTo(simple);
}
