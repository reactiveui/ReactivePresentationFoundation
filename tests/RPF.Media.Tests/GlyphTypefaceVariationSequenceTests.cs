// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows.Media;
using System.Windows.Media.TextFormatting;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the Unicode variation sequences of cmap format 14 and their use by the text shaper.</summary>
[NotInParallel]
public sealed class GlyphTypefaceVariationSequenceTests
{
    /// <summary>The variation selector 1.</summary>
    private const int SelectorOne = 0xFE00;

    /// <summary>The variation selector 2.</summary>
    private const int SelectorTwo = 0xFE01;

    /// <summary>The first ideographic variation selector.</summary>
    private const int IdeographicSelector = 0xE0100;

    /// <summary>The base character of the non-default sequences.</summary>
    private const int FirstBase = 0x41;

    /// <summary>The base character of the default sequences.</summary>
    private const int SecondBase = 0x42;

    /// <summary>The base character of the default sequences that is part of a range.</summary>
    private const int RangeBase = 0x43;

    /// <summary>The glyph of the first base character.</summary>
    private const int FirstGlyph = 1;

    /// <summary>The glyph of the second base character.</summary>
    private const int SecondGlyph = 2;

    /// <summary>The glyph of the third base character.</summary>
    private const int ThirdGlyph = 3;

    /// <summary>The variant glyph of the first base character with the first selector.</summary>
    private const int FirstVariant = 4;

    /// <summary>The variant glyph of the first base character with the ideographic selector.</summary>
    private const int SecondVariant = 5;

    /// <summary>The Windows encoding of Unicode text.</summary>
    private const int WindowsUnicode = 1;

    /// <summary>The Unicode platform encoding of variation sequences.</summary>
    private const int VariationEncoding = 5;

    /// <summary>The number of glyphs of the font that carries the character map of a test.</summary>
    private const int MinimumGlyphCount = 6;

    /// <summary>The number of bytes cut from the end of a subtable to damage it.</summary>
    private const int TruncatedBytes = 3;

    /// <summary>The number of characters of a base character, a selector and another character.</summary>
    private const int VariantTextLength = 3;

    /// <summary>The number of clusters of that text.</summary>
    private const int VariantClusters = 2;

    /// <summary>The number of characters of a base character and a selector beyond the Basic Multilingual Plane.</summary>
    private const int IdeographicTextLength = 3;

    /// <summary>The measurer that was registered before the test.</summary>
    private ITextMeasurer? _previous;

    /// <summary>Removes the registered measurer, so that the managed font file shaper is used.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = null;
    }

    /// <summary>Restores the registered measurer.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previous;

    /// <summary>A non-default sequence has its own glyph, a default sequence has none, and the character map ignores the selectors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SequencesAreMappedByBaseCharacterAndSelector()
    {
        var face = Open(CreateCmap(), out _);

        await Assert.That(face.TryMapVariationSequence(FirstBase, SelectorOne, out var first)).IsTrue();
        await Assert.That(first).IsEqualTo(FirstVariant);
        await Assert.That(face.TryMapVariationSequence(FirstBase, IdeographicSelector, out var second)).IsTrue();
        await Assert.That(second).IsEqualTo(SecondVariant);
        await Assert.That(face.TryMapVariationSequence(SecondBase, SelectorOne, out _)).IsFalse();
        await Assert.That(face.TryMapVariationSequence(RangeBase, SelectorOne, out _)).IsFalse();
        await Assert.That(face.TryMapVariationSequence(FirstBase, SelectorTwo, out _)).IsFalse();
        await Assert.That(face.CharacterToGlyphMap.ContainsKey(SelectorOne)).IsFalse();
        await Assert.That(face.CharacterToGlyphMap[FirstBase]).IsEqualTo(FirstGlyph);
    }

    /// <summary>A malformed subtable of variation sequences is ignored and the font keeps its character map.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedVariationSubtableIsIgnored()
    {
        var unicode = SyntheticSfnt.CmapFormat6(FirstBase, FirstGlyph, SecondGlyph);
        var valid = SyntheticCmap.Format14((SelectorOne, [], [(FirstBase, FirstVariant)]));
        var damaged = valid[..(valid.Length - TruncatedBytes)];
        var cmap = SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsUnicode, unicode), (SyntheticSfnt.UnicodePlatform, VariationEncoding, damaged));
        var face = GlyphTypefaceLegacyCmapTests.Open(cmap);

        await Assert.That(face.CharacterToGlyphMap[FirstBase]).IsEqualTo(FirstGlyph);
        await Assert.That(face.TryMapVariationSequence(FirstBase, SelectorOne, out _)).IsFalse();
    }

    /// <summary>The shaper replaces the glyph of the base character by the glyph of a non-default sequence, and draws no glyph for any selector.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShaperUsesVariantGlyphAndHidesSelectors()
    {
        using var scope = SystemFontScope.CreateEmpty();
        _ = Open(CreateCmap(), out var font);
        scope.Write("variants.ttf", font);
        SystemFontCatalog.UseDirectories([scope.Folder]);

        var variant = Shape($"A{char.ConvertFromUtf32(SelectorOne)}B");
        var defaultSequence = Shape($"B{char.ConvertFromUtf32(SelectorOne)}A");
        var unlisted = Shape($"A{char.ConvertFromUtf32(SelectorTwo)}");
        var ideographic = Shape($"A{char.ConvertFromUtf32(IdeographicSelector)}");

        await Assert.That(variant.Glyphs!.AsSpan().SequenceEqual((ushort[])[FirstVariant, SecondGlyph])).IsTrue();
        await Assert.That(variant.Length).IsEqualTo(VariantTextLength);
        await Assert.That(variant.ClusterCount).IsEqualTo(VariantClusters);
        await Assert.That(defaultSequence.Glyphs!.AsSpan().SequenceEqual((ushort[])[SecondGlyph, FirstGlyph])).IsTrue();
        await Assert.That(unlisted.Glyphs!.AsSpan().SequenceEqual((ushort[])[FirstGlyph])).IsTrue();
        await Assert.That(unlisted.ClusterCount).IsEqualTo(1);
        await Assert.That(ideographic.Glyphs!.AsSpan().SequenceEqual((ushort[])[SecondVariant])).IsTrue();
        await Assert.That(ideographic.Length).IsEqualTo(IdeographicTextLength);
    }

    /// <summary>Creates a cmap table with a Unicode map of three letters and variation sequences.</summary>
    /// <returns>The cmap table.</returns>
    private static byte[] CreateCmap()
    {
        var unicode = SyntheticSfnt.CmapFormat6(FirstBase, FirstGlyph, SecondGlyph, ThirdGlyph);
        var sequences = SyntheticCmap.Format14(
            (SelectorOne, [(SecondBase, 1)], [(FirstBase, FirstVariant)]),
            (IdeographicSelector, [], [(FirstBase, SecondVariant)]));
        return SyntheticSfnt.Cmap((SyntheticSfnt.WindowsPlatform, WindowsUnicode, unicode), (SyntheticSfnt.UnicodePlatform, VariationEncoding, sequences));
    }

    /// <summary>Opens a system fixture face whose character map is replaced.</summary>
    /// <param name="cmap">The cmap table.</param>
    /// <param name="font">The font bytes.</param>
    /// <returns>The glyph typeface.</returns>
    private static GlyphTypeface Open(byte[] cmap, out byte[] font)
    {
        var bytes = ControlledTrueTypeFont.CreateSystemFace(SystemFontScope.Alpha, SystemFontScope.RegularFace, SystemFontScope.Regular, italic: false);
        font = SyntheticSfnt.WithTable(bytes, SyntheticSfnt.CmapTag, cmap);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(font).Uri);
        if (face.GlyphCount < MinimumGlyphCount)
        {
            throw new InvalidOperationException("The fixture font has too few glyphs.");
        }

        return face;
    }

    /// <summary>Shapes text in the family of the fixture font.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The shaped run.</returns>
    private static ShapedRunData Shape(string text)
    {
        var output = new List<ShapedRunData>();
        var shaped = FaceRunShaper.Instance.TryShape(text, new Properties(), false, new(TextFormattingMode.Ideal, 1), output);
        if (!shaped || output.Count != 1)
        {
            throw new InvalidOperationException("The text was not shaped into one run.");
        }

        return output[0];
    }

    /// <summary>The run properties of the shaped text.</summary>
    private sealed class Properties : TextRunProperties
    {
        /// <summary>The em size of the shaped text.</summary>
        private const double Em = 10;

        /// <inheritdoc/>
        public override Typeface Typeface { get; } = new(SystemFontScope.Alpha);

        /// <inheritdoc/>
        public override double FontRenderingEmSize => Em;

        /// <inheritdoc/>
        public override double FontHintingEmSize => Em;

        /// <inheritdoc/>
        public override TextDecorationCollection TextDecorations => null!;

        /// <inheritdoc/>
        public override Brush ForegroundBrush => Brushes.Black;

        /// <inheritdoc/>
        public override Brush BackgroundBrush => null!;

        /// <inheritdoc/>
        public override CultureInfo CultureInfo => CultureInfo.InvariantCulture;

        /// <inheritdoc/>
        public override TextEffectCollection TextEffects => null!;
    }
}
