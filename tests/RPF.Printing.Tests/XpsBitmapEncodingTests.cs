// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Printing.Tests;

/// <summary>Tests which encoding the bitmaps of a page are written in, and which bitmaps share an image part.</summary>
[NotInParallel(nameof(XpsBitmapEncodingTests))]
public sealed class XpsBitmapEncodingTests
{
    /// <summary>The pixel size of the test bitmaps.</summary>
    private const int BitmapSize = 8;

    /// <summary>The resolution of the test bitmaps.</summary>
    private const double Dpi = 96;

    /// <summary>The number of bytes in a pixel of the test bitmaps.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The edge of the square the test images are drawn into.</summary>
    private const double DrawSize = 40;

    /// <summary>The number of pages the tests save.</summary>
    private const int TwoPages = 2;

    /// <summary>The media type of PNG images.</summary>
    private const string PngType = "image/png";

    /// <summary>The media type of JPEG images.</summary>
    private const string JpegType = "image/jpeg";

    /// <summary>The media type of TIFF images.</summary>
    private const string TiffType = "image/tiff";

    /// <summary>Verifies a frame decoded from a JPEG, PNG or TIFF file is written with the data of the file, and with the media type of the container.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameKeepsTheDataOfItsFile()
    {
        using var scope = new DecoderScope();
        var jpeg = EncodeToFile(scope, new JpegBitmapEncoder(), ".jpg", 1);
        var png = EncodeToFile(scope, new PngBitmapEncoder(), ".png", TwoPages);
        var tiff = EncodeToFile(scope, new TiffBitmapEncoder(), ".tif", TwoPages + 1);

        await AssertKept(jpeg, JpegType);
        await AssertKept(png, PngType);
        await AssertKept(tiff, TiffType);
    }

    /// <summary>Verifies two frames decoded from one file share one image part, also on two pages of a document.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FramesOfOneFileShareAPart()
    {
        using var scope = new DecoderScope();
        var file = EncodeToFile(scope, new JpegBitmapEncoder(), ".jpg", 1);
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Document(BitmapFrame.Create(file.Uri), BitmapFrame.Create(file.Uri)));

        var parts = XpsPackageParts.ReadImageParts(stream);
        var pages = XpsSavedPackage.ReadPageImages(stream);

        await Assert.That(parts.Count).IsEqualTo(1);
        await Assert.That(pages[0].Count).IsEqualTo(1);
        await Assert.That(pages[1]).IsEquivalentTo(pages[0]);
    }

    /// <summary>Verifies bitmaps with the same pixels share one image part and bitmaps with other pixels do not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BitmapsWithEqualPixelsShareAPart()
    {
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Document(CreateBitmap(1), CreateBitmap(1), CreateBitmap(TwoPages)));

        var parts = XpsPackageParts.ReadImageParts(stream);
        var pages = XpsSavedPackage.ReadPageImages(stream);

        await Assert.That(parts.Count).IsEqualTo(TwoPages);
        await Assert.That(pages[0].Count).IsEqualTo(1);
        await Assert.That(pages[0][0]).IsEqualTo(pages[1][0]);
        await Assert.That(pages[TwoPages][0]).IsNotEqualTo(pages[0][0]);
        await Assert.That(XpsPackageParts.ReadPart(stream, parts[0]).ContentType).IsEqualTo(PngType);
    }

    /// <summary>Verifies a frame that has no file is encoded again in the container it was decoded from.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameWithoutAFileIsEncodedInItsContainer()
    {
        using var scope = new DecoderScope();
        var file = EncodeToFile(scope, new JpegBitmapEncoder(), ".jpg", 1);
        await using var source = new MemoryStream(file.Data);
        var frame = BitmapDecoder.Create(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Document(frame));

        var parts = XpsPackageParts.ReadImageParts(stream);

        await Assert.That(parts.Count).IsEqualTo(1);
        await Assert.That(XpsPackageParts.ReadPart(stream, parts[0]).ContentType).IsEqualTo(JpegType);
    }

    /// <summary>Creates a bitmap that is filled with one value.</summary>
    /// <param name="value">The value of every byte of every pixel.</param>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateBitmap(byte value)
    {
        var pixels = new byte[BitmapSize * BitmapSize * BytesPerPixel];
        Array.Fill(pixels, value);
        return BitmapSource.Create(BitmapSize, BitmapSize, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, BitmapSize * BytesPerPixel);
    }

    /// <summary>Encodes a bitmap into a file.</summary>
    /// <param name="scope">The scope that keeps the decoder and the files.</param>
    /// <param name="encoder">The encoder.</param>
    /// <param name="extension">The extension of the file.</param>
    /// <param name="value">The value of every byte of the bitmap.</param>
    /// <returns>The file.</returns>
    private static SavedFile EncodeToFile(DecoderScope scope, BitmapEncoder encoder, string extension, byte value)
    {
        encoder.Frames.Add(BitmapFrame.Create(CreateBitmap(value)));
        using var data = new MemoryStream();
        encoder.Save(data);
        var path = Path.Combine(scope.Directory, $"image{extension}");
        File.WriteAllBytes(path, data.ToArray());
        return new(new(path), data.ToArray());
    }

    /// <summary>Creates a document with one page for each image, which draws the image.</summary>
    /// <param name="images">The images.</param>
    /// <returns>The document.</returns>
    private static FixedDocument Document(params ImageSource[] images)
    {
        var document = new FixedDocument();
        foreach (var image in images)
        {
            var page = new FixedPage { Width = DrawSize, Height = DrawSize };
            _ = page.Children.Add(new System.Windows.Controls.Image { Source = image, Width = DrawSize, Height = DrawSize });
            _ = document.Pages.Add(new() { Child = page });
        }

        return document;
    }

    /// <summary>Checks the image part written for a file holds the data of the file.</summary>
    /// <param name="file">The file.</param>
    /// <param name="contentType">The media type of the part.</param>
    /// <returns>The asynchronous result.</returns>
    private static async Task AssertKept(SavedFile file, string contentType)
    {
        await using var stream = new MemoryStream();
        XpsSavedPackage.Save(stream, Document(BitmapFrame.Create(file.Uri)));

        var parts = XpsPackageParts.ReadImageParts(stream);
        var (type, data) = XpsPackageParts.ReadPart(stream, parts[0]);

        await Assert.That(parts.Count).IsEqualTo(1);
        await Assert.That(type).IsEqualTo(contentType);
        await Assert.That(data.SequenceEqual(file.Data)).IsTrue();
    }

    /// <summary>Registers a decoder that gives every image the same pixels and keeps the files of a test in a directory that it deletes.</summary>
    private sealed class DecoderScope : IDisposable
    {
        /// <summary>The decoder that was registered before.</summary>
        private readonly IImageDecoder? _previous = TryGetDecoder();

        /// <summary>Initializes a new instance of the <see cref="DecoderScope"/> class.</summary>
        public DecoderScope()
        {
            Directory = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-xps-image-{Guid.NewGuid():N}");
            _ = System.IO.Directory.CreateDirectory(Directory);
            ImageServices.Decoder = new FixedDecoder();
        }

        /// <summary>Gets the directory of the files of the test.</summary>
        public string Directory { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_previous is not null)
            {
                ImageServices.Decoder = _previous;
            }

            System.IO.Directory.Delete(Directory, true);
        }

        /// <summary>Gets the registered decoder.</summary>
        /// <returns>The decoder, or null when none is registered.</returns>
        private static IImageDecoder? TryGetDecoder()
        {
            try
            {
                return ImageServices.Decoder;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }
    }

    /// <summary>A decoder that returns one frame of fixed pixels for any data.</summary>
    private sealed class FixedDecoder : IImageFrameDecoder
    {
        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => CreateFrozenBitmap();

        /// <inheritdoc/>
        public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => CreateFrozenBitmap();

        /// <inheritdoc/>
        public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options) => [CreateFrozenBitmap()];

        /// <summary>Creates a frozen bitmap.</summary>
        /// <returns>The bitmap.</returns>
        private static BitmapSource CreateFrozenBitmap()
        {
            var bitmap = CreateBitmap(1);
            bitmap.Freeze();
            return bitmap;
        }
    }

    /// <summary>An encoded file.</summary>
    /// <param name="Uri">The location of the file.</param>
    /// <param name="Data">The data of the file.</param>
    private sealed record SavedFile(Uri Uri, byte[] Data);
}
