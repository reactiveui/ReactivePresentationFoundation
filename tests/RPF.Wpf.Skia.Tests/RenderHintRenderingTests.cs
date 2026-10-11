// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that RenderOptions and TextOptions hints change how the renderer rasterizes.</summary>
[NotInParallel]
public sealed class RenderHintRenderingTests
{
    /// <summary>The surface edge.</summary>
    private const int Edge = RenderTestSurface.Edge;

    /// <summary>The source image edge in pixels.</summary>
    private const int SourceEdge = 2;

    /// <summary>The text surface edge.</summary>
    private const int TextEdge = Edge * SourceEdge;

    /// <summary>The sampled row inside the image.</summary>
    private const int SampleRow = 4;

    /// <summary>The image destination edge.</summary>
    private const int ImageEdge = 16;

    /// <summary>The text font size.</summary>
    private const double FontSize = 28;

    /// <summary>The previous process-wide text measurement backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the Skia text backend.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
    }

    /// <summary>Restores the text backend.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Nearest neighbour scaling keeps hard pixel edges while the other modes blend.</summary>
    /// <param name="mode">The scaling mode.</param>
    /// <param name="hard">Whether only the two source colours may appear.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BitmapScalingMode.NearestNeighbor, true)]
    [Arguments(BitmapScalingMode.Linear, false)]
    [Arguments(BitmapScalingMode.HighQuality, false)]
    public async Task BitmapScalingModeSelectsSampling(BitmapScalingMode mode, bool hard)
    {
        byte[] pixels = [255, 0, 0, 255, 0, 0, 255, 255, 0, 0, 255, 255, 255, 0, 0, 255];
        var source = new RPF.Presentation.RgbaBitmapSource(SourceEdge, SourceEdge, pixels);
        var host = new ImageProbe(source);
        RenderOptions.SetBitmapScalingMode(host, mode);
        Layout(host);
        using var bitmap = RenderTestSurface.Render(host);
        var blended = 0;
        for (var x = 0; x < ImageEdge; x++)
        {
            var pixel = bitmap.GetPixel(x, SampleRow);
            blended += pixel.Red is > 0 and < byte.MaxValue ? 1 : 0;
        }

        await Assert.That(blended == 0).IsEqualTo(hard);
    }

    /// <summary>The scaling mode is inherited by descendants and an unspecified child uses the parent's mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScalingModeIsInheritedByChildren()
    {
        byte[] pixels = [255, 0, 0, 255, 0, 0, 255, 255, 0, 0, 255, 255, 255, 0, 0, 255];
        var source = new RPF.Presentation.RgbaBitmapSource(SourceEdge, SourceEdge, pixels);
        var parent = new Controls.Border { Child = new ImageProbe(source) };
        RenderOptions.SetBitmapScalingMode(parent, BitmapScalingMode.NearestNeighbor);
        Layout(parent);
        using var bitmap = RenderTestSurface.Render(parent);
        var pixel = bitmap.GetPixel((ImageEdge / SourceEdge) - 1, SampleRow);
        await Assert.That(pixel.Red == 0 || pixel.Red == byte.MaxValue).IsTrue();
    }

    /// <summary>Aliased edge mode produces only fully opaque or fully transparent pixels on a diagonal.</summary>
    /// <param name="aliased">Whether the visual is aliased.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EdgeModeAliasedRemovesAntialiasing(bool aliased)
    {
        var host = new HintVisual();
        if (aliased)
        {
            host.SetEdge(EdgeMode.Aliased);
        }

        var diagonal = Geometry.Parse("M 1.3 1.1 L 28.7 9.9 L 3.1 30.4 Z");
        using (var context = host.RenderOpen())
        {
            context.DrawGeometry(Brushes.Black, null, diagonal);
        }

        using var bitmap = RenderTestSurface.Render(host);
        var partial = 0;
        for (var y = 0; y < Edge; y++)
        {
            for (var x = 0; x < Edge; x++)
            {
                var alpha = bitmap.GetPixel(x, y).Alpha;
                partial += alpha is > 0 and < byte.MaxValue ? 1 : 0;
            }
        }

        await Assert.That(partial == 0).IsEqualTo(aliased);
    }

    /// <summary>Aliased text rendering has no partially covered pixels, grayscale rendering does.</summary>
    /// <param name="mode">The text rendering mode.</param>
    /// <param name="partialExpected">Whether partially covered pixels must exist.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(TextRenderingMode.Aliased, false)]
    [Arguments(TextRenderingMode.Grayscale, true)]
    public async Task TextRenderingModeSelectsEdging(TextRenderingMode mode, bool partialExpected)
    {
        var text = new Controls.TextBlock { Text = "MW", FontFamily = new("Arial"), FontSize = FontSize, Foreground = Brushes.Black };
        TextOptions.SetTextRenderingMode(text, mode);
        text.Measure(new(TextEdge, TextEdge));
        text.Arrange(new(0, 0, TextEdge, TextEdge));
        using var bitmap = RenderTestSurface.Render(text, TextEdge);
        var partial = 0;
        for (var y = 0; y < TextEdge; y++)
        {
            for (var x = 0; x < TextEdge; x++)
            {
                var alpha = bitmap.GetPixel(x, y).Alpha;
                partial += alpha is > 0 and < byte.MaxValue ? 1 : 0;
            }
        }

        await Assert.That(partial > 0).IsEqualTo(partialExpected);
    }

    /// <summary>The element hints are published to the visual and inherited values are not pushed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementHintsReachTheVisual()
    {
        var element = new Controls.Border();
        RenderOptions.SetEdgeMode(element, EdgeMode.Aliased);
        await Assert.That(VisualTreeHelper.GetEdgeMode(element)).IsEqualTo(EdgeMode.Aliased);
        element.CacheMode = new BitmapCache();
        await Assert.That(VisualTreeHelper.GetCacheMode(element)).IsSameReferenceAs(element.CacheMode);
    }

    /// <summary>Lays out an element on the test surface.</summary>
    /// <param name="element">The element.</param>
    private static void Layout(FrameworkElement element)
    {
        element.Measure(new(Edge, Edge));
        element.Arrange(new(0, 0, Edge, Edge));
    }

    /// <summary>An element that draws one image.</summary>
    private sealed class ImageProbe : FrameworkElement
    {
        /// <summary>The image.</summary>
        private readonly ImageSource _source;

        /// <summary>Initializes a new instance of the <see cref="ImageProbe"/> class.</summary>
        /// <param name="source">The image.</param>
        internal ImageProbe(ImageSource source) => _source = source;

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawImage(_source, new(0, 0, ImageEdge, ImageEdge));
    }

    /// <summary>A visual that exposes the protected rendering hint setters.</summary>
    private sealed class HintVisual : DrawingVisual
    {
        /// <summary>Sets the edge mode.</summary>
        /// <param name="mode">The mode.</param>
        internal void SetEdge(EdgeMode mode) => VisualEdgeMode = mode;
    }
}
