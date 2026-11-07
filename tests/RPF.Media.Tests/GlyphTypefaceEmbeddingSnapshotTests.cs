// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the embedding rights derived from RPF's initialized font snapshot.</summary>
public sealed class GlyphTypefaceEmbeddingSnapshotTests
{
    /// <summary>A first read after replacing the source still uses the original face's font bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstEmbeddingRightsReadAfterSourceReplacementUsesInitializedFont()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateEmbedding(0x0008));
        var replacement = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateEmbedding(0x0002));
        var originalFace = new GlyphTypeface(fixture.Uri);

        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath, overwrite: true);

        await Assert.That(originalFace.EmbeddingRights).IsEqualTo(FontEmbeddingRight.Editable);
        await Assert.That(new GlyphTypeface(fixture.Uri).EmbeddingRights).IsEqualTo(FontEmbeddingRight.RestrictedLicense);
    }
}
