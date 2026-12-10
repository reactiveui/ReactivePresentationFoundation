// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RPF.Media.Tests;

/// <summary>Checks that a colour context parses its profile once for all the conversions that use it.</summary>
[NotInParallel]
public sealed class ColorContextParsedProfileTests
{
    /// <summary>The resolution of the test bitmap.</summary>
    private const double Dpi = 96;

    /// <summary>The side of the test bitmap in pixels.</summary>
    private const int Side = 2;

    /// <summary>The bytes of a straight BGRA pixel.</summary>
    private const int BgraBytes = 4;

    /// <summary>The conversions that warm the paths up before measuring.</summary>
    private const int WarmUp = 20;

    /// <summary>The conversions that are measured.</summary>
    private const int Conversions = 200;

    /// <summary>
    /// The largest allocation per conversion of a two by two bitmap, in bytes. Parsing the two profiles again for each conversion allocated
    /// more than 200 KB; the bound leaves room for the bitmaps, the pixel buffers and the transform.
    /// </summary>
    private const double ConversionBound = 24_576;

    /// <summary>Reading the stages twice returns the one instance that the context keeps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StagesAreParsedOncePerContext()
    {
        ColorContext context = new(PixelFormats.Bgra32);
        var first = context.ReadStages();
        var second = context.ReadStages();
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(ReferenceEquals(CreateContext().ReadStages(), first)).IsFalse();
    }

    /// <summary>Reading the matrix profile twice returns the one instance that the context keeps.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MatrixProfileIsParsedOncePerContext()
    {
        ColorContext context = new(PixelFormats.Bgra32);
        await Assert.That(ReferenceEquals(context.ReadMatrixProfile(), context.ReadMatrixProfile())).IsTrue();
    }

    /// <summary>The snapshot that conversions read is the profile of the context and is not copied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileSnapshotIsSharedAndEqualToTheCopy()
    {
        ColorContext context = new(PixelFormats.Bgra32);
        await Assert.That(ReferenceEquals(context.ProfileSnapshot, context.ProfileSnapshot)).IsTrue();
        await Assert.That(ReferenceEquals(context.GetProfileBytes(), context.ProfileSnapshot)).IsFalse();
        await Assert.That(context.GetProfileBytes().AsSpan().SequenceEqual(context.ProfileSnapshot)).IsTrue();
    }

    /// <summary>Converting to a packed format again does not parse the profiles again, and the result does not change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackedConversionDoesNotParseTheProfilesAgain()
    {
        var source = CreateSource();
        var sourceContext = CreateContext();
        var destinationContext = CreateContext();
        var expected = CopyPixels(Convert(source, sourceContext, destinationContext, PixelFormats.Bgr565));
        for (var index = 0; index < WarmUp; index++)
        {
            _ = Convert(source, sourceContext, destinationContext, PixelFormats.Bgr565).PixelWidth;
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Conversions; index++)
        {
            _ = Convert(source, sourceContext, destinationContext, PixelFormats.Bgr565).PixelWidth;
        }

        var perConversion = (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Conversions;
        await Assert.That(perConversion).IsLessThan(ConversionBound);
        var again = CopyPixels(Convert(source, sourceContext, destinationContext, PixelFormats.Bgr565));
        await Assert.That(again.AsSpan().SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Contexts that are used from several threads at once all get the same result.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentConversionsShareTheParsedProfile()
    {
        const int Threads = 4;
        var source = CreateSource();
        source.Freeze();
        var sourceContext = CreateContext();
        var destinationContext = CreateContext();
        var expected = CopyPixels(Convert(source, sourceContext, destinationContext, PixelFormats.Bgr555));
        var results = new byte[Threads][];
        var tasks = new Task[Threads];
        for (var index = 0; index < Threads; index++)
        {
            var slot = index;
            tasks[index] = Task.Run(() => results[slot] = CopyPixels(Convert(source, sourceContext, destinationContext, PixelFormats.Bgr555)));
        }

        await Task.WhenAll(tasks);
        for (var index = 0; index < Threads; index++)
        {
            await Assert.That(results[index].AsSpan().SequenceEqual(expected)).IsTrue();
        }
    }

    /// <summary>Creates the converted bitmap of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="sourceContext">The source context.</param>
    /// <param name="destinationContext">The destination context.</param>
    /// <param name="format">The destination format.</param>
    /// <returns>The converted bitmap.</returns>
    private static ColorConvertedBitmap Convert(BitmapSource source, ColorContext sourceContext, ColorContext destinationContext, PixelFormat format) =>
        new(source, sourceContext, destinationContext, format);

    /// <summary>Creates a context for the standard profile.</summary>
    /// <returns>The context.</returns>
    private static ColorContext CreateContext() => new(PixelFormats.Bgra32);

    /// <summary>Creates an opaque bitmap with a deterministic pattern.</summary>
    /// <returns>The bitmap.</returns>
    private static BitmapSource CreateSource()
    {
        const byte Step = 37;
        var pixels = new byte[Side * Side * BgraBytes];
        for (var index = 0; index < pixels.Length; index++)
        {
            pixels[index] = (byte)(index * Step);
        }

        for (var alpha = BgraBytes - 1; alpha < pixels.Length; alpha += BgraBytes)
        {
            pixels[alpha] = byte.MaxValue;
        }

        return BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgra32, null, pixels, Side * BgraBytes);
    }

    /// <summary>Copies the pixels of a converted bitmap.</summary>
    /// <param name="converted">The converted bitmap.</param>
    /// <returns>The packed pixels.</returns>
    private static byte[] CopyPixels(ColorConvertedBitmap converted)
    {
        const int BitsPerByte = 8;
        var stride = ((Side * converted.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var pixels = new byte[stride * Side];
        converted.CopyPixels(pixels, stride, 0);
        return pixels;
    }
}
