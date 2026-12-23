// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace RPF.Printing.Tests;

/// <summary>Tests the fixed page markup the serialization manager writes for visuals.</summary>
public sealed class XpsVisualMarkupTests
{
    /// <summary>The width of the test pages.</summary>
    private const double PageWidth = 400;

    /// <summary>The native opaque red XPS color.</summary>
    private const string NativeRed = "#FFFF0000";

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

    /// <summary>The opacity of a half transparent shape.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The thickness of the test stroke.</summary>
    private const double StrokeThickness = 2;

    /// <summary>The pixel size of the test bitmap.</summary>
    private const int BitmapSize = 4;

    /// <summary>The resolution of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The number of pages that share the test bitmap.</summary>
    private const int TwoPages = 2;

    /// <summary>The element that draws a geometry.</summary>
    private const string PathElement = "Path";

    /// <summary>The element that groups content.</summary>
    private const string CanvasElement = "Canvas";

    /// <summary>The attribute that holds an opacity.</summary>
    private const string OpacityAttribute = "Opacity";

    /// <summary>The attribute that holds a geometry.</summary>
    private const string DataAttribute = "Data";

    /// <summary>Checks that native text serialization keeps text, em size, fill and its font part reference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextMatchesNativeFontResourceContract()
    {
        const int em = 20;
        var text = new TextBlock { Text = "AB", FontFamily = new(OperatingSystem.IsLinux() ? "DejaVu Sans" : "Arial"), FontSize = em, Foreground = Brushes.Red };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(text));
        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var glyphs = XpsSavedPackage.First(page, nameof(Glyphs));
        await Assert.That((string?)glyphs.Attribute(nameof(Glyphs.UnicodeString))).IsEqualTo("AB");
        await Assert.That((string?)glyphs.Attribute("FontRenderingEmSize")).IsEqualTo("20");
        await Assert.That((string?)glyphs.Attribute("Fill")).IsEqualTo(NativeRed);
        await Assert.That((string?)glyphs.Attribute("FontUri")).IsNotNull();
    }

    /// <summary>Checks native WPF fixed-page dimensions and premultiplied-independent solid colors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SolidRectangleMatchesNativePageContract()
    {
        var shape = new Rectangle
        {
            Width = ShapeWidth,
            Height = ShapeHeight,
            Fill = Brushes.Red,
            Stroke = Brushes.Blue,
            StrokeThickness = StrokeThickness,
        };
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape));
        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var path = XpsSavedPackage.First(page, PathElement);
        await Assert.That((string?)page.Attribute("Width")).IsEqualTo("400");
        await Assert.That((string?)page.Attribute("Height")).IsEqualTo("300");
        await Assert.That((string?)path.Attribute("Fill")).IsEqualTo(NativeRed);
        await Assert.That((string?)path.Attribute("Stroke")).IsEqualTo("#FF0000FF");
        await Assert.That((string?)path.Attribute(nameof(StrokeThickness))).IsEqualTo("2");
    }

    /// <summary>Verifies the position, transform, clip, opacity, name and link of an element become a canvas around its path.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ElementStateBecomesACanvas()
    {
        var shape = new Rectangle
        {
            Name = "Box",
            Width = ShapeWidth,
            Height = ShapeHeight,
            Fill = Brushes.Red,
            Stroke = Brushes.Blue,
            StrokeThickness = StrokeThickness,
            StrokeDashArray = [1, StrokeThickness, 1],
            Opacity = HalfOpacity,
            Clip = new RectangleGeometry(new(0, 0, ShapeHeight, ShapeHeight)),
        };
        FixedPage.SetLeft(shape, Left);
        FixedPage.SetTop(shape, Top);
        FixedPage.SetNavigateUri(shape, new("https://example.org/"));
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, CreatePage(shape));

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var canvas = XpsSavedPackage.First(page, CanvasElement);
        var path = XpsSavedPackage.First(canvas, PathElement);

        await Assert.That(XpsSavedPackage.Attribute(canvas, "Name")).IsEqualTo("Box");
        await Assert.That(XpsSavedPackage.Attribute(canvas, "RenderTransform")).IsEqualTo("1,0,0,1,10,20");
        await Assert.That(XpsSavedPackage.Attribute(canvas, OpacityAttribute)).IsEqualTo("0.5");
        await Assert.That(XpsSavedPackage.Attribute(canvas, "Clip")).IsEqualTo("M0,0L50,0 50,50 0,50z");
        await Assert.That(XpsSavedPackage.Attribute(canvas, "FixedPage.NavigateUri")).IsEqualTo("https://example.org/");
        await Assert.That(XpsSavedPackage.Attribute(path, "Fill")).IsEqualTo(NativeRed);
        await Assert.That(XpsSavedPackage.Attribute(path, "Stroke")).IsEqualTo("#FF0000FF");
        await Assert.That(XpsSavedPackage.Attribute(path, nameof(StrokeThickness))).IsEqualTo("2");
        await Assert.That(XpsSavedPackage.Attribute(path, "StrokeDashArray")).IsEqualTo("1 2 1 1 2 1");
        await Assert.That(XpsSavedPackage.Attribute(path, DataAttribute)).IsNotNull();
    }

    /// <summary>Verifies gradients are written in page units with their stops, mapped from the bounds of the shape they fill.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task GradientsUseAbsoluteCoordinates()
    {
        var bounds = new Rect(Left, Top, ShapeWidth, ShapeHeight);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new LinearGradientBrush(Colors.Red, Colors.Blue, new(0, 0), new(1, 0)) { Opacity = HalfOpacity }, null, bounds);
            context.DrawRectangle(new RadialGradientBrush(Colors.White, Colors.Black) { SpreadMethod = GradientSpreadMethod.Reflect }, null, bounds);
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var linear = XpsSavedPackage.First(page, nameof(LinearGradientBrush));
        var radial = XpsSavedPackage.First(page, nameof(RadialGradientBrush));

        await Assert.That(XpsSavedPackage.Attribute(linear, "MappingMode")).IsEqualTo("Absolute");
        await Assert.That(XpsSavedPackage.Attribute(linear, "StartPoint")).IsEqualTo("10,20");
        await Assert.That(XpsSavedPackage.Attribute(linear, "EndPoint")).IsEqualTo("110,20");
        await Assert.That(XpsSavedPackage.Attribute(linear, OpacityAttribute)).IsEqualTo("0.5");
        await Assert.That(XpsSavedPackage.CountElements(linear, nameof(GradientStop))).IsEqualTo(TwoPages);
        await Assert.That(XpsSavedPackage.Attribute(radial, "Center")).IsEqualTo("60,45");
        await Assert.That(XpsSavedPackage.Attribute(radial, "GradientOrigin")).IsEqualTo("60,45");
        await Assert.That(XpsSavedPackage.Attribute(radial, "RadiusX")).IsEqualTo("50");
        await Assert.That(XpsSavedPackage.Attribute(radial, "RadiusY")).IsEqualTo("25");
        await Assert.That(XpsSavedPackage.Attribute(radial, "SpreadMethod")).IsEqualTo("Reflect");
    }

    /// <summary>Verifies a bitmap is written once for a document and related to every page that draws it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BitmapIsWrittenOnceAndRelatedToEachPage()
    {
        var bitmap = new WriteableBitmap(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null);
        var document = new FixedDocument();
        for (var index = 0; index < TwoPages; index++)
        {
            _ = document.Pages.Add(new() { Child = CreatePage(new Image { Source = bitmap, Width = ShapeWidth, Height = ShapeHeight, Stretch = Stretch.Fill }) });
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, document);

        var images = XpsSavedPackage.ReadPageImages(stream);
        var brush = XpsSavedPackage.First(XpsSavedPackage.ReadPage(stream, 0, 1), nameof(ImageBrush));

        await Assert.That(images.Count).IsEqualTo(TwoPages);
        await Assert.That(images[0].Count).IsEqualTo(1);
        await Assert.That(images[1]).IsEquivalentTo(images[0]);
        await Assert.That(images[0][0]).EndsWith(".png");
        await Assert.That(XpsSavedPackage.Attribute(brush, nameof(ImageSource))).IsEqualTo(images[0][0]);
        await Assert.That(XpsSavedPackage.Attribute(brush, nameof(Viewbox))).IsEqualTo("0,0,4,4");
        await Assert.That(XpsSavedPackage.Attribute(brush, "Viewport")).IsEqualTo("0,0,100,50");
        await Assert.That(XpsSavedPackage.Attribute(brush, "ViewboxUnits")).IsEqualTo("Absolute");
        await Assert.That(XpsSavedPackage.Attribute(brush, nameof(TileMode))).IsEqualTo("None");
    }

    /// <summary>Verifies collapsed and fully transparent elements, transparent fills and a white page background write nothing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvisibleContentIsLeftOut()
    {
        var page = CreatePage(
            new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Visibility = Visibility.Collapsed },
            new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Opacity = 0 },
            new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Transparent, Stroke = null });
        page.Background = Brushes.White;
        var colored = CreatePage();
        colored.Background = Brushes.Beige;
        await using var plainStream = new MemoryStream();
        await using var coloredStream = new MemoryStream();
        XpsSavedPackage.Save(plainStream, page);
        XpsSavedPackage.Save(coloredStream, colored);

        var plainPage = XpsSavedPackage.ReadPage(plainStream, 0, 0);
        var coloredPage = XpsSavedPackage.ReadPage(coloredStream, 0, 0);

        await Assert.That(XpsSavedPackage.CountElements(plainPage, CanvasElement)).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.CountElements(plainPage, PathElement)).IsEqualTo(0);
        await Assert.That(XpsSavedPackage.CountElements(coloredPage, PathElement)).IsEqualTo(1);
        await Assert.That(XpsSavedPackage.Attribute(XpsSavedPackage.First(coloredPage, PathElement), DataAttribute)).IsEqualTo("M0,0L400,0 400,300 0,300z");
    }

    /// <summary>Verifies pushed drawing state and drawing groups become nested canvases, and a transformed geometry keeps its transform.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PushedStateAndDrawingGroupsBecomeCanvases()
    {
        var group = new DrawingGroup { Opacity = HalfOpacity };
        group.Children.Add(new GeometryDrawing(Brushes.Green, new(Brushes.Black, StrokeThickness) { LineJoin = PenLineJoin.Round }, new EllipseGeometry(new(Left, Top), Left, Left)));
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.PushTransform(new TranslateTransform(Left, Top));
            context.PushClip(new RectangleGeometry(new(0, 0, ShapeWidth, ShapeHeight)));
            context.DrawDrawing(group);
            context.Pop();
            context.Pop();
            context.DrawGeometry(Brushes.Red, null, new RectangleGeometry(new(0, 0, Left, Left)) { Transform = new ScaleTransform(StrokeThickness, 1) });
        }

        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, visual);

        var page = XpsSavedPackage.ReadPage(stream, 0, 0);
        var outer = XpsSavedPackage.First(page, CanvasElement);
        var clip = XpsSavedPackage.First(outer, CanvasElement);
        var faded = XpsSavedPackage.First(clip, CanvasElement);
        var ellipse = XpsSavedPackage.First(faded, PathElement);
        var geometry = XpsSavedPackage.First(page, nameof(PathGeometry));

        await Assert.That(XpsSavedPackage.Attribute(outer, "RenderTransform")).IsEqualTo("1,0,0,1,10,20");
        await Assert.That(XpsSavedPackage.Attribute(clip, "Clip")).IsEqualTo("M0,0L100,0 100,50 0,50z");
        await Assert.That(XpsSavedPackage.Attribute(faded, OpacityAttribute)).IsEqualTo("0.5");
        await Assert.That(XpsSavedPackage.Attribute(ellipse, "StrokeLineJoin")).IsEqualTo("Round");
        await Assert.That(XpsSavedPackage.Attribute(ellipse, DataAttribute)).Contains("C");
        await Assert.That(XpsSavedPackage.Attribute(geometry, nameof(Transform))).IsEqualTo("2,0,0,1,0,0");
        await Assert.That(XpsSavedPackage.Attribute(geometry, "Figures")).IsEqualTo("M0,0L10,0 10,10 0,10z");
        await Assert.That(XpsSavedPackage.CountElements(page, CanvasElement)).IsEqualTo(BitmapSize - 1);
    }

    /// <summary>Creates a page that holds a number of elements.</summary>
    /// <param name="children">The elements.</param>
    /// <returns>The page.</returns>
    private static FixedPage CreatePage(params UIElement[] children)
    {
        var page = new FixedPage { Width = PageWidth, Height = PageHeight };
        foreach (var child in children)
        {
            _ = page.Children.Add(child);
        }

        return page;
    }
}
