// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using RPF.FontOracle;

namespace RPF.Printing.Tests;

/// <summary>Tests that content fixed page markup cannot express is written as an image, and what is written when no rasterizer is registered.</summary>
[NotInParallel(RasterizerKey)]
public sealed class XpsRasterizedContentTests
{
    /// <summary>The key of the tests that register the process-wide visual rasterizer.</summary>
    internal const string RasterizerKey = "VisualRasterizer";

    /// <summary>The name of the attribute of a brush that holds its viewport.</summary>
    private const string ViewportAttribute = "Viewport";

    /// <summary>The width of the test pages.</summary>
    private const double PageWidth = 400;

    /// <summary>The height of the test pages.</summary>
    private const double PageHeight = 300;

    /// <summary>The left position of the test shapes.</summary>
    private const double Left = 10;

    /// <summary>The top position of the test shapes.</summary>
    private const double Top = 20;

    /// <summary>The width of the test shapes.</summary>
    private const double ShapeWidth = 100;

    /// <summary>The height of the test shapes.</summary>
    private const double ShapeHeight = 50;

    /// <summary>The radius of the blur of the test shapes.</summary>
    private const double BlurRadius = 5;

    /// <summary>The number of pixels the image of the blurred test shape is wide: its width with the blur on both sides at 150 dots per inch.</summary>
    private const int BlurredPixelWidth = 171;

    /// <summary>The number of pixels the image of the blurred test shape is high.</summary>
    private const int BlurredPixelHeight = 93;

    /// <summary>The scale of the canvas that holds a test shape.</summary>
    private const int ScaleFactor = 2;

    /// <summary>The number of pixels the image of the blurred test shape is wide when the page cuts it to 55 units at 150 dots per inch.</summary>
    private const int CutPixelWidth = 85;

    /// <summary>The embedding flags of a font that must not be embedded.</summary>
    private const int Restricted = 0x0002;

    /// <summary>The glyph of the letter A in the test font.</summary>
    private const ushort GlyphA = 1;

    /// <summary>The size of the text of the test glyph run.</summary>
    private const double FontSize = 20;

    /// <summary>The offset of the green channel in a pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the alpha channel in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The distance of the test camera from the scene.</summary>
    private const double CameraDistance = 5;

    /// <summary>The field of view of the test camera in degrees.</summary>
    private const double FieldOfView = 45;

    /// <summary>The element that fills an area with an image.</summary>
    private const string ImageBrushElement = nameof(ImageBrush);

    /// <summary>The element that draws text.</summary>
    private const string GlyphsElement = nameof(Glyphs);

    /// <summary>The element that draws a geometry.</summary>
    private const string PathElement = nameof(System.Windows.Shapes.Path);

    /// <summary>The green channel of the color the test rasterizer fills images with.</summary>
    private const byte FillGreen = 128;

    /// <summary>Verifies a shape with a blur is written as one image that covers the blurred area, inside a canvas that keeps its name.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeIsWrittenAsAnImage()
    {
        using var scope = new RasterizerScope();
        var shape = new Rectangle { Name = "Blurred", Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape, Left, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var canvas = XpsSavedPackage.First(page, nameof(Canvas));
        var path = XpsSavedPackage.First(canvas, PathElement);
        var brush = XpsSavedPackage.First(path, ImageBrushElement);
        var images = XpsPackageParts.ReadImageParts(stream);
        var (contentType, data) = XpsPackageParts.ReadPart(stream, images[0]);
        var (width, height, rgba) = XpsPackageParts.DecodePng(data);

        await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(canvas, "Name")).IsEqualTo("Blurred");
        await Assert.That(XpsSavedPackage.Attribute(canvas, "RenderTransform")).IsNull();
        await Assert.That(XpsSavedPackage.CountElements(page, PathElement)).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(path, "Fill")).IsNull();
        await Assert.That(XpsSavedPackage.Attribute(brush, ViewportAttribute)).IsEqualTo("5,15,109.44,59.52");
        await Assert.That(images.Count).IsEqualTo(1);
        await Assert.That(contentType).IsEqualTo("image/png");
        await Assert.That(width).IsEqualTo(BlurredPixelWidth);
        await Assert.That(height).IsEqualTo(BlurredPixelHeight);
        await Assert.That(rgba[GreenOffset]).IsEqualTo(FillGreen);
        await Assert.That(rgba[AlphaOffset]).IsEqualTo(byte.MaxValue);
    }

    /// <summary>Verifies the image of a shape with an effect has the resolution of the page when a canvas above the shape scales it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeUnderAScaleIsRasterizedAtTheResolutionOfThePage()
    {
        using var scope = new RasterizerScope();
        var shape = new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } };
        var canvas = new Canvas { Width = ShapeWidth, Height = ShapeHeight, RenderTransform = new ScaleTransform(ScaleFactor, ScaleFactor) };
        _ = canvas.Children.Add(shape);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(canvas, Left, Top));

        var images = XpsPackageParts.ReadImageParts(stream);
        var (_, data) = XpsPackageParts.ReadPart(stream, images[0]);
        var (width, height, _) = XpsPackageParts.DecodePng(data);

        await Assert.That(width).IsEqualTo((BlurredPixelWidth * ScaleFactor) + 1);
        await Assert.That(height).IsEqualTo((BlurredPixelHeight * ScaleFactor) + 1);
    }

    /// <summary>Verifies the image of a shape with an effect is cut to the page.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeThatLeavesThePageIsCutToIt()
    {
        using var scope = new RasterizerScope();
        var shape = new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape, PageWidth - ShapeHeight, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var brush = XpsSavedPackage.First(page, ImageBrushElement);
        var images = XpsPackageParts.ReadImageParts(stream);
        var (_, data) = XpsPackageParts.ReadPart(stream, images[0]);
        var (width, _, _) = XpsPackageParts.DecodePng(data);

        await Assert.That(XpsSavedPackage.Attribute(brush, ViewportAttribute)).IsEqualTo("345,15,54.4,59.52");
        await Assert.That(width).IsEqualTo(CutPixelWidth);
    }

    /// <summary>Verifies a shape with an effect that lies outside the page writes no image.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeOutsideThePageIsNotWritten()
    {
        using var scope = new RasterizerScope();
        var shape = new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape, PageWidth + ShapeHeight, Top));

        await Assert.That(XpsSavedPackage.CountElements(XpsSavedPackage.ReadPage(stream, 0, 0), PathElement)).IsEqualTo(0);
        await Assert.That(XpsPackageParts.ReadImageParts(stream).Count).IsEqualTo(0);
    }

    /// <summary>Verifies the image of a shape with an effect inside a visual brush has the resolution the brush stretches the content to.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeInsideAStretchedBrushIsRasterizedAtTheResolutionOfThePage()
    {
        using var scope = new RasterizerScope();
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(CreateBrushedShape(TileMode.None, ScaleFactor), Left, Top));

        var images = XpsPackageParts.ReadImageParts(stream);
        var (width, height) = ReadImageSize(stream, images[0]);

        await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
        await Assert.That(width).IsEqualTo((BlurredPixelWidth * ScaleFactor) + 1);
        await Assert.That(height).IsEqualTo((BlurredPixelHeight * ScaleFactor) + 1);
    }

    /// <summary>Verifies the image of a shape with an effect inside a visual brush that is shown once is cut to the page.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeInsideABrushThatLeavesThePageIsCutToIt()
    {
        using var scope = new RasterizerScope();
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(CreateBrushedShape(TileMode.None, 1), PageWidth - ShapeHeight, Top));

        var images = XpsPackageParts.ReadImageParts(stream);
        var (width, _) = ReadImageSize(stream, images[0]);

        await Assert.That(width).IsEqualTo(CutPixelWidth);
    }

    /// <summary>Verifies the image of a shape with an effect inside a tiled brush is not cut to the page, because each tile repeats it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectShapeInsideATiledBrushIsNotCutToThePage()
    {
        using var scope = new RasterizerScope();
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(CreateBrushedShape(TileMode.Tile, 1), PageWidth - ShapeHeight, Top));

        var images = XpsPackageParts.ReadImageParts(stream);
        var (width, _) = ReadImageSize(stream, images[0]);

        await Assert.That(width).IsEqualTo(BlurredPixelWidth);
    }

    /// <summary>Verifies the children of a panel with an effect are part of its image and not written again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ChildrenOfAnEffectPanelAreNotWrittenSeparately()
    {
        using var scope = new RasterizerScope();
        var panel = new Canvas { Width = ShapeWidth, Height = ShapeHeight, Effect = new DropShadowEffect { BlurRadius = BlurRadius } };
        _ = panel.Children.Add(new Rectangle { Width = ShapeHeight, Height = ShapeHeight, Fill = Brushes.Red });
        _ = panel.Children.Add(new Rectangle { Width = ShapeHeight, Height = ShapeHeight, Fill = Brushes.Blue });
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(panel, Left, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);

        await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.CountElements(page, PathElement)).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.CountElements(page, ImageBrushElement)).IsEqualTo(1);
    }

    /// <summary>Verifies a visual with an effect is written as its vector content when no rasterizer is registered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EffectIsLeftOutWithoutARasterizer()
    {
        using var scope = new RasterizerScope(false);
        var shape = new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape, Left, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var path = XpsSavedPackage.First(page, PathElement);

        await Assert.That(XpsSavedPackage.Attribute(path, "Fill")).IsEqualTo("#FFFF0000");
        await Assert.That(XpsSavedPackage.CountElements(page, ImageBrushElement)).IsEqualTo(0);
        await Assert.That(XpsPackageParts.ReadImageParts(stream).Count).IsEqualTo(0);
    }

    /// <summary>Verifies video is written as the image of its current frame, placed where it is drawn.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VideoIsWrittenAsAnImage()
    {
        using var scope = new RasterizerScope();
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawVideo(new(), new(Left, Top, ShapeWidth, ShapeHeight));
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);
        var brush = XpsSavedPackage.First(XpsSavedPackage.ReadPage(stream, 0, 0), ImageBrushElement);

        await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(brush, ViewportAttribute)).IsEqualTo("10,20,100,50");
        await Assert.That(XpsPackageParts.ReadImageParts(stream).Count).IsEqualTo(1);
    }

    /// <summary>Verifies video is not written when no rasterizer is registered.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task VideoIsLeftOutWithoutARasterizer()
    {
        using var scope = new RasterizerScope(false);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawVideo(new(), new(Left, Top, ShapeWidth, ShapeHeight));
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        await Assert.That(XpsSavedPackage.CountElements(XpsSavedPackage.ReadPage(stream, 0, 0), PathElement)).IsEqualTo(0);
    }

    /// <summary>Verifies a three-dimensional viewport is written as an image of its scene.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ViewportIsWrittenAsAnImage()
    {
        using var scope = new RasterizerScope();
        var viewport = new Viewport3D { Width = ShapeWidth, Height = ShapeHeight, Camera = new PerspectiveCamera(new(0, 0, CameraDistance), new(0, 0, -1), new(0, 1, 0), FieldOfView) };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(viewport, Left, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);

        await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.CountElements(page, ImageBrushElement)).IsEqualTo(1);
        await Assert.That(XpsPackageParts.ReadImageParts(stream).Count).IsEqualTo(1);
    }

    /// <summary>Verifies a three-dimensional viewport is not written when no rasterizer is registered, because markup cannot hold a scene.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ViewportIsLeftOutWithoutARasterizer()
    {
        using var scope = new RasterizerScope(false);
        var viewport = new Viewport3D { Width = ShapeWidth, Height = ShapeHeight, Camera = new PerspectiveCamera(new(0, 0, CameraDistance), new(0, 0, -1), new(0, 1, 0), FieldOfView) };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(viewport, Left, Top));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);

        await Assert.That(XpsSavedPackage.CountElements(page, PathElement)).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.CountElements(page, ImageBrushElement)).IsEqualTo(0);
        await Assert.That(XpsPackageParts.ReadImageParts(stream).Count).IsEqualTo(0);
    }

    /// <summary>Verifies the text of a font that must not be embedded is written as an image of the text, and as outlines without a rasterizer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RestrictedFontTextIsWrittenAsAnImage()
    {
        var directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-xps-raster-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var fontPath = System.IO.Path.Combine(directory, "restricted.ttf");
            await File.WriteAllBytesAsync(fontPath, ControlledTrueTypeFont.CreateEmbedding(Restricted));
            var visual = new DrawingVisual();
            using (var context = visual.RenderOpen())
            {
                var run = new GlyphRun(new(new Uri(fontPath)), 0, false, FontSize, 1, [GlyphA], new(Left, Top), [FontSize], null!, "A".ToCharArray(), null!, null!, null!, null!);
                context.DrawGlyphRun(Brushes.Black, run);
            }

            await using var imageStream = new MemoryStream();
            await using var outlineStream = new MemoryStream();
            using (var scope = new RasterizerScope())
            {
                XpsSavedPackage.Save(imageStream, visual);
                await Assert.That(scope.Rasterizer.Calls).IsEqualTo(1);
            }

            using (new RasterizerScope(false))
            {
                XpsSavedPackage.Save(outlineStream, visual);
            }

            var image = XpsSavedPackage.ReadPage(imageStream, 0, 0);
            var outlined = XpsSavedPackage.ReadPage(outlineStream, 0, 0);

            await Assert.That(XpsSavedPackage.CountElements(image, GlyphsElement)).IsEqualTo(0);
            await Assert.That(XpsSavedPackage.CountElements(image, ImageBrushElement)).IsEqualTo(1);
            await Assert.That(XpsPackageParts.ReadImageParts(imageStream).Count).IsEqualTo(1);
            await Assert.That(XpsSavedPackage.CountElements(outlined, GlyphsElement)).IsEqualTo(0);
            await Assert.That(XpsSavedPackage.CountElements(outlined, ImageBrushElement)).IsEqualTo(0);
            await Assert.That(XpsSavedPackage.CountElements(outlined, PathElement)).IsEqualTo(1);
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>Creates a shape filled with a visual brush whose content is a blurred rectangle.</summary>
    /// <param name="tileMode">The tile mode of the brush.</param>
    /// <param name="scale">The factor the brush stretches its content by.</param>
    /// <returns>The shape.</returns>
    private static Rectangle CreateBrushedShape(TileMode tileMode, int scale)
    {
        var content = new Canvas { Width = ShapeWidth, Height = ShapeHeight };
        _ = content.Children.Add(new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = BlurRadius } });
        content.Measure(new(ShapeWidth, ShapeHeight));
        content.Arrange(new(0, 0, ShapeWidth, ShapeHeight));
        var brush = new VisualBrush(content) { TileMode = tileMode, Stretch = Stretch.Fill, Viewport = new(0, 0, 1, 1), Viewbox = new(0, 0, 1, 1) };
        return new() { Width = ShapeWidth * scale, Height = ShapeHeight * scale, Fill = brush };
    }

    /// <summary>Reads the pixel size of an image part.</summary>
    /// <param name="stream">The saved package.</param>
    /// <param name="part">The image part.</param>
    /// <returns>The width and the height.</returns>
    private static (int Width, int Height) ReadImageSize(MemoryStream stream, string part)
    {
        var (_, data) = XpsPackageParts.ReadPart(stream, part);
        var (width, height, _) = XpsPackageParts.DecodePng(data);
        return (width, height);
    }

    /// <summary>Creates a page that holds an element at a position.</summary>
    /// <param name="child">The element.</param>
    /// <param name="left">The left position.</param>
    /// <param name="top">The top position.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(UIElement child, double left, double top)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        FixedPage.SetLeft(child, left);
        FixedPage.SetTop(child, top);
        _ = page.Children.Add(child);
        return page;
    }

    /// <summary>Registers a rasterizer for the length of a test and restores the previous one.</summary>
    private sealed class RasterizerScope : IDisposable
    {
        /// <summary>The rasterizer that was registered before.</summary>
        private readonly IVisualRasterizer? _previous = ImageServices.VisualRasterizer;

        /// <summary>Initializes a new instance of the <see cref="RasterizerScope"/> class.</summary>
        /// <param name="register">True to register a rasterizer; false to leave none registered.</param>
        public RasterizerScope(bool register = true)
        {
            Rasterizer = new();
            ImageServices.VisualRasterizer = register ? Rasterizer : null;
        }

        /// <summary>Gets the rasterizer of the scope.</summary>
        public FillRasterizer Rasterizer { get; }

        /// <inheritdoc/>
        public void Dispose() => ImageServices.VisualRasterizer = _previous;
    }

    /// <summary>A rasterizer that fills every pixel with an opaque green and counts how often it is asked to draw.</summary>
    private sealed class FillRasterizer : IVisualRasterizer
    {
        /// <summary>The number of bytes in a pixel.</summary>
        private const int BytesPerPixel = 4;

        /// <summary>The offset of the red channel in a pixel.</summary>
        private const int RedOffset = 2;

        /// <summary>Gets the number of times the rasterizer was asked to draw.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY)
        {
            Calls++;
            for (var index = 0; index < pixels.Length; index += BytesPerPixel)
            {
                pixels[index] = 0;
                pixels[index + GreenOffset] = FillGreen;
                pixels[index + RedOffset] = 0;
                pixels[index + AlphaOffset] = byte.MaxValue;
            }
        }
    }
}
