// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Verifies that the image source converter returns bitmap frames for every kind of input and unwraps OLE picture headers.</summary>
[NotInParallel]
public sealed class ImageSourceConverterFrameTests
{
    /// <summary>The header size of the OLE object that the test picture carries.</summary>
    private const int HeaderSize = 40;

    /// <summary>The offset of the paintbrush class name after the header.</summary>
    private const int ClassNameOffset = 12;

    /// <summary>The number of filler bytes between the class name and the bitmap.</summary>
    private const int FillerLength = 10;

    /// <summary>The length of the BM signature.</summary>
    private const int BitmapSignatureLength = 2;

    /// <summary>The number of bitmap bytes after the BM signature.</summary>
    private const int BitmapBodyLength = 30;

    /// <summary>A value that is not an image reference.</summary>
    private static readonly object UnsupportedValue = new();

    /// <summary>The OLE object header signature, low byte first.</summary>
    private static readonly byte[] Signature = [0x15, 0x1c];

    /// <summary>The class name of a paintbrush picture.</summary>
    private static readonly byte[] Paintbrush = "PBrush"u8.ToArray();

    /// <summary>Bytes that stand for an encoded image, which the test decoder host accepts.</summary>
    private static readonly byte[] EncodedBytes = [0, 1, 0, 1];

    /// <summary>Bytes that do not start with the OLE signature.</summary>
    private static readonly byte[] PlainBytes = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0, 0];

    /// <summary>Text, URI and stream inputs and encoded bytes all produce frames that carry their decoder.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EveryInputKindProducesABitmapFrame()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)}.gif");
        await File.WriteAllBytesAsync(path, EncodedBytes);
        try
        {
            var converter = new ImageSourceConverter();
            object? fromText = null;
            object? fromUri = null;
            object? fromStream = null;
            object? fromBytes = null;
            BitmapMetadataTestImages.WithHost(
                1,
                () =>
                {
                    fromText = converter.ConvertFrom(new Uri(path).ToString());
                    fromUri = converter.ConvertFrom(new Uri(path));
                    using var stream = new MemoryStream(EncodedBytes);
                    fromStream = converter.ConvertFrom(stream);
                    fromBytes = converter.ConvertFrom(EncodedBytes);
                });
            foreach (var result in new[] { fromText, fromUri, fromStream, fromBytes })
            {
                await Assert.That(result).IsAssignableTo<BitmapFrame>();
                await Assert.That(((BitmapFrame)result!).Decoder).IsNotNull();
            }

            await Assert.That(((BitmapFrame)fromText!).Decoder!.ToString()).IsEqualTo(new Uri(path).ToString());
            await Assert.That(((BitmapFrame)fromUri!).Decoder!.ToString()).IsEqualTo(new Uri(path).ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A relative reference is resolved against the base URI that the context supplies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeReferenceUsesTheContextBase()
    {
        var directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture));
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "picture.gif");
        await File.WriteAllBytesAsync(path, EncodedBytes);
        try
        {
            var converter = new ImageSourceConverter();
            var context = new UriContext(new Uri(directory + Path.DirectorySeparatorChar));
            object? result = null;
            BitmapMetadataTestImages.WithHost(1, () => result = converter.ConvertFrom(context, CultureInfo.InvariantCulture, "picture.gif"));
            await Assert.That(result).IsAssignableTo<BitmapFrame>();
            await Assert.That(((BitmapFrame)result!).Decoder!.ToString()).IsEqualTo(new Uri(path).ToString());
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    /// <summary>The caller keeps ownership of a stream that is converted.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConvertedStreamStaysOpen()
    {
        var converter = new ImageSourceConverter();
        await using var stream = new MemoryStream(EncodedBytes);
        BitmapMetadataTestImages.WithHost(1, () => converter.ConvertFrom(stream));
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>Empty text, null and an unsupported value type are not convertible.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedValuesAreRejected()
    {
        var converter = new ImageSourceConverter();
        await Assert.That(() => converter.ConvertFrom(string.Empty)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(null!)).Throws<NotSupportedException>();
        await Assert.That(() => converter.ConvertFrom(UnsupportedValue)).Throws<NotSupportedException>();
    }

    /// <summary>A picture that is wrapped in an OLE paintbrush header is unwrapped to the bitmap that starts at the BM signature.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OlePaintbrushHeaderIsUnwrapped()
    {
        var wrapped = CreateWrappedPicture(out var bitmapOffset);
        var host = new RecordingHost();
        BitmapMetadataTestImages.WithHost(host, () => new ImageSourceConverter().ConvertFrom(wrapped));
        await Assert.That(host.Received).IsNotNull();
        await Assert.That(host.Received!.Length).IsEqualTo(wrapped.Length - bitmapOffset);
        await Assert.That(host.Received[0]).IsEqualTo((byte)'B');
        await Assert.That(host.Received[1]).IsEqualTo((byte)'M');
    }

    /// <summary>Bytes with the OLE signature but another class name are decoded as they are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OleHeaderForAnotherClassIsNotUnwrapped()
    {
        var wrapped = CreateWrappedPicture(out _);
        wrapped[HeaderSize + ClassNameOffset] = (byte)'X';
        var host = new RecordingHost();
        BitmapMetadataTestImages.WithHost(host, () => new ImageSourceConverter().ConvertFrom(wrapped));
        await Assert.That(host.Received!.Length).IsEqualTo(wrapped.Length);
    }

    /// <summary>Bytes without the OLE signature are decoded as they are.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainBytesAreNotUnwrapped()
    {
        var plain = PlainBytes;
        var host = new RecordingHost();
        BitmapMetadataTestImages.WithHost(host, () => new ImageSourceConverter().ConvertFrom(plain));
        await Assert.That(host.Received!.Length).IsEqualTo(plain.Length);
    }

    /// <summary>The value serializer also produces frames for relative references and can write them back when the frame came from a URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueSerializerProducesFramesThatSerializeAsTheirUri()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)}.gif");
        await File.WriteAllBytesAsync(path, EncodedBytes);
        try
        {
            var serializer = new ImageSourceValueSerializer();
            object? frame = null;
            BitmapMetadataTestImages.WithHost(1, () => frame = serializer.ConvertFromString(new Uri(path).ToString(), null!));
            await Assert.That(frame).IsAssignableTo<BitmapFrame>();
            await Assert.That(serializer.CanConvertToString(frame!, null!)).IsTrue();
            await Assert.That(serializer.ConvertToString(frame!, null!)).IsEqualTo(new Uri(path).ToString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>A frame that was created from a stream cannot be written as a URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StreamFrameDoesNotSerializeAsAUri()
    {
        var serializer = new ImageSourceValueSerializer();
        object? frame = null;
        BitmapMetadataTestImages.WithHost(1, () => frame = new ImageSourceConverter().ConvertFrom(EncodedBytes));
        await Assert.That(serializer.CanConvertToString(frame!, null!)).IsFalse();
    }

    /// <summary>Builds bytes that carry an OLE object header, the paintbrush class name and a bitmap.</summary>
    /// <param name="bitmapOffset">Receives the offset at which the BM signature starts.</param>
    /// <returns>The wrapped picture.</returns>
    private static byte[] CreateWrappedPicture(out int bitmapOffset)
    {
        bitmapOffset = HeaderSize + ClassNameOffset + Paintbrush.Length + FillerLength;
        var bytes = new byte[bitmapOffset + BitmapSignatureLength + BitmapBodyLength];
        Signature.CopyTo(bytes, 0);
        bytes[2] = HeaderSize;
        Paintbrush.CopyTo(bytes.AsSpan(HeaderSize + ClassNameOffset));
        bytes[bitmapOffset] = (byte)'B';
        bytes[bitmapOffset + 1] = (byte)'M';
        return bytes;
    }

    /// <summary>Supplies a base URI to a conversion.</summary>
    /// <param name="baseUri">The base URI.</param>
    private sealed class UriContext(Uri baseUri) : ITypeDescriptorContext, IUriContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public Uri BaseUri { get; set; } = baseUri;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IUriContext) ? this : null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }

    /// <summary>Records the encoded bytes that reach the decoder and returns a blank frame.</summary>
    private sealed class RecordingHost : IImageFrameDecoder
    {
        /// <summary>The number of bytes in a BGRA pixel.</summary>
        private const int PixelStride = 4;

        /// <summary>The test image resolution.</summary>
        private const int Dpi = 96;

        /// <summary>Gets the bytes that were last decoded.</summary>
        public byte[]? Received { get; private set; }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
        {
            Received = encodedBytes.ToArray();
            return Blank();
        }

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => Decode(encodedBytes);

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [Decode(encodedBytes)];

        /// <summary>Creates a frozen one-pixel bitmap.</summary>
        /// <returns>The bitmap.</returns>
        private static BitmapSource Blank()
        {
            var result = BitmapSource.Create(1, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[PixelStride], PixelStride);
            result.Freeze();
            return result;
        }
    }
}
