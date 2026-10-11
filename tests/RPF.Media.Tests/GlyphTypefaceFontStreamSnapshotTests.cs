// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the relationship between the initialized face and its current source.</summary>
public sealed class GlyphTypefaceFontStreamSnapshotTests
{
    /// <summary>The first glyph metric read uses the initialized face even after its source is replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstGlyphMetricsReadAfterSourceReplacementUsesInitializedFont()
    {
        const int invalidFontLength = 8;
        const double expectedAdvanceWidth = 0.6;
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var replacement = new GlyphTypefaceContractTests.FontFixture(new byte[invalidFontLength]);
        var face = new GlyphTypeface(fixture.Uri);

        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath, overwrite: true);

        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(expectedAdvanceWidth);
        await using var stream = face.GetFontStream();
        await Assert.That(stream.Length).IsEqualTo((long)replacement.Bytes.Length);
        var bytes = new byte[replacement.Bytes.Length];
        await stream.ReadExactlyAsync(bytes);
        await Assert.That(bytes.SequenceEqual(replacement.Bytes)).IsTrue();
    }
}
