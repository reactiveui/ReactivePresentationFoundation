// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Documents;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks the actual pixels packaged by the serializer using the rendering host.</summary>
[NotInParallel]
public sealed class XpsSkiaRasterizationTests
{
    /// <summary>The rectangle width.</summary>
    private const int ShapeWidth = 100;

    /// <summary>The rectangle height.</summary>
    private const int ShapeHeight = 50;

    /// <summary>The effect radius.</summary>
    private const int Radius = 5;

    /// <summary>The page width.</summary>
    private const int PageWidth = 400;

    /// <summary>The page height.</summary>
    private const int PageHeight = 300;

    /// <summary>The top offset.</summary>
    private const int Top = 20;

    /// <summary>The divisor locating the center pixel.</summary>
    private const int CenterDivisor = 2;

    /// <summary>Checks effect pixels, transformed raster resolution and page clipping together.</summary>
    /// <param name="scale">The ancestor scale.</param>
    /// <param name="left">The page offset.</param>
    /// <param name="expectedWidth">The clipped image width in pixels.</param>
    /// <param name="expectedHeight">The image height in pixels.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(1, 10, 171, 93)]
    [Arguments(2, 10, 343, 187)]
    [Arguments(1, 350, 85, 93)]
    public async Task EffectImageContainsRenderedPixels(int scale, int left, int expectedWidth, int expectedHeight)
    {
        var previous = ImageServices.VisualRasterizer;
        try
        {
            ImageServices.VisualRasterizer = new SkiaVisualRasterizer();
            var shape = new Rectangle { Width = ShapeWidth, Height = ShapeHeight, Fill = Brushes.Red, Effect = new BlurEffect { Radius = Radius } };
            var canvas = new Controls.Canvas { Width = ShapeWidth, Height = ShapeHeight, RenderTransform = new ScaleTransform(scale, scale) };
            _ = canvas.Children.Add(shape);
            var page = new FixedPage { Width = PageWidth, Height = PageHeight };
            FixedPage.SetLeft(canvas, left);
            FixedPage.SetTop(canvas, Top);
            _ = page.Children.Add(canvas);
            await using var stream = new MemoryStream();
            using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
            using (var document = new XpsDocument(package))
            {
                using var manager = new XpsSerializationManager(new XpsPackagingPolicy(document), false);
                manager.SaveAsXaml(page);
            }

            using var saved = Package.Open(stream, FileMode.Open, FileAccess.Read);
            var images = 0;
            foreach (var part in saved.GetParts())
            {
                if (part.ContentType != "image/png")
                {
                    continue;
                }

                images++;
                await using var imageStream = part.GetStream();
                using var bitmap = SKBitmap.Decode(imageStream);
                await Assert.That(bitmap.Width).IsEqualTo(expectedWidth);
                await Assert.That(bitmap.Height).IsEqualTo(expectedHeight);
                var center = bitmap.GetPixel(bitmap.Width / CenterDivisor, bitmap.Height / CenterDivisor);
                await Assert.That(center.Red).IsEqualTo(byte.MaxValue);
                await Assert.That(center.Green).IsEqualTo((byte)0);
                await Assert.That(center.Blue).IsEqualTo((byte)0);
                await Assert.That(center.Alpha).IsEqualTo(byte.MaxValue);
                await Assert.That(bitmap.GetPixel(0, 0).Alpha).IsLessThan(byte.MaxValue);
            }

            await Assert.That(images).IsEqualTo(1);
        }
        finally
        {
            ImageServices.VisualRasterizer = previous;
        }
    }
}
