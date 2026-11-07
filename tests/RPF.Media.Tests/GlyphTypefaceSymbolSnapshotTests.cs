// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the symbol classification derived from RPF's initialized font snapshot.</summary>
public sealed class GlyphTypefaceSymbolSnapshotTests
{
    /// <summary>A first read after replacing the source still uses the original face's font bytes.</summary>
    /// <param name="symbol">The classification of the original font.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstSymbolReadAfterSourceReplacementUsesInitializedFont(bool symbol)
    {
        var symbolFont = ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x03, 0x04, false));
        var unicodeFont = ControlledTrueTypeFont.CreateSymbol((0x03, 1, 0x04, false));
        var fixture = new GlyphTypefaceContractTests.FontFixture(symbol ? symbolFont : unicodeFont);
        var replacement = new GlyphTypefaceContractTests.FontFixture(symbol ? unicodeFont : symbolFont);
        var originalFace = new GlyphTypeface(fixture.Uri);

        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath, overwrite: true);

        await Assert.That(originalFace.Symbol).IsEqualTo(symbol);
        await Assert.That(new GlyphTypeface(fixture.Uri).Symbol).IsEqualTo(!symbol);
    }
}
