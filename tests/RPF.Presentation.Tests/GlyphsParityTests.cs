// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Tests the Glyphs element.</summary>
public sealed class GlyphsParityTests
{
    /// <summary>Verifies the default property values.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var glyphs = new Glyphs();

        await Assert.That(glyphs.Indices).IsEqualTo(string.Empty);
        await Assert.That(glyphs.UnicodeString).IsEqualTo(string.Empty);
        await Assert.That(double.IsNaN(glyphs.OriginX)).IsTrue();
        await Assert.That(double.IsNaN(glyphs.OriginY)).IsTrue();
        await Assert.That(glyphs.FontUri).IsNull();
    }

    /// <summary>Verifies no glyph run is produced without a font URI.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ToGlyphRunWithoutFontIsNull()
    {
        await Assert.That(new Glyphs { UnicodeString = "a" }.ToGlyphRun()).IsNull();
    }

    /// <summary>Verifies empty text and indices are rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task EmptyTextAndIndicesThrow()
    {
        var glyphs = new Glyphs { FontUri = new("file:///missing.ttf") };

        await Assert.That(glyphs.ToGlyphRun).ThrowsExactly<ArgumentException>();
    }
}
