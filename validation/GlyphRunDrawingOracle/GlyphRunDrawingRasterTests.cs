using System.Collections.Concurrent;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.FontOracle;

public class GlyphRunDrawingRasterTests
{
    private const int Size = 128;

    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(0, true)]
    public async Task Raster_TranslatedBaselineMatchesTranslatedDrawing(int bidiLevel, bool sideways)
    {
        var font = CreateFont();
        var first = CreateDrawing(font, new Point(65, 64), bidiLevel, sideways, Brushes.Black);
        var second = CreateDrawing(font, new Point(73, 70), bidiLevel, sideways, Brushes.Black);
        var original = Render(first);
        var shifted = Render(second);
        var group = new DrawingGroup { Transform = new TranslateTransform(8, 6) };
        group.Children.Add(first);
        var transformed = Render(group);

        await Assert.That(CountInk(original)).IsGreaterThan(0);
        await Assert.That(shifted.SequenceEqual(transformed)).IsTrue();
        await Assert.That(ShiftMatches(original, shifted, 8, 6)).IsTrue();
    }

    [Test]
    public async Task GlyphRun_SidewaysRightToLeftIsRejected()
    {
        var font = CreateFont();
        await Assert.That(() => CreateDrawing(font, new Point(65, 64), 1, true, Brushes.Black))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task Raster_TransparentBrushAndGroupOpacityAffectPixels()
    {
        var font = CreateFont();
        var opaque = CreateDrawing(font, new Point(40, 64), 0, false, Brushes.Black);
        var transparent = CreateDrawing(font, new Point(40, 64), 0, false, Brushes.Transparent);
        var group = new DrawingGroup { Opacity = 0.5 };
        group.Children.Add(opaque);
        var original = Render(opaque);
        var transparentPixels = Render(transparent);
        var half = Render(group);
        var alphaPairs = Enumerable.Range(0, Size * Size)
            .Select(index => (Original: original[(index * 4) + 3], Half: half[(index * 4) + 3]))
            .Where(pair => pair.Original > 0).ToArray();

        await Assert.That(alphaPairs.Length).IsGreaterThan(0);
        await Assert.That(CountInk(transparentPixels)).IsEqualTo(0);
        await Assert.That(alphaPairs.All(pair => Math.Abs((pair.Original / 2.0) - pair.Half) <= 1)).IsTrue();
    }

    [Test]
    public async Task Raster_ClipRemovesPixelsOutsideRectangle()
    {
        var font = CreateFont();
        var glyph = CreateDrawing(font, new Point(40, 64), 0, false, Brushes.Black);
        var group = new DrawingGroup { ClipGeometry = new RectangleGeometry(new Rect(0, 0, 52, Size)) };
        group.Children.Add(glyph);
        var original = Render(glyph);
        var clipped = Render(group);
        var retained = 0;
        var removed = 0;
        var differentInside = 0;
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var offset = ((y * Size) + x) * 4 + 3;
                if (x < 52)
                {
                    retained += clipped[offset] > 0 ? 1 : 0;
                    differentInside += original[offset] != clipped[offset] ? 1 : 0;
                }
                else
                {
                    removed += original[offset] > 0 && clipped[offset] == 0 ? 1 : 0;
                    differentInside += clipped[offset] > 0 ? 1 : 0;
                }
            }
        }

        await Assert.That(retained).IsGreaterThan(0);
        await Assert.That(removed).IsGreaterThan(0);
        await Assert.That(differentInside).IsEqualTo(0);
    }

    [Test]
    public async Task Raster_DrawingImageAndDrawingBrushRenderGlyphInk()
    {
        var font = CreateFont();
        var glyph = CreateDrawing(font, new Point(40, 64), 0, false, Brushes.Black);
        var bounds = glyph.Bounds;
        var image = new DrawingImage(glyph);
        var imageDrawing = new DrawingGroup();
        using (var context = imageDrawing.Open())
        {
            context.DrawImage(image, bounds);
        }

        var brush = new DrawingBrush(glyph)
        {
            Viewbox = bounds,
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewport = bounds,
            ViewportUnits = BrushMappingMode.Absolute,
            Stretch = Stretch.Fill,
            TileMode = TileMode.None,
        };
        var brushDrawing = new GeometryDrawing(brush, null, new RectangleGeometry(bounds));
        var directPixels = Render(glyph);
        var imagePixels = Render(imageDrawing);
        var brushPixels = Render(brushDrawing);

        await Assert.That(CountInk(directPixels)).IsGreaterThan(0);
        await Assert.That(CountInk(imagePixels)).IsGreaterThan(0);
        await Assert.That(CountInk(brushPixels)).IsGreaterThan(0);
        await Assert.That(OverlapsInk(directPixels, imagePixels)).IsTrue();
        await Assert.That(OverlapsInk(directPixels, brushPixels)).IsTrue();
    }

    [Test]
    [Arguments(0, false)]
    [Arguments(1, false)]
    [Arguments(0, true)]
    public async Task Raster_GlyphGeometryCoversSameGeneralArea(int bidiLevel, bool sideways)
    {
        var font = CreateFont();
        var glyph = CreateDrawing(font, new Point(65, 64), bidiLevel, sideways, Brushes.Red);
        var geometry = new GeometryDrawing(Brushes.Red, null, glyph.GlyphRun.BuildGeometry());
        var glyphPixels = Render(glyph);
        var geometryPixels = Render(geometry);
        var intersection = 0;
        var union = 0;
        var correctlyColored = true;
        for (var index = 0; index < Size * Size; index++)
        {
            var offset = index * 4;
            var glyphInk = glyphPixels[offset + 3] > 0;
            var geometryInk = geometryPixels[offset + 3] > 0;
            intersection += glyphInk && geometryInk ? 1 : 0;
            union += glyphInk || geometryInk ? 1 : 0;
            correctlyColored &= glyphPixels[offset] == 0 && glyphPixels[offset + 1] == 0;
        }

        // Text rasterization can use font hinting, so outlines need not have identical edge coverage.
        await Assert.That(union).IsGreaterThan(0);
        await Assert.That((double)intersection / union).IsGreaterThan(0.6);
        await Assert.That(correctlyColored).IsTrue();
    }

    private static GlyphTypeface CreateFont()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-raster-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "fixture.ttf");
        File.WriteAllBytes(path, ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N"), null, null)));
        RasterFontFileLifetime.Paths.Add(path);
        return new GlyphTypeface(new Uri(path));
    }

    private static GlyphRunDrawing CreateDrawing(GlyphTypeface font, Point origin, int bidiLevel, bool sideways, Brush brush)
    {
        var run = new GlyphRun(font, bidiLevel, sideways, 40, 1.0f, [1, 2], origin, [25.0, 25.0], [new Point(1, 2), new Point(-1, 3)], null, null, null, null, null);
        return new GlyphRunDrawing(brush, run);
    }

    private static byte[] Render(Drawing drawing)
    {
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawDrawing(drawing);
        }

        var bitmap = new RenderTargetBitmap(Size, Size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels = new byte[Size * Size * 4];
        bitmap.CopyPixels(pixels, Size * 4, 0);
        return pixels;
    }

    private static int CountInk(byte[] pixels) => Enumerable.Range(0, Size * Size).Count(index => pixels[(index * 4) + 3] > 0);

    private static bool OverlapsInk(byte[] first, byte[] second) => Enumerable.Range(0, Size * Size)
        .Any(index => first[(index * 4) + 3] > 0 && second[(index * 4) + 3] > 0);

    private static bool ShiftMatches(byte[] original, byte[] shifted, int dx, int dy)
    {
        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var expected = x >= dx && y >= dy ? original[(((y - dy) * Size) + x - dx) * 4 + 3] : 0;
                if (shifted[(((y * Size) + x) * 4) + 3] != expected)
                {
                    return false;
                }
            }
        }

        return true;
    }
}

public static class RasterFontFileLifetime
{
    internal static ConcurrentBag<string> Paths { get; } = [];

    [After(Assembly)]
    public static void DeleteFontFiles()
    {
        foreach (var path in Paths)
        {
            File.Delete(path);
            Directory.Delete(Path.GetDirectoryName(path)!);
        }
    }
}
