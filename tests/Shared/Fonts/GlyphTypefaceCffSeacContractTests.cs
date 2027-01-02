// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Windows;
using System.Windows.Media;
using static RPF.FontOracle.ControlledTrueTypeFont;

namespace RPF.FontOracle;

/// <summary>Checks CFF1 Type 2 endchar composites through public glyph metrics and outlines.</summary>
public sealed class GlyphTypefaceCffSeacContractTests
{
    /// <summary>The unshifted base path.</summary>
    private const string BasePath = "M10,-20L90,-20 90,-120z";

    /// <summary>The accent path at the default translation.</summary>
    private const string AccentPath = "M140,-325L150,-325 150,-345z";

    /// <summary>The unshifted glyph-zero path.</summary>
    private const string NotdefPath = "M30,-30L40,-30 40,-60z";

    /// <summary>The glyph-zero path at the default accent translation.</summary>
    private const string TranslatedNotdefPath = "M155,-330L165,-330 165,-360z";

    /// <summary>The usual glyph index for the composite.</summary>
    private const ushort CompositeGlyph = 1;

    /// <summary>The unaffected glyph index.</summary>
    private const ushort ControlGlyph = 5;

    /// <summary>The composite glyph index when glyph one is the base.</summary>
    private const ushort LateCompositeGlyph = 6;

    /// <summary>A horizontal stem with a width delta of 33.</summary>
    private const string StemPrefix = "FF002100008B9501";

    /// <summary>The invariant text for empty bounds.</summary>
    private const string EmptyBounds = "Empty";

    /// <summary>The default offset and the StandardEncoding code for space twice.</summary>
    private const string TwoSpaces = "125 300 32 32";

    /// <summary>The fixture Charset choices.</summary>
    private enum Charset
    {
        /// <summary>Uses predefined ISOAdobe names.</summary>
        IsoAdobe = 0,

        /// <summary>Uses the predefined Expert selector.</summary>
        Expert = 1,

        /// <summary>Uses predefined ExpertSubset names.</summary>
        ExpertSubset = 2,

        /// <summary>Lists a SID for each glyph.</summary>
        Explicit,

        /// <summary>Stores SIDs in ranges with 8-bit counts.</summary>
        Range8,

        /// <summary>Stores SIDs in ranges with 16-bit counts.</summary>
        Range16,

        /// <summary>Assigns the same SID to two glyphs.</summary>
        DuplicateSid,

        /// <summary>Uses an unsupported charset format.</summary>
        Invalid,
    }

    /// <summary>The fixture FontEncoding choices.</summary>
    private enum FontEncoding
    {
        /// <summary>Uses the default fixture settings.</summary>
        Standard = 0,

        /// <summary>Uses the predefined Expert selector.</summary>
        Expert = 1,

        /// <summary>Maps private font codes to the glyphs.</summary>
        Custom,
    }

    /// <summary>The fixture Variant choices.</summary>
    private enum Variant
    {
        /// <summary>Uses the default fixture settings.</summary>
        Standard,

        /// <summary>Draws a visible glyph-zero outline.</summary>
        DrawNotdef,

        /// <summary>Uses a width-only accent program.</summary>
        EmptyAccentWithWidth,

        /// <summary>Uses a default-width empty accent.</summary>
        EmptyAccent,

        /// <summary>Uses an invalid accent program.</summary>
        MalformedAccent,

        /// <summary>Uses an invalid base program.</summary>
        MalformedBase,

        /// <summary>Replaces the base with a nested composite.</summary>
        NestedBase,

        /// <summary>Replaces the accent with a nested composite.</summary>
        NestedAccent,

        /// <summary>Assigns the root a name used by a component.</summary>
        SelfReference,

        /// <summary>Moves the composite to glyph six.</summary>
        CompositeAtGlyphSix,

        /// <summary>Places endchar in a global subroutine.</summary>
        GlobalEndChar,

        /// <summary>Places endchar in a local subroutine.</summary>
        LocalEndChar,

        /// <summary>Exercises transient writes and reads across glyphs.</summary>
        TransientStorage,

        /// <summary>Consumes random operands across glyphs.</summary>
        RandomSequence,
    }

    /// <summary>Enumerates the programs and public glyph data measured with WPF 10.0.13.</summary>
    /// <returns>Standalone fonts with the selected glyph and its expected snapshot.</returns>
    public static IEnumerable<(string Description, Func<byte[]> CreateFont, ushort Glyph, GlyphSnapshot Expected)> CompositeCases()
    {
        var standard = new GlyphSnapshot($"F1{AccentPath} {BasePath}", new("10,-345,140,325", "350,10,200,455,220,-20"));
        var fallback = new GlyphSnapshot("F1", new(EmptyBounds, "600,120,480,800,200,0"));
        var baseOnly = new GlyphSnapshot($"F1{BasePath}", new("10,-120,80,100", "500,10,410,680,220,-20"));
        var accentOnly = new GlyphSnapshot($"F1{AccentPath}", new("140,-345,10,20", "350,140,200,455,525,-325"));
        var repeatedBase = new GlyphSnapshot($"F1M135,-320L215,-320 215,-420z {BasePath}", new("10,-420,205,400", "600,10,385,380,220,-20"));
        var notdefAccent = new GlyphSnapshot($"F1{TranslatedNotdefPath} {BasePath}", new("10,-360,155,340", "412,10,247,440,220,-20"));
        var fallbackLate = fallback with { Data = new(EmptyBounds, "600,50,550,800,200,0") };
        yield return Case("Four operands", standard);
        yield return Case("Five operands with an explicit composite width", standard, "66 125 300 65 194");
        yield return Case("Eight-bit charset ranges", standard, charset: Charset.Range8);
        yield return Case("Sixteen-bit charset ranges", standard, charset: Charset.Range16);
        yield return Case("StandardEncoding codes with custom font encoding", standard, encoding: FontEncoding.Custom);
        yield return Case(
            "Custom font encoding codes are unmapped in StandardEncoding",
            fallback with { Data = new(EmptyBounds, "500,0,500,800,200,0") },
            "125 300 101 102",
            encoding: FontEncoding.Custom);
        yield return Case("StandardEncoding codes with Expert font encoding", standard, encoding: FontEncoding.Expert);
        yield return Case("Missing custom base SID", accentOnly, "125 300 66 194");
        yield return Case("Missing custom accent SID", baseOnly, "125 300 65 195");
        yield return Case("Undefined base code", accentOnly, "125 300 0 194");
        yield return Case("Undefined accent code", baseOnly, "125 300 65 0");
        yield return Case("Width resolved by a stem", standard, prefix: StemPrefix);
        yield return Case("Extra operand after stem width", standard, "2222 125 300 65 194", prefix: StemPrefix);
        yield return Case("Same glyph used for accent and base", repeatedBase, "125 300 65 65");
        yield return Case("Missing base draws glyph zero", new($"F1{AccentPath} {NotdefPath}", new("30,-345,120,315", "350,30,200,455,230,-30")), "125 300 66 194", variant: Variant.DrawNotdef);
        yield return Case("Missing accent draws glyph zero with its width", notdefAccent, "125 300 65 195", variant: Variant.DrawNotdef);
        yield return Case(
            "Both missing components draw glyph zero",
            new($"F1{TranslatedNotdefPath} {NotdefPath}", new("30,-360,135,330", "412,30,247,440,230,-30")),
            "125 300 66 195",
            variant: Variant.DrawNotdef);
        yield return Case("Undefined code draws glyph zero", notdefAccent, "125 300 65 0", variant: Variant.DrawNotdef);
        yield return Case("Empty accent with explicit width", baseOnly with { Data = new("10,-120,80,100", "480,10,390,680,220,-20") }, variant: Variant.EmptyAccentWithWidth);
        yield return Case("Empty accent with default width", baseOnly, variant: Variant.EmptyAccent);
        yield return Case("ISOAdobe glyph names", standard, "125 300 33 34", charset: Charset.IsoAdobe);
        yield return Case("Prior nonzero move without a segment", standard, prefix: "817715");
        yield return Case("Prior zero move without a segment", standard, prefix: "8B8B15");
        yield return Case("Expert charset with both SIDs present", fallbackLate, TwoSpaces, charset: Charset.Expert, variant: Variant.CompositeAtGlyphSix);
        yield return Case("ExpertSubset charset with both SIDs present", fallbackLate, TwoSpaces, charset: Charset.ExpertSubset, variant: Variant.CompositeAtGlyphSix);
        yield return Case("ISOAdobe charset with both SIDs present", repeatedBase, TwoSpaces, charset: Charset.IsoAdobe, variant: Variant.CompositeAtGlyphSix);
        yield return Case("Endchar in a global subroutine", standard, variant: Variant.GlobalEndChar);
        yield return Case("Endchar in a local subroutine", standard, variant: Variant.LocalEndChar);
        yield return Case("Duplicate SID uses the first glyph", standard, charset: Charset.DuplicateSid);
    }

    /// <summary>Enumerates translated paths and Type 2 interpreter state cases.</summary>
    /// <returns>The programs with their outline and metric snapshots.</returns>
    public static IEnumerable<(string Description, Func<byte[]> CreateFont, ushort Glyph, GlyphSnapshot Expected)> CoordinateAndStateCases()
    {
        var positiveFraction = new GlyphSnapshot($"F1M140.5,-325.5L150.5,-325.5 150.5,-345.5z {BasePath}", new("10,-345.5,140.5,325.5", "350,10,199,454,220,-20"));
        var negativeFraction = new GlyphSnapshot($"F1M-110.5,275.5L-100.5,275.5 -100.5,255.5z {BasePath}", new("-110.5,-120,200.5,395.5", "350,-111,260,680,-76,276"));
        var random = new GlyphSnapshot(
            "F1M125.82759094238281,-325L135.8275909423828,-325 135.8275909423828,-345z M0.6524200439453125,-20L80.65242004394531,-20 80.65242004394531,-120z",
            new("0.6524200439453125,-345,135.1751708984375,325", "350,0,214,455,220,-20"));

        yield return Case("Positive fractional translation", positiveFraction, "125.5 300.5 65 194");
        yield return Case("Negative fractional translation", negativeFraction, "-125.5 -300.5 65 194");
        yield return Case(
            "Positive fixed-point move overflow",
            new($"F1M-32761,32751L-32751,32751 -32751,32731z {BasePath}", new("-32761,-120,32851,32871", "350,-32761,260,680,-32551,32751")),
            "32760 32760 65 194");
        yield return Case(
            "Minimum signed fixed-point translation",
            new($"F1M-32753,32743L-32743,32743 -32743,32723z {BasePath}", new("-32753,-120,32843,32863", "350,-32753,260,680,-32543,32743")),
            "-32768 -32768 65 194");
        yield return Case(
            "Positive fixed-point line overflow",
            new($"F1M32765,-32755L-32761,-32755 -32761,32761z {BasePath}", new("-32761,-32755,65526,65516", "350,-32761,-32415,-31955,-32561,32761")),
            "32750 32730 65 194");
        yield return Case(
            "Each component starts with fresh transient storage",
            new("F1M125,-325L135,-325 135,-345z M0,-20L80,-20 80,-120z", new("0,-345,135,325", "350,0,215,455,220,-20")),
            variant: Variant.TransientStorage);
        yield return Case("The components share the root random sequence", random, variant: Variant.RandomSequence);
    }

    /// <summary>Enumerates malformed charstrings and unsupported charset lookups.</summary>
    /// <returns>The programs with their table-metric fallback snapshot.</returns>
    public static IEnumerable<(string Description, Func<byte[]> CreateFont, ushort Glyph, GlyphSnapshot Expected)> FallbackCases()
    {
        var fallback = new GlyphSnapshot("F1", new(EmptyBounds, "600,120,480,800,200,0"));

        yield return Case("Absent ISOAdobe component names", fallback, charset: Charset.IsoAdobe);
        yield return Case("Out-of-range code", fallback, "125 300 256 194");
        yield return Case("Negative code", fallback, "125 300 -191 194");
        yield return Case("Fractional base code", fallback, "125 300 65.5 194");
        yield return Case("Fractional accent code", fallback, "125 300 65 194.5");
        yield return Case("Prior drawn contour", fallback, prefix: "817715A98B8B7705");
        yield return Case("Prior drawn contour with five operands", fallback, "66 125 300 65 194", prefix: "817715A98B8B7705");
        yield return Case("Malformed accent program", fallback, variant: Variant.MalformedAccent);
        yield return Case("Malformed base program after valid accent", fallback, variant: Variant.MalformedBase);
        yield return Case("Nested base composite", fallback, variant: Variant.NestedBase);
        yield return Case("Nested accent composite", fallback, variant: Variant.NestedAccent);
        yield return Case("Base references its own glyph", fallback, variant: Variant.SelfReference);
        yield return Case("Accent references its own glyph", fallback, "65 300 66 65", variant: Variant.SelfReference);
        yield return Case("ISOAdobe accent index past glyph count", fallback, "125 300 33 194", charset: Charset.IsoAdobe);
        yield return Case("ISOAdobe base index past glyph count", fallback, "125 300 65 34", charset: Charset.IsoAdobe);
        yield return Case("Expert charset with a present accent SID", fallback, "125 300 65 32", charset: Charset.Expert);
        yield return Case("ExpertSubset charset with a present base SID", fallback, "125 300 32 194", charset: Charset.ExpertSubset);
        yield return Case("Prior zero-length segment", fallback, prefix: "8B8B158B8B05");
        yield return Case("Six operands after a stem", fallback, "1 2 125 300 65 194", prefix: StemPrefix);
        yield return Case("Six operands at the root", fallback, "1 2 125 300 65 194");
        yield return Case("Expert charset with absent SIDs", fallback, charset: Charset.Expert);
        yield return Case("ExpertSubset charset with absent SIDs", fallback, charset: Charset.ExpertSubset);
        yield return Case("Invalid charset format", fallback, charset: Charset.Invalid);
    }

    /// <summary>Verifies figure order, translated coordinates and the metric source in standalone and TTC faces.</summary>
    /// <param name="description">The purpose of the fixture.</param>
    /// <param name="createFont">Creates the test fixture with an independent font identity.</param>
    /// <param name="glyph">The composite glyph index.</param>
    /// <param name="expected">The measured outline and metrics.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(CompositeCases))]
    [MethodDataSource(nameof(FallbackCases))]
    [MethodDataSource(nameof(CoordinateAndStateCases))]
    public async Task EndCharCompositeMatchesNative(string description, Func<byte[]> createFont, ushort glyph, GlyphSnapshot expected)
    {
        var font = createFont();
        var control = new GlyphSnapshot("F1M20,-20L40,-20 40,-40z", new("20,-40,20,20", "425,20,385,760,220,-20"));
        var standalone = GlyphTypefaceCffContractTests.CreateFace(font);
        var collection = GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1");
        foreach (var face in new[] { standalone, collection })
        {
            await AssertSnapshot(face, glyph, expected, description);
            await AssertSnapshot(face, ControlGlyph, control, "Independent control glyph");
        }
    }

    /// <summary>Applies the uniform matrix to component coordinates and the accent translation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EndCharCompositeWithUniformFontMatrix()
    {
        const double factor = .5;
        const double scale = factor / UnitsPerEm;
        var font = BuildFont("125 300 65 194", Charset.Explicit, FontEncoding.Standard, string.Empty, Variant.Standard, CffFontMatrix(scale, scale));
        var expected = new GlyphSnapshot("F1M70,-162.5L75,-162.5 75,-172.5z M5,-10L45,-10 45,-60z", new("5,-172.5,70,162.5", "175,5,100,627,210,-10"));
        await AssertSnapshot(GlyphTypefaceCffContractTests.CreateFace(font), CompositeGlyph, expected, "Standalone font with a uniform FontMatrix");
        await AssertSnapshot(GlyphTypefaceCffContractTests.CreateFace(WrapCffInCollection(font), "1"), CompositeGlyph, expected, "Collection face with a uniform FontMatrix");
    }

    /// <summary>Compares a glyph with the observed outline and all bounds-dependent metrics.</summary>
    /// <param name="face">The selected face.</param>
    /// <param name="glyph">The glyph under test.</param>
    /// <param name="expected">The native snapshot.</param>
    /// <param name="description">The purpose of the case.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertSnapshot(GlyphTypeface face, ushort glyph, GlyphSnapshot expected, string description)
    {
        const double em = UnitsPerEm;
        var outline = face.GetGlyphOutline(glyph, em, 0);
        var path = outline.ToString(CultureInfo.InvariantCulture).Replace("z M", "zM", StringComparison.Ordinal);
        var expectedPath = expected.Path.Replace("z M", "zM", StringComparison.Ordinal);
        var values = expected.Data.Metrics.Split(',');
        const int advanceIndex = 0;
        const int leftIndex = 1;
        const int rightIndex = 2;
        const int topIndex = 3;
        const int bottomIndex = 4;
        const int baselineIndex = 5;
        var advance = Scaled(values[advanceIndex]);
        var left = Scaled(values[leftIndex]);
        var right = Scaled(values[rightIndex]);
        var top = Scaled(values[topIndex]);
        var bottom = Scaled(values[bottomIndex]);
        var baseline = Scaled(values[baselineIndex]);
        using (Assert.Multiple())
        {
            await Assert.That(path).IsEqualTo(expectedPath).Because(description);
            await Assert.That(outline.Bounds).IsEqualTo(Rect.Parse(expected.Data.Bounds)).Because(description);
            await Assert.That(face.AdvanceWidths[glyph]).IsEqualTo(advance).Because(description);
            await Assert.That(face.LeftSideBearings[glyph]).IsEqualTo(left).Because(description);
            await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(right).Because(description);
            await Assert.That(face.TopSideBearings[glyph]).IsEqualTo(top).Because(description);
            await Assert.That(face.BottomSideBearings[glyph]).IsEqualTo(bottom).Because(description);
            await Assert.That(face.DistancesFromHorizontalBaselineToBlackBoxBottom[glyph]).IsEqualTo(baseline).Because(description);
        }

        static double Scaled(string value) => double.Parse(value, CultureInfo.InvariantCulture) / em;
    }

    /// <summary>Delays fixture creation until the test runs.</summary>
    /// <param name="description">The purpose of the case.</param>
    /// <param name="expected">The native snapshot.</param>
    /// <param name="operands">The composite's endchar operands.</param>
    /// <param name="charset">The glyph naming scheme.</param>
    /// <param name="encoding">The font encoding.</param>
    /// <param name="prefix">Optional initial drawing or stem instructions.</param>
    /// <param name="variant">Optional alternate glyph programs or assignments.</param>
    /// <returns>A test case with its selected glyph.</returns>
    private static (string Description, Func<byte[]> CreateFont, ushort Glyph, GlyphSnapshot Expected) Case(
        string description,
        GlyphSnapshot expected,
        string operands = "125 300 65 194",
        Charset charset = Charset.Explicit,
        FontEncoding encoding = FontEncoding.Standard,
        string prefix = "",
        Variant variant = Variant.Standard) =>
        (description, () => BuildFont(operands, charset, encoding, prefix, variant),
            variant == Variant.CompositeAtGlyphSix ? LateCompositeGlyph : CompositeGlyph, expected);

    /// <summary>Builds the named CFF glyphs for the selected composite program.</summary>
    /// <param name="operands">The composite's endchar operands.</param>
    /// <param name="charset">The glyph naming scheme.</param>
    /// <param name="encoding">The font encoding.</param>
    /// <param name="prefix">Optional initial drawing or stem instructions.</param>
    /// <param name="variant">Optional alternate glyph programs or assignments.</param>
    /// <param name="fontMatrix">Optional uniform matrix metadata.</param>
    /// <returns>The standalone font bytes.</returns>
    private static byte[] BuildFont(string operands, Charset charset, FontEncoding encoding, string prefix, Variant variant, byte[]? fontMatrix = null)
    {
        const byte endChar = 14;
        byte[] empty = [endChar];
        byte[] control = Convert.FromHexString("FF001900009F9F159F8B8B9F050E");
        byte[] notdef = variant == Variant.DrawNotdef ? Convert.FromHexString("FF000C0000A9A915958B8BA9050E") : empty;
        var (baseGlyph, accentGlyph) = ComponentPrograms(variant);
        var statePrefix = variant switch
        {
            // Put 7 into slot zero so the accent can check that it starts with fresh transient storage.
            Variant.TransientStorage => "928B0C14",

            // Consume the first random number before the accent and base consume the next two.
            Variant.RandomSequence => "0C170C12",
            _ => string.Empty,
        };
        byte[] composite = [.. Convert.FromHexString(statePrefix + prefix), .. EncodeOperands(operands), endChar];

        byte[] root = variant switch
        {
            Variant.CompositeAtGlyphSix => baseGlyph,
            Variant.GlobalEndChar => Convert.FromHexString("201D"),
            Variant.LocalEndChar => Convert.FromHexString("200A"),
            _ => composite,
        };
        byte[] last = variant == Variant.CompositeAtGlyphSix ? composite : empty;
        byte[] fourth = variant is Variant.NestedBase or Variant.NestedAccent ? Convert.FromHexString("FF002D0000C7C715C78B8BC7050E") : empty;
        var charsetBytes = CharsetBytes(charset, variant);
        byte[] encodingBytes = encoding == FontEncoding.Custom ? Convert.FromHexString("0006646566676869") : [];
        return CreateCffWithCharset(
            [notdef, root, baseGlyph, accentGlyph, fourth, control, last],
            (charsetBytes, (int)charset),
            encodingBytes,
            (int)encoding,
            variant == Variant.LocalEndChar ? [composite] : null,
            variant == Variant.GlobalEndChar ? [composite] : null,
            fontMatrix);
    }

    /// <summary>Encodes the component programs with independently selected widths and contour starts.</summary>
    /// <param name="variant">The behavior under test.</param>
    /// <returns>The base and accent charstrings.</returns>
    private static (byte[] Base, byte[] Accent) ComponentPrograms(Variant variant)
    {
        const string malformed = "8B8B1505";
        const byte endChar = 14;
        byte[] nested = [.. EncodeOperands("40 100 67 196"), endChar];
        var baseGlyph = variant switch
        {
            Variant.MalformedBase => Convert.FromHexString(malformed),
            Variant.NestedBase => nested,
            Variant.TransientStorage => Convert.FromHexString("FF00C800008B0C159F15DB8B8BEF050E"),
            Variant.RandomSequence => Convert.FromHexString("FF00C800000C179F15DB8B8BEF050E"),
            _ => Convert.FromHexString("FF00C80000959F15DB8B8BEF050E"),
        };
        byte[] accent = variant switch
        {
            Variant.EmptyAccentWithWidth => Convert.FromHexString("FF005000000E"),
            Variant.EmptyAccent => [endChar],
            Variant.MalformedAccent => Convert.FromHexString(malformed),
            Variant.NestedAccent => nested,
            Variant.TransientStorage => Convert.FromHexString("FFFFCE00008B0C15A415958B8B9F05978B0C140E"),
            Variant.RandomSequence => Convert.FromHexString("FFFFCE00000C17A415958B8B9F050E"),
            _ => Convert.FromHexString("FFFFCE00009AA415958B8B9F050E"),
        };
        return (baseGlyph, accent);
    }

    /// <summary>Encodes the space-separated fixture operands in signed 16.16 form.</summary>
    /// <param name="operands">The decimal design values.</param>
    /// <returns>The Type 2 operand bytes.</returns>
    private static byte[] EncodeOperands(string operands)
    {
        var bytes = new List<byte>();
        foreach (var operand in operands.Split(' '))
        {
            bytes.AddRange(CffFixed(double.Parse(operand, CultureInfo.InvariantCulture)));
        }

        return [.. bytes];
    }

    /// <summary>Writes the custom charset, if selected, in the fixture's glyph index order.</summary>
    /// <param name="charset">The requested naming scheme.</param>
    /// <param name="variant">The selected glyph assignments.</param>
    /// <returns>The charset bytes or an empty array for a predefined charset.</returns>
    private static byte[] CharsetBytes(Charset charset, Variant variant) => charset switch
        {
            Charset.Explicit when variant == Variant.SelfReference => Convert.FromHexString("0000220023007D0024007F0003"),
            Charset.Explicit => Convert.FromHexString("0000AB0022007D0024007F0003"),
            Charset.DuplicateSid => Convert.FromHexString("0000AB0022007D0022007F0003"),
            Charset.Invalid => Convert.FromHexString("0300AB0022007D0024007F0003"),
            Charset.Range8 => Convert.FromHexString("0100AB00002200007D00000102"),
            Charset.Range16 => Convert.FromHexString("0200AB000000220000007D000000010002"),
            _ => [],
        };

    /// <summary>Records the public glyph data in design units.</summary>
    /// <param name="Path">The invariant path with figure order preserved.</param>
    /// <param name="Data">The outline bounds and the advance width, left, right, top, bottom and baseline-to-bottom metrics.</param>
    public sealed record GlyphSnapshot(string Path, (string Bounds, string Metrics) Data);
}
