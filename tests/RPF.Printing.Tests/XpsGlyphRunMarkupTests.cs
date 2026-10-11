// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows;
using System.Windows.Media;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using RPF.FontOracle;

namespace RPF.Printing.Tests;

/// <summary>Tests the glyphs elements and font parts the serialization manager writes for glyph runs.</summary>
[NotInParallel(XpsRasterizedContentTests.RasterizerKey)]
public sealed class XpsGlyphRunMarkupTests
{
    /// <summary>The embedding flags of a font that may be edited and subset.</summary>
    private const int Editable = 0x0008;

    /// <summary>The embedding flags of a font that may only be previewed and printed.</summary>
    private const int PreviewAndPrint = 0x0004;

    /// <summary>The embedding flags of a font that must not be embedded.</summary>
    private const int Restricted = 0x0002;

    /// <summary>The embedding flags of a font that may be edited but not subset.</summary>
    private const int EditableNoSubsetting = 0x0108;

    /// <summary>The advance of a glyph of the test font at the test size.</summary>
    private const double FontAdvance = 12;

    /// <summary>An advance that differs from the advance of the font: half the font size.</summary>
    private const double NarrowAdvance = 10;

    /// <summary>The glyph of the letter A in the test font.</summary>
    private const ushort GlyphA = 1;

    /// <summary>The glyph of the letter B in the test font.</summary>
    private const ushort GlyphB = 2;

    /// <summary>The horizontal offset of the shifted test glyph.</summary>
    private const double OffsetX = 2;

    /// <summary>The vertical offset of the shifted test glyph.</summary>
    private const double OffsetY = 4;

    /// <summary>The number of pages of the batch tests.</summary>
    private const int TwoPages = 2;

    /// <summary>The element that draws a glyph run.</summary>
    private const string GlyphsElement = "Glyphs";

    /// <summary>The attribute that names the glyphs of a run.</summary>
    private const string IndicesAttribute = "Indices";

    /// <summary>The attribute that holds the text of a run.</summary>
    private const string UnicodeStringAttribute = "UnicodeString";

    /// <summary>The glyph entries of the runs whose glyphs differ from their text and font.</summary>
    private static readonly string[] ExpectedIndices = [",50;1,,10,20", "(2)2", "1;(1:2)1;2"];

    /// <summary>The text of the runs whose glyphs differ from their text and font.</summary>
    private static readonly string[] ExpectedTexts = ["AB", "AB", "{}{A"];

    /// <summary>Verifies a glyph run that follows its text and font is written with its text only, and its font as an obfuscated subset.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GlyphRunIsWrittenAsTextWithAFontSubset()
    {
        using var font = new TestFont(Editable);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Draw(font.CreateRun("A", [GlyphA], [FontAdvance])));

        var glyphs = XpsSavedPackage.First(XpsSavedPackage.ReadPage(stream, 0, 0), GlyphsElement);
        var fonts = XpsSavedPackage.ReadPageFonts(stream)[0];

        await Assert.That(XpsSavedPackage.Attribute(glyphs, UnicodeStringAttribute)).IsEqualTo("A");
        await Assert.That(XpsSavedPackage.Attribute(glyphs, IndicesAttribute)).IsNull();
        await Assert.That(XpsSavedPackage.Attribute(glyphs, "Fill")).IsEqualTo("#FF000000");
        await Assert.That(XpsSavedPackage.Attribute(glyphs, "FontRenderingEmSize")).IsEqualTo("20");
        await Assert.That(XpsSavedPackage.Attribute(glyphs, nameof(TestFont.OriginX))).IsEqualTo("30");
        await Assert.That(XpsSavedPackage.Attribute(glyphs, nameof(TestFont.OriginY))).IsEqualTo("40");
        await Assert.That(XpsSavedPackage.Attribute(glyphs, "BidiLevel")).IsNull();
        await Assert.That(fonts.Count).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(glyphs, "FontUri")).IsEqualTo(fonts[0].Uri);
        await Assert.That(fonts[0].IsObfuscated).IsTrue();
        await Assert.That(fonts[0].IsRestricted).IsFalse();
        await Assert.That(fonts[0].Data.SequenceEqual(font.Data)).IsFalse();
        await Assert.That(TestFont.HasOutline(fonts[0].Data, GlyphA)).IsTrue();
        await Assert.That(TestFont.HasOutline(fonts[0].Data, GlyphB)).IsFalse();
    }

    /// <summary>Verifies glyphs, advances and offsets that differ from the text and the font are named, as are clusters.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task IndicesNameWhatDiffersFromTheTextAndTheFont()
    {
        using var font = new TestFont(Editable);
        var different = font.CreateRun("AB", [GlyphA, GlyphA], [NarrowAdvance, FontAdvance], [default, new(OffsetX, OffsetY)]);
        var ligature = font.CreateRun("AB", [GlyphB], [FontAdvance], clusterMap: [0, 0]);
        var split = font.CreateRun("{A", [GlyphA, GlyphA, GlyphB], [FontAdvance, FontAdvance, FontAdvance], clusterMap: [0, 1]);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Draw(different, ligature, split));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var indices = new List<string>();
        var texts = new List<string>();
        foreach (var glyphs in page.Descendants(XpsSavedPackage.Xps + GlyphsElement))
        {
            indices.Add(XpsSavedPackage.Attribute(glyphs, IndicesAttribute) ?? string.Empty);
            texts.Add(XpsSavedPackage.Attribute(glyphs, UnicodeStringAttribute) ?? string.Empty);
        }

        await Assert.That(indices).IsEquivalentTo(ExpectedIndices);
        await Assert.That(texts).IsEquivalentTo(ExpectedTexts);
        await Assert.That(XpsSavedPackage.ReadPageFonts(stream)[0].Count).IsEqualTo(1);
    }

    /// <summary>Verifies the embedding rights of a font decide whether it is subset, written whole, marked restricted or left out.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EmbeddingRightsDecideHowAFontIsWritten()
    {
        using var whole = new TestFont(EditableNoSubsetting);
        using var printOnly = new TestFont(PreviewAndPrint);
        using var restricted = new TestFont(Restricted);
        await using var wholeStream = new MemoryStream();
        await using var printStream = new MemoryStream();
        await using var restrictedStream = new MemoryStream();
        XpsSavedPackage.Save(wholeStream, Draw(whole.CreateRun("A", [GlyphA], [FontAdvance])));
        XpsSavedPackage.Save(printStream, Draw(printOnly.CreateRun("A", [GlyphA], [FontAdvance])));
        XpsSavedPackage.Save(restrictedStream, Draw(restricted.CreateRun("A", [GlyphA], [FontAdvance])));

        var wholeFont = XpsSavedPackage.ReadPageFonts(wholeStream)[0][0];
        var printFont = XpsSavedPackage.ReadPageFonts(printStream)[0][0];
        var outlined = XpsSavedPackage.ReadPage(restrictedStream, 0, 0);

        await Assert.That(wholeFont.Data.SequenceEqual(whole.Data)).IsTrue();
        await Assert.That(wholeFont.IsRestricted).IsFalse();
        await Assert.That(printFont.IsRestricted).IsTrue();
        await Assert.That(XpsSavedPackage.ReadPageFonts(restrictedStream)[0].Count).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.CountElements(outlined, GlyphsElement)).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.CountElements(outlined, nameof(System.Windows.Shapes.Path))).IsEqualTo(1);
    }

    /// <summary>Verifies the commit policy decides whether pages share one font subset, get a subset each, or the whole font.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CommitPolicyDecidesWhenFontsAreWritten()
    {
        using var font = new TestFont(Editable);
        await using var sequenceStream = new MemoryStream();
        await using var pageStream = new MemoryStream();
        await using var wholeStream = new MemoryStream();
        SaveTwoPages(sequenceStream, font, FontSubsetterCommitPolicies.CommitEntireSequence);
        SaveTwoPages(pageStream, font, FontSubsetterCommitPolicies.CommitPerPage);
        SaveTwoPages(wholeStream, font, FontSubsetterCommitPolicies.None);

        var shared = XpsSavedPackage.ReadPageFonts(sequenceStream);
        var perPage = XpsSavedPackage.ReadPageFonts(pageStream);
        var whole = XpsSavedPackage.ReadPageFonts(wholeStream);

        await Assert.That(shared[0][0].Uri).IsEqualTo(shared[1][0].Uri);
        await Assert.That(TestFont.HasOutline(shared[0][0].Data, GlyphA)).IsTrue();
        await Assert.That(TestFont.HasOutline(shared[0][0].Data, GlyphB)).IsTrue();
        await Assert.That(perPage[0][0].Uri).IsNotEqualTo(perPage[1][0].Uri);
        await Assert.That(TestFont.HasOutline(perPage[0][0].Data, GlyphB)).IsFalse();
        await Assert.That(TestFont.HasOutline(perPage[1][0].Data, GlyphB)).IsTrue();
        await Assert.That(whole[0][0].Data.SequenceEqual(font.Data)).IsTrue();
        await Assert.That(whole[1].Count).IsEqualTo(1);
    }

    /// <summary>Verifies the font converter records a glyph run and returns the name of its font part.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GlyphRunIsConvertedToItsFontPart()
    {
        var converter = new FontTypeConverter();
        using var font = new TestFont(Editable);
        var run = font.CreateRun("A", [GlyphA], [FontAdvance]);
        await using var stream = new MemoryStream();
        Uri? first;
        Uri? second;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var policy = new XpsPackagingPolicy(document);
            using var manager = new XpsSerializationManager(policy, false);
            manager.SetFontSubsettingPolicy(FontSubsetterCommitPolicies.None);
            var context = new XpsConverterContext(manager);
            XpsSavedPackage.StartPage(policy);
            first = converter.ConvertTo(context, null, run, typeof(Uri)) as Uri;
            second = converter.ConvertTo(context, null, run, typeof(Uri)) as Uri;

            await Assert.That(() => converter.ConvertTo(null, null, run, typeof(Uri))).Throws<ArgumentNullException>();
            await Assert.That(() => converter.ConvertTo(context, null, run, typeof(string))).Throws<NotSupportedException>();
            await Assert.That(() => converter.ConvertTo(context, null, "run", typeof(Uri))).Throws<ArgumentException>();
            await Assert.That(() => converter.ConvertTo(new XpsConverterContext(null), null, run, typeof(Uri))).Throws<XpsSerializationException>();
            XpsSavedPackage.FinishPage(policy);
        }

        var fonts = XpsSavedPackage.ReadPageFonts(stream)[0];

        await Assert.That(converter.CanConvertTo(null, typeof(Uri))).IsTrue();
        await Assert.That(converter.CanConvertFrom(null, typeof(string))).IsFalse();
        await Assert.That(second).IsEqualTo(first);
        await Assert.That(fonts.Count).IsEqualTo(1);
        await Assert.That(first!.OriginalString).IsEqualTo(fonts[0].Uri);
        await Assert.That(fonts[0].Data.SequenceEqual(font.Data)).IsTrue();
        await Assert.That(() => converter.ConvertFrom(null, null, first)).Throws<NotSupportedException>();
    }

    /// <summary>Draws glyph runs in black into a visual.</summary>
    /// <param name="runs">The glyph runs.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual Draw(params GlyphRun[] runs)
    {
        var visual = new DrawingVisual();
        using var context = visual.RenderOpen();
        foreach (var run in runs)
        {
            context.DrawGlyphRun(Brushes.Black, run);
        }

        return visual;
    }

    /// <summary>Saves two pages in batch mode, the first with the letter A and the second with the letter B.</summary>
    /// <param name="stream">The stream that receives the package.</param>
    /// <param name="font">The font of the text.</param>
    /// <param name="policy">The font commit policy.</param>
    private static void SaveTwoPages(MemoryStream stream, TestFont font, FontSubsetterCommitPolicies policy)
    {
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        using var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), true);
        manager.SetFontSubsettingPolicy(policy);
        manager.SaveAsXaml(Draw(font.CreateRun("A", [GlyphA], [FontAdvance])));
        manager.SaveAsXaml(Draw(font.CreateRun("B", [GlyphB], [FontAdvance])));
        manager.Commit();
    }

    /// <summary>A synthetic font file with chosen embedding rights, which maps A and B to the glyphs one and two.</summary>
    private sealed class TestFont : IDisposable
    {
        /// <summary>The font size of the test runs.</summary>
        public const double EmSize = 20;

        /// <summary>The horizontal position of the test runs.</summary>
        public const double OriginX = 30;

        /// <summary>The vertical position of the test runs.</summary>
        public const double OriginY = 40;

        /// <summary>The directory that holds the font file.</summary>
        private readonly string _directory = Path.Combine(Path.GetTempPath(), $"rpf-xps-font-{Guid.NewGuid():N}");

        /// <summary>The font.</summary>
        private readonly GlyphTypeface _typeface;

        /// <summary>Initializes a new instance of the <see cref="TestFont"/> class.</summary>
        /// <param name="embeddingFlags">The embedding flags of the font.</param>
        public TestFont(int embeddingFlags)
        {
            Data = ControlledTrueTypeFont.CreateEmbedding(embeddingFlags);
            _typeface = new(new(Write(_directory, Data)));
        }

        /// <summary>Gets the data of the font file.</summary>
        public byte[] Data { get; }

        /// <summary>Determines whether a glyph of a font has an outline.</summary>
        /// <param name="fontData">The data of the font file.</param>
        /// <param name="glyph">The glyph.</param>
        /// <returns>Whether the glyph draws anything.</returns>
        public static bool HasOutline(byte[] fontData, ushort glyph)
        {
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-xps-font-{Guid.NewGuid():N}");
            try
            {
                return !new GlyphTypeface(new(Write(directory, fontData))).GetGlyphOutline(glyph, EmSize, EmSize).IsEmpty();
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Creates a glyph run of the font at the test size and position.</summary>
        /// <param name="text">The text of the run.</param>
        /// <param name="glyphs">The glyphs.</param>
        /// <param name="advances">The advance of each glyph.</param>
        /// <param name="offsets">The offset of each glyph, or null for none.</param>
        /// <param name="clusterMap">For each character the position of the first glyph of its cluster, or null for one glyph per character.</param>
        /// <returns>The glyph run.</returns>
        public GlyphRun CreateRun(string text, ushort[] glyphs, double[] advances, Point[]? offsets = null, ushort[]? clusterMap = null) =>
            new(_typeface, 0, false, EmSize, 1, glyphs, new(OriginX, OriginY), advances, offsets!, text.ToCharArray(), null!, clusterMap!, null!, null!);

        /// <inheritdoc/>
        public void Dispose() => Directory.Delete(_directory, true);

        /// <summary>Writes font data into a new directory.</summary>
        /// <param name="directory">The directory.</param>
        /// <param name="data">The font data.</param>
        /// <returns>The path of the font file.</returns>
        private static string Write(string directory, byte[] data)
        {
            _ = Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, "font.ttf");
            File.WriteAllBytes(path, data);
            return path;
        }
    }
}
