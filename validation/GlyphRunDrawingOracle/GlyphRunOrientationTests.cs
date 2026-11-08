using System.Windows;
using System.Windows.Media;

public class GlyphRunOrientationTests
{
    [Test]
    public async Task Bounds_SpaceGlyph_HasNoInkArea()
    {
        var run = CreateRun(' ', 0, false);
        var bounds = new GlyphRunDrawing(Brushes.Black, run).Bounds;

        await Assert.That(bounds.IsEmpty).IsTrue();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Bounds_SidewaysGlyph_UsesInkBoundsAtBaseline(bool isSideways)
    {
        var run = CreateRun('A', 0, isSideways);
        var ink = run.ComputeInkBoundingBox();
        ink.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        var bounds = new GlyphRunDrawing(Brushes.Black, run).Bounds;

        await Assert.That(bounds.IsEmpty).IsFalse();
        await Assert.That(bounds).IsEqualTo(ink);
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task Bounds_BidirectionalGlyph_UsesInkBoundsAtBaseline(int bidiLevel)
    {
        var font = new GlyphTypeface(new Uri(@"C:\Windows\Fonts\arial.ttf"));
        var run = new GlyphRun(
            font, bidiLevel, false, 30, 1.0f,
            [font.CharacterToGlyphMap['A'], font.CharacterToGlyphMap['B']],
            new Point(11, 23), [20.0, 15.0], [new Point(2, 3), new Point(-1, 4)],
            null, null, null, null, null);
        var ink = run.ComputeInkBoundingBox();
        ink.Offset(run.BaselineOrigin.X, run.BaselineOrigin.Y);
        var bounds = new GlyphRunDrawing(Brushes.Black, run).Bounds;

        await Assert.That(bounds.IsEmpty).IsFalse();
        await Assert.That(bounds).IsEqualTo(ink);
    }

    private static GlyphRun CreateRun(char character, int bidiLevel, bool isSideways)
    {
        var font = new GlyphTypeface(new Uri(@"C:\Windows\Fonts\arial.ttf"));
        var glyph = font.CharacterToGlyphMap[character];
        return new GlyphRun(font, bidiLevel, isSideways, 30, 1.0f, [glyph], new Point(11, 23), [20.0], null, null, null, null, null, null);
    }
}
