// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the face traits derived from RPF's initialized font snapshot.</summary>
public sealed class GlyphTypefaceFaceTraitsSnapshotTests
{
    /// <summary>First trait reads after replacing the source still use the original face's font bytes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstTraitReadsAfterSourceReplacementUseInitializedFont()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFaceTraits(weight: 0x258, width: 0x03, selection: 0x200));
        var replacement = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateFaceTraits());
        var originalFace = new GlyphTypeface(fixture.Uri);

        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath, overwrite: true);

        await Assert.That(originalFace.Weight.ToOpenTypeWeight()).IsEqualTo(0x258);
        await Assert.That(originalFace.Stretch.ToOpenTypeStretch()).IsEqualTo(0x03);
        await Assert.That(originalFace.Style).IsEqualTo(FontStyles.Oblique);

        var replacementFace = new GlyphTypeface(fixture.Uri);
        await Assert.That(replacementFace.Weight.ToOpenTypeWeight()).IsEqualTo(0x190);
        await Assert.That(replacementFace.Stretch.ToOpenTypeStretch()).IsEqualTo(0x05);
        await Assert.That(replacementFace.Style).IsEqualTo(FontStyles.Normal);
    }
}
