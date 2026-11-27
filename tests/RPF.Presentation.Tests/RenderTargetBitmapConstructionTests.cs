// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the argument checks of the render target bitmap constructor.</summary>
public sealed class RenderTargetBitmapConstructionTests
{
    /// <summary>The width and height of the bitmaps in the tests.</summary>
    private const int Size = 4;

    /// <summary>A resolution that is not the default.</summary>
    private const double CustomDpi = 144D;

    /// <summary>The default resolution.</summary>
    private const double DefaultDpi = 96D;

    /// <summary>A resolution that is positive but below the smallest double that counts as different from zero.</summary>
    private const double TinyDpi = 1e-20;

    /// <summary>The number of bytes in a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The default pixel format means premultiplied BGRA.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task DefaultPixelFormatMeansPbgra32()
    {
        var bitmap = new RenderTargetBitmap(Size, Size, CustomDpi, CustomDpi, PixelFormats.Default);

        await Assert.That(bitmap.Format).IsEqualTo(PixelFormats.Pbgra32);
    }

    /// <summary>Any other pixel format is an argument exception for the pixel format parameter.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task OtherPixelFormatIsAnArgumentException()
    {
        var error = Capture(static () => _ = new RenderTargetBitmap(Size, Size, CustomDpi, CustomDpi, PixelFormats.Gray8));

        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(((ArgumentException)error!).ParamName).IsEqualTo("pixelFormat");
    }

    /// <summary>The pixel format is checked before the size.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task PixelFormatIsCheckedBeforeTheSize()
    {
        var error = Capture(static () => _ = new RenderTargetBitmap(0, Size, CustomDpi, CustomDpi, PixelFormats.Gray8));

        await Assert.That(error).IsTypeOf<ArgumentException>();
    }

    /// <summary>A width or height that is not positive is an out of range exception for that parameter.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task NonPositiveSizesAreOutOfRange()
    {
        var width = Capture(static () => _ = new RenderTargetBitmap(0, Size, CustomDpi, CustomDpi, PixelFormats.Pbgra32));
        var height = Capture(static () => _ = new RenderTargetBitmap(Size, -1, CustomDpi, CustomDpi, PixelFormats.Pbgra32));

        await Assert.That(width).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(((ArgumentOutOfRangeException)width!).ParamName).IsEqualTo("pixelWidth");
        await Assert.That(height).IsTypeOf<ArgumentOutOfRangeException>();
        await Assert.That(((ArgumentOutOfRangeException)height!).ParamName).IsEqualTo("pixelHeight");
    }

    /// <summary>A resolution below the epsilon, which includes zero and negative values, becomes 96.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ResolutionBelowTheEpsilonDefaultsTo96()
    {
        var zero = new RenderTargetBitmap(Size, Size, 0, -1, PixelFormats.Pbgra32);
        var tiny = new RenderTargetBitmap(Size, Size, TinyDpi, CustomDpi, PixelFormats.Pbgra32);

        await Assert.That(zero.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(zero.DpiY).IsEqualTo(DefaultDpi);
        await Assert.That(tiny.DpiX).IsEqualTo(DefaultDpi);
        await Assert.That(tiny.DpiY).IsEqualTo(CustomDpi);
    }

    /// <summary>A new render target is transparent, and clearing it makes every pixel transparent again.</summary>
    /// <returns>A task representing the asynchronous assertions.</returns>
    [Test]
    public async Task ClearMakesEveryPixelTransparent()
    {
        var bitmap = new RenderTargetBitmap(Size, Size, DefaultDpi, DefaultDpi, PixelFormats.Default);
        var pixels = new byte[Size * Size * BytesPerPixel];
        pixels[0] = byte.MaxValue;

        bitmap.Clear();
        bitmap.CopyPixels(pixels, Size * BytesPerPixel, 0);

        await Assert.That(pixels[0]).IsEqualTo((byte)0);
    }

    /// <summary>Runs an action and returns the exception that it threw.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The exception, or null when the action completed.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }
}
