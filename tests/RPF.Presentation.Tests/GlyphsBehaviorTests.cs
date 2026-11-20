// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Tests how <see cref="Glyphs"/> parses its properties and builds its glyph run, as WPF does.</summary>
public sealed class GlyphsBehaviorTests
{
    /// <summary>The number two.</summary>
    private const int Two = 2;

    /// <summary>The number three.</summary>
    private const int Three = 3;

    /// <summary>The number six.</summary>
    private const int Six = 6;

    /// <summary>The glyph of the character B.</summary>
    private const ushort GlyphB = 2;

    /// <summary>The glyph of the character C.</summary>
    private const ushort GlyphC = 3;

    /// <summary>The em size used by the tests.</summary>
    private const double Em = 10;

    /// <summary>The advance of the ordinary fixture glyphs in em units.</summary>
    private const double Advance = 0.6;

    /// <summary>The scale from hundredths of an em to em units.</summary>
    private const double Hundredth = 0.01;

    /// <summary>The tolerance for computed coordinates.</summary>
    private const double Tolerance = 1e-9;

    /// <summary>The message for a Glyphs element without any text.</summary>
    private const string BothEmpty = "Glyphs Indices and UnicodeString properties cannot both be empty.";

    /// <summary>The message for a glyph without an index when there is no Unicode string.</summary>
    private const string IndexRequired = "Must have Glyph indices if no Unicode string is specified.";

    /// <summary>The message for too many comma separated values.</summary>
    private const string TooManyCommas = "Too many commas in glyph index specification.";

    /// <summary>The message for a negative advance.</summary>
    private const string NegativeAdvance = "Cannot have negative Glyph advance width.";

    /// <summary>The message for a Unicode string that is too short.</summary>
    private const string TooShort = "UnicodeString property does not contain enough characters to correspond to the contents of Indices property.";

    /// <summary>The message for a cluster without all its glyph indices.</summary>
    private const string ClusterIncomplete = "Must have all glyph indices in a Glyphs cluster.";

    /// <summary>The message for nested clusters.</summary>
    private const string NestedClusters = "Cannot nest Glyphs clusters.";

    /// <summary>The message for text before the opening bracket.</summary>
    private const string BeforeBracket = "Must have only spaces before opening bracket in a Glyphs cluster specification.";

    /// <summary>The message for a missing closing bracket.</summary>
    private const string NoBracket = "Cannot find matching bracket in Glyphs cluster specification.";

    /// <summary>The message for a misplaced separator.</summary>
    private const string Separator = "Colon separator misplaced in Glyphs cluster specification.";

    /// <summary>The message for caret stops that are not hexadecimal.</summary>
    private const string CaretDigits = "CaretStops string must contain only hexadecimal digits.";

    /// <summary>The message for too many caret stops.</summary>
    private const string CaretLength = "The number of caret stops in CaretStops string must not exceed the number of UTF16 code points by more than 1.";

    /// <summary>Verifies that characters map to the glyphs of the font and to a one to one cluster map.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task UnicodeOnlyMapsCharactersToGlyphs()
    {
        var run = Create("AB").ToGlyphRun()!;

        await Assert.That(run.GlyphIndices.Count).IsEqualTo(Two);
        await Assert.That(run.GlyphIndices[0]).IsEqualTo((ushort)1);
        await Assert.That(run.GlyphIndices[1]).IsEqualTo(GlyphB);
        await Assert.That(run.AdvanceWidths[0]).IsEqualTo(Advance * Em);
        await Assert.That(run.ClusterMap![1]).IsEqualTo((ushort)1);
    }

    /// <summary>Verifies that indices alone describe the glyphs when there is no Unicode string.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task IndicesWithoutUnicodeStringAreUsed()
    {
        var run = Create(string.Empty, "1;2;3").ToGlyphRun()!;

        await Assert.That(run.GlyphIndices.Count).IsEqualTo(Three);
        await Assert.That(run.GlyphIndices[2]).IsEqualTo(GlyphC);
        await Assert.That(run.ClusterMap).IsNull();
    }

    /// <summary>Verifies that advance and offset values override the defaults and that empty values keep them.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task AdvanceAndOffsetOverridesAreScaledToTheEmSize()
    {
        const double FirstAdvance = 30;
        const double FirstOffsetX = 5;
        const double FirstOffsetY = -5;
        const double SecondOffsetX = 3;
        var run = Create("AB", " ,30 , 5 , -5 ; 2 ,, 3 ").ToGlyphRun()!;

        await Assert.That(run.GlyphIndices[0]).IsEqualTo((ushort)1);
        await Assert.That(run.AdvanceWidths[0]).IsEqualTo(FirstAdvance * Hundredth * Em).Within(Tolerance);
        await Assert.That(run.GlyphOffsets![0].X).IsEqualTo(FirstOffsetX * Hundredth * Em).Within(Tolerance);
        await Assert.That(run.GlyphOffsets[0].Y).IsEqualTo(FirstOffsetY * Hundredth * Em).Within(Tolerance);
        await Assert.That(run.AdvanceWidths[1]).IsEqualTo(Advance * Em);
        await Assert.That(run.GlyphOffsets[1].X).IsEqualTo(SecondOffsetX * Hundredth * Em).Within(Tolerance);
    }

    /// <summary>Verifies that a cluster of two characters and one glyph maps both characters to that glyph.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ClusterOfTwoCharactersMapsToOneGlyph()
    {
        var run = Create("AB", "(2:1)3").ToGlyphRun()!;

        await Assert.That(run.GlyphIndices.Count).IsEqualTo(1);
        await Assert.That(run.ClusterMap![0]).IsEqualTo((ushort)0);
        await Assert.That(run.ClusterMap[1]).IsEqualTo((ushort)0);
    }

    /// <summary>Verifies that a cluster of one character and two glyphs advances the character after both glyphs.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ClusterOfOneCharacterMapsToTwoGlyphs()
    {
        var run = Create("AB", "(1:2)1;2").ToGlyphRun()!;

        await Assert.That(run.GlyphIndices.Count).IsEqualTo(Three);
        await Assert.That(run.ClusterMap![0]).IsEqualTo((ushort)0);
        await Assert.That(run.ClusterMap[1]).IsEqualTo(GlyphB);
        await Assert.That(run.GlyphIndices[2]).IsEqualTo(GlyphB);
    }

    /// <summary>Verifies the exception for each kind of malformed indices as WPF reports it.</summary>
    /// <param name="unicode">The Unicode string.</param>
    /// <param name="indices">The indices.</param>
    /// <param name="message">The expected message.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("", "", BothEmpty)]
    [Arguments("", ";1", IndexRequired)]
    [Arguments("A", "1,2,3,4,5", TooManyCommas)]
    [Arguments("A", "1,-5", NegativeAdvance)]
    [Arguments("AB", "1;2;3", TooShort)]
    [Arguments("A", "1;2", TooShort)]
    [Arguments("AB", "(2:2)1", ClusterIncomplete)]
    [Arguments("ABC", "(2:2)1;(1)2", NestedClusters)]
    [Arguments("A", "x(1)1", BeforeBracket)]
    [Arguments("A", "(1", NoBracket)]
    [Arguments("A", "()1", NoBracket)]
    [Arguments("A", "(1:)1", Separator)]
    public async Task MalformedIndicesThrowTheWpfMessages(string unicode, string indices, string message)
    {
        var glyphs = Create(unicode, indices);

        var error = await Assert.That(glyphs.ToGlyphRun).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo(message);
    }

    /// <summary>Verifies that values are interpreted in order, so an unreadable advance is reported before too many commas.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ValuesAreInterpretedBeforeTheCommaCountIsChecked()
    {
        var glyphs = Create("A", "1,abc,3,4,5");

        await Assert.That(glyphs.ToGlyphRun).ThrowsExactly<FormatException>();
    }

    /// <summary>Verifies the caret stop bits, and that the stops after the specification are all true.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CaretStopsAreHexadecimalBitsWithTrailingStopsSet()
    {
        var glyphs = Create("ABCDE");
        glyphs.CaretStops = "A";
        var stops = glyphs.ToGlyphRun()!.CaretStops!;

        await Assert.That(stops.Count).IsEqualTo(Six);
        await Assert.That(stops[0]).IsTrue();
        await Assert.That(stops[1]).IsFalse();
        await Assert.That(stops[2]).IsTrue();
        await Assert.That(stops[3]).IsFalse();
        await Assert.That(stops[4]).IsTrue();
        await Assert.That(stops[5]).IsTrue();
    }

    /// <summary>Verifies that the caret stop count follows the glyph count when there is no Unicode string.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CaretStopsWithoutUnicodeStringFollowTheGlyphCount()
    {
        var glyphs = Create(string.Empty, "1;2");
        glyphs.CaretStops = "0";

        await Assert.That(glyphs.ToGlyphRun()!.CaretStops!.Count).IsEqualTo(Three);
    }

    /// <summary>Verifies the exceptions for malformed caret stops, which name the property.</summary>
    /// <param name="caretStops">The caret stops.</param>
    /// <param name="message">The expected message.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("G", CaretDigits)]
    [Arguments("F", CaretLength)]
    public async Task MalformedCaretStopsThrowTheWpfMessages(string caretStops, string message)
    {
        var glyphs = Create("AB");
        glyphs.CaretStops = caretStops;

        var error = await Assert.That(glyphs.ToGlyphRun).ThrowsExactly<ArgumentException>();
        await Assert.That(error!.ParamName).IsEqualTo("CaretStops");
        await Assert.That(error.Message).StartsWith(message);
    }

    /// <summary>Verifies that a relative font URI is resolved against the base URI of the element.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RelativeFontUriUsesTheBaseUri()
    {
        var glyphs = new Glyphs { FontUri = new(GlyphsFontFixture.FileName, UriKind.Relative), UnicodeString = "A", FontRenderingEmSize = Em };
        ((IUriContext)glyphs).BaseUri = new(GlyphsFontFixture.Source, ".");

        var run = glyphs.ToGlyphRun()!;

        await Assert.That(run.GlyphTypeface.FontUri.LocalPath).IsEqualTo(GlyphsFontFixture.Source.LocalPath);
    }

    /// <summary>Verifies that a font outside the package of the element is refused when the element belongs to a package.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task FontOutsideThePackageOfTheElementIsRefused()
    {
        var glyphs = Create("A");
        ((IUriContext)glyphs).BaseUri = PackUriHelper.Create(new("file:///glyphs-package.xps"), new("/Documents/1/Pages/1.fpage", UriKind.Relative));

        await Assert.That(glyphs.ToGlyphRun).ThrowsExactly<FileFormatException>();
    }

    /// <summary>Verifies that style simulations are applied to the typeface of the run.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task StyleSimulationsAreAppliedToTheTypeface()
    {
        var glyphs = Create("A");
        glyphs.StyleSimulations = StyleSimulations.ItalicSimulation;

        await Assert.That(glyphs.ToGlyphRun()!.GlyphTypeface.StyleSimulations).IsEqualTo(StyleSimulations.ItalicSimulation);
    }

    /// <summary>Verifies that sideways glyphs use the vertical advances of the font.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SidewaysGlyphsUseTheVerticalAdvances()
    {
        var glyphs = Create("A");
        glyphs.IsSideways = true;
        var run = glyphs.ToGlyphRun()!;

        await Assert.That(run.IsSideways).IsTrue();
        await Assert.That(run.AdvanceWidths[0]).IsEqualTo(run.GlyphTypeface.AdvanceHeights[1] * Em);
    }

    /// <summary>Verifies that a missing origin comes from the alignment box, and that an odd bidi level starts at the right edge.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MissingOriginsComeFromTheAlignmentBox()
    {
        var left = Create("AB").ToGlyphRun()!;
        var rightGlyphs = Create("AB");
        rightGlyphs.BidiLevel = 1;
        var right = rightGlyphs.ToGlyphRun()!;

        await Assert.That(left.BaselineOrigin.X).IsEqualTo(0);
        await Assert.That(left.BaselineOrigin.Y).IsEqualTo(-left.ComputeAlignmentBox().Y + 0);
        await Assert.That(Math.Abs(right.BaselineOrigin.X - (Two * Advance * Em))).IsLessThan(Tolerance);
    }

    /// <summary>Verifies that one given origin is used and the other still comes from the alignment box.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task OneGivenOriginIsKept()
    {
        const double X = 7;
        var glyphs = Create("AB");
        glyphs.OriginX = X;
        var run = glyphs.ToGlyphRun()!;

        await Assert.That(run.BaselineOrigin.X).IsEqualTo(X);
        await Assert.That(run.BaselineOrigin.Y).IsGreaterThan(0);
    }

    /// <summary>Verifies that the desired size covers the alignment box including the origin.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DesiredSizeCoversTheAlignmentBox()
    {
        const double X = 3;
        const double Y = 20;
        var glyphs = Create("AB");
        glyphs.OriginX = X;
        glyphs.OriginY = Y;
        glyphs.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var box = glyphs.ToGlyphRun()!.ComputeAlignmentBox();
        box.Offset(X, Y);

        await Assert.That(glyphs.DesiredSize.Width).IsEqualTo(Math.Max(0, box.Right));
        await Assert.That(glyphs.DesiredSize.Height).IsEqualTo(Math.Max(0, box.Bottom));
    }

    /// <summary>Verifies that rendering draws the glyph run under a guideline at the baseline.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RenderingPushesAGuidelineAtTheBaseline()
    {
        const double Y = 12;
        var glyphs = Create("AB");
        glyphs.Fill = Brushes.Black;
        glyphs.OriginX = 0;
        glyphs.OriginY = Y;
        glyphs.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        glyphs.Arrange(new(default, glyphs.DesiredSize));
        using (DrawingRecorder recorder = new())
        {
            glyphs.RenderDrawing(recorder);
        }

        var group = FindGuidelineGroup(VisualTreeHelper.GetDrawing(glyphs));

        await Assert.That(group).IsNotNull();
        var lines = group!.GuidelineSet!.GuidelinesY;
        await Assert.That(lines.Count).IsEqualTo(1);
        await Assert.That(lines[0]).IsEqualTo(Y);
        await Assert.That(group.Children.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that a changed property is parsed again.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChangedPropertiesAreParsedAgain()
    {
        var glyphs = Create("A");
        var first = glyphs.ToGlyphRun()!;
        glyphs.UnicodeString = "AB";
        var second = glyphs.ToGlyphRun()!;

        await Assert.That(first.GlyphIndices.Count).IsEqualTo(1);
        await Assert.That(second.GlyphIndices.Count).IsEqualTo(Two);
    }

    /// <summary>Finds the drawing group that holds guidelines.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <returns>The group, or null.</returns>
    private static DrawingGroup? FindGuidelineGroup(Drawing? drawing)
    {
        if (drawing is not DrawingGroup group)
        {
            return null;
        }

        if (group.GuidelineSet is not null)
        {
            return group;
        }

        foreach (var child in group.Children)
        {
            if (FindGuidelineGroup(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Creates a glyphs element that uses the fixture font.</summary>
    /// <param name="unicode">The Unicode string.</param>
    /// <param name="indices">The indices.</param>
    /// <returns>The element.</returns>
    private static Glyphs Create(string unicode, string indices = "") =>
        new() { FontUri = GlyphsFontFixture.Source, UnicodeString = unicode, Indices = indices, FontRenderingEmSize = Em };
}
