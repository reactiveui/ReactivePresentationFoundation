// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RPF.Media.Tests;

namespace CommandConverterAot;

/// <summary>Exercises image and profile resolution in the registered-only application.</summary>
public sealed class ColorConvertedBitmapExtensionAotTests
{
    /// <summary>Checks file, decoder, profile and format conversion through the markup extension.</summary>
    /// <param name="gray">Whether a gray profile forces the intermediate bitmap fallback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RelativeImageAndProfilesResolve(bool gray)
    {
        const double Dpi = 96;
        byte[] pixels = [0, 0, byte.MaxValue, byte.MaxValue];
        var directory = Directory.CreateTempSubdirectory();
        var image = Path.Combine(directory.FullName, "sample.wdp");
        var source = Path.Combine(directory.FullName, "source.icc");
        var destination = Path.Combine(directory.FullName, "target.icc");
        try
        {
            var bitmap = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, pixels.Length);
            var encoder = new WmpBitmapEncoder { Lossless = true };
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            await using (var stream = File.Create(image))
            {
                encoder.Save(stream);
            }

            var matrix = IccSyntheticProfile.StandardMatrix();
            await File.WriteAllBytesAsync(source, gray ? IccSyntheticProfile.StandardGray() : matrix);
            await File.WriteAllBytesAsync(destination, matrix);
            var extension = new ColorConvertedBitmapExtension("sample.wdp source.icc target.icc");
            var result = (BitmapSource)extension.ProvideValue(new Services { BaseUri = new(image) });
            if (gray)
            {
                await Assert.That(result).IsTypeOf<FormatConvertedBitmap>();
            }
            else
            {
                await Assert.That(result).IsTypeOf<ColorConvertedBitmap>();
                await Assert.That(((ColorConvertedBitmap)result).Source).IsTypeOf<FormatConvertedBitmap>();
            }

            await Assert.That(result.Format).IsEqualTo(PixelFormats.Bgra32);
            var actual = new byte[pixels.Length];
            result.CopyPixels(actual, actual.Length, 0);
            await Assert.That(actual.AsSpan().SequenceEqual(pixels)).IsTrue();
        }
        finally
        {
            File.Delete(image);
            File.Delete(source);
            File.Delete(destination);
            directory.Delete();
        }
    }

    /// <summary>Supplies the base URI for relative image and profile names.</summary>
    private sealed class Services : IServiceProvider, IUriContext
    {
        /// <inheritdoc/>
        public required Uri BaseUri { get; set; }

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;
    }
}
