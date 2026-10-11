// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies URI and encoded-data conversion with the real host decoder.</summary>
public sealed class ImageSourceConversionTests
{
    /// <summary>A one-pixel GIF fixture.</summary>
    private const string EncodedImage = "R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7";

    /// <summary>Verifies byte and stream conversion and caller stream ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EncodedDataUsesHostDecoderWithoutClosingStream()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        ImageSourceConverter converter = new();
        var bytes = Convert.FromBase64String(EncodedImage);
        await using MemoryStream stream = new(bytes);
        var fromBytes = (BitmapSource)converter.ConvertFrom(bytes)!;
        var fromStream = (BitmapSource)converter.ConvertFrom(stream)!;
        await Assert.That(fromBytes.PixelWidth).IsEqualTo(1);
        await Assert.That(fromStream.PixelHeight).IsEqualTo(1);
        await Assert.That(stream.CanRead).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(byte[]))).IsTrue();
        await Assert.That(TypeDescriptor.GetConverter(typeof(ImageSource))).IsTypeOf<ImageSourceConverter>();
    }

    /// <summary>Verifies URI loading and reversible markup strings for a real local image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UriSerializationRetainsImageReference()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)}.gif");
        await File.WriteAllBytesAsync(path, Convert.FromBase64String(EncodedImage));
        try
        {
            var uri = new Uri(path);
            ImageSourceConverter converter = new();
            var image = (BitmapFrame)converter.ConvertFrom(uri)!;
            ImageSourceValueSerializer serializer = new();
            await Assert.That(image.Decoder!.ToString()).IsEqualTo(uri.ToString());
            await Assert.That(serializer.CanConvertToString(image, null!)).IsTrue();
            var text = serializer.ConvertToString(image, null!);
            var roundtrip = (BitmapFrame)serializer.ConvertFromString(text, null!);
            await Assert.That(roundtrip.PixelWidth).IsEqualTo(1);
            await Assert.That(converter.ConvertToInvariantString(image)).IsEqualTo(text);
            await Assert.That(serializer.CanConvertToString(new DrawingImage(), null!)).IsFalse();
            UriDescriptorContext context = new(image, new Uri(uri, "."));
            var relative = (BitmapFrame)converter.ConvertFrom(context, CultureInfo.InvariantCulture, Path.GetFileName(path))!;
            await Assert.That(relative.Decoder!.ToString()).IsEqualTo(uri.ToString());
            await Assert.That(converter.CanConvertTo(context, typeof(string))).IsTrue();
            UriDescriptorContext drawingContext = new(new DrawingImage(), context.BaseUri);
            await Assert.That(converter.CanConvertTo(drawingContext, typeof(string))).IsFalse();
            await Assert.That(() => converter.ConvertTo(drawingContext, CultureInfo.InvariantCulture, drawingContext.Instance, typeof(string))).Throws<NotSupportedException>();
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Verifies unsupported input and empty serializer input retain conversion failures.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedInputsAreRejected()
    {
        ImageSourceConverter converter = new();
        ImageSourceValueSerializer serializer = new();
        await Assert.That(() => converter.ConvertFrom(string.Empty)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(new())).Throws<NotSupportedException>();
        await Assert.That(() => serializer.ConvertFromString(string.Empty, null!)).Throws<NotSupportedException>();
        await Assert.That(converter.CanConvertFrom(typeof(Stream))).IsTrue();
        await Assert.That(serializer.CanConvertToString(new DrawingImage(), null!)).IsFalse();
    }

    /// <summary>Supplies a real markup base URI and an instance for serialization decisions.</summary>
    private sealed class UriDescriptorContext : ITypeDescriptorContext, IUriContext
    {
        /// <summary>Initializes a new instance of the <see cref="UriDescriptorContext"/> class.</summary>
        /// <param name="instance">The target resource.</param>
        /// <param name="baseUri">The markup directory.</param>
        public UriDescriptorContext(object instance, Uri baseUri)
        {
            Instance = instance;
            BaseUri = baseUri;
        }

        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object Instance { get; }

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public Uri BaseUri { get; set; }

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }
}
