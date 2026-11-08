using System.Windows;
using System.Windows.Media;

public class GlyphRunDrawingContainersTests
{
    [Test]
    public async Task NestedGroups_UnionTransformAndClipGlyphBounds()
    {
        var glyph = CreateGlyph();
        var glyphBounds = glyph.Bounds;
        var inner = new DrawingGroup { Transform = new TranslateTransform(100, 200) };
        inner.Children.Add(glyph);
        var transformed = glyphBounds;
        transformed.Offset(100, 200);
        var outer = new DrawingGroup();
        outer.Children.Add(inner);
        outer.Children.Add(new GeometryDrawing(Brushes.Black, null, new RectangleGeometry(new Rect(0, 0, 5, 7))));
        var expected = transformed;
        expected.Union(new Rect(0, 0, 5, 7));
        var before = outer.Bounds;
        var clip = new Rect(100, 200, 10, 10);
        outer.ClipGeometry = new RectangleGeometry(clip);
        var clippedExpected = transformed;
        clippedExpected.Intersect(clip);
        var clipped = outer.Bounds;
        glyph.ForegroundBrush = null;
        var withoutGlyph = outer.Bounds;
        await Assert.That(before).IsEqualTo(expected);
        await Assert.That(clipped).IsEqualTo(clippedExpected);
        await Assert.That(withoutGlyph.IsEmpty).IsTrue();
    }

    [Test]
    public async Task DrawingImage_TracksGlyphAndGroupBounds()
    {
        var glyph = CreateGlyph();
        var bounds = glyph.Bounds;
        var group = new DrawingGroup();
        group.Children.Add(glyph);
        var image = new DrawingImage(group);
        var width = image.Width;
        var height = image.Height;
        glyph.ForegroundBrush = null;
        var emptyWidth = image.Width;
        var emptyHeight = image.Height;
        glyph.ForegroundBrush = Brushes.Black;
        var restoredWidth = image.Width;
        var restoredHeight = image.Height;
        await Assert.That(width).IsEqualTo(bounds.Width);
        await Assert.That(height).IsEqualTo(bounds.Height);
        await Assert.That(emptyWidth).IsEqualTo(0);
        await Assert.That(emptyHeight).IsEqualTo(0);
        await Assert.That(restoredWidth).IsEqualTo(width);
        await Assert.That(restoredHeight).IsEqualTo(height);
    }

    [Test]
    public async Task DrawingBrush_GlyphContentsTrackBrushChanges()
    {
        var glyph = CreateGlyph();
        var expected = glyph.Bounds;
        var brush = new DrawingBrush(glyph);
        var paintedGeometry = new GeometryDrawing(brush, null, new RectangleGeometry(new Rect(0, 0, 70, 80)));
        var paintedImage = new DrawingImage(paintedGeometry);
        var contentBounds = brush.Drawing.Bounds;
        glyph.ForegroundBrush = null;
        var empty = brush.Drawing.Bounds;
        var paintedBounds = paintedGeometry.Bounds;
        var paintedWidth = paintedImage.Width;
        var paintedHeight = paintedImage.Height;
        glyph.ForegroundBrush = Brushes.Black;
        var restored = brush.Drawing.Bounds;
        await Assert.That(contentBounds).IsEqualTo(expected);
        await Assert.That(empty.IsEmpty).IsTrue();
        await Assert.That(restored).IsEqualTo(expected);
        await Assert.That(paintedBounds).IsEqualTo(new Rect(0, 0, 70, 80));
        await Assert.That(paintedWidth).IsEqualTo(70);
        await Assert.That(paintedHeight).IsEqualTo(80);
    }

    private static GlyphRunDrawing CreateGlyph()
    {
        var font = new GlyphTypeface(new Uri(@"C:\Windows\Fonts\arial.ttf"));
        var run = new GlyphRun(font, 0, false, 30, 1.0f, [font.CharacterToGlyphMap['A']], new Point(11, 23), [20.0], null, null, null, null, null, null);
        return new GlyphRunDrawing(Brushes.Black, run);
    }
}
