// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies bounded drawing scratch storage against independent native glyphs.</summary>
public sealed class SkiaTextLayoutScratchTests
{
    /// <summary>Defines the shared font size.</summary>
    private const int FontSize = 24;

    /// <summary>Defines repeated allocation samples after pool and native wrapper warmup.</summary>
    private const int IterationCount = 64;

    /// <summary>Defines the long run that would previously allocate large scratch arrays.</summary>
    private const int LongRunLength = 4096;

    /// <summary>Defines allowed fixed wrapper allocation variation across the sample.</summary>
    private const int AllocationTolerance = 4096;

    /// <summary>Defines the raster width.</summary>
    private const int RasterWidth = 1024;

    /// <summary>Defines the raster height.</summary>
    private const int RasterHeight = 64;

    /// <summary>Defines a drawing offset that exercises positioned origins.</summary>
    private const int Origin = 4;

    /// <summary>Defines lossless encoding quality.</summary>
    private const int EncodingQuality = 100;

    /// <summary>Verifies both stack and pooled glyphs against independent shaping, ink bounds, and raster output.</summary>
    /// <param name="length">The run length on either side of the stack threshold.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(256)]
    [Arguments(257)]
    [Arguments(LongRunLength)]
    public async Task ScratchPathsPreserveNativeBoundsAndRaster(int length)
    {
        var text = new string('W', length);
        var request = SkiaFontProvider.DefaultTypeface;
        using var font = new SKFont(SkiaFontProvider.Resolve(request), FontSize);
        using var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf8(text);
        buffer.GuessSegmentProperties();
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        var shaped = shaper.Shape(buffer, font);
        var glyphs = Array.ConvertAll(shaped.Codepoints, static glyph => checked((ushort)glyph));
        _ = font.GetGlyphWidths(glyphs, out var bounds);
        var expected = Rect.Empty;
        for (var index = 0; index < bounds.Length; index++)
        {
            var ink = bounds[index];
            if (!ink.IsEmpty)
            {
                expected.Union(new Rect(shaped.Points[index].X + ink.Left, -font.Metrics.Ascent + shaped.Points[index].Y + ink.Top, ink.Width, ink.Height));
            }
        }

        using var layout = SkiaTextLayout.Create(text, FontSize, request);
        await Assert.That(layout.GetInkBounds(FontSize)).IsEqualTo(expected);
        var expectedRaster = Render(canvas =>
        {
            using var builder = new SKTextBlobBuilder();
            builder.AddPositionedRun(glyphs, font, shaped.Points);
            using var blob = builder.Build();
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            canvas.DrawText(blob, Origin, Origin - font.Metrics.Ascent, paint);
        });
        var actualRaster = Render(canvas =>
        {
            using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
            layout.Draw(canvas, Origin, Origin, FontSize, paint);
        });
        await Assert.That(actualRaster.SequenceEqual(expectedRaster)).IsTrue();
    }

    /// <summary>Verifies that repeated long runs do not allocate scratch arrays proportional to glyph count.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawingAndBoundsAllocationsDoNotGrowWithGlyphCount()
    {
        using var shortLayout = SkiaTextLayout.Create("office", FontSize, SkiaFontProvider.DefaultTypeface);
        using var longLayout = SkiaTextLayout.Create(new('W', LongRunLength), FontSize, SkiaFontProvider.DefaultTypeface);
        using var bitmap = new SKBitmap(RasterWidth, RasterHeight);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Black };
        Action shortDraw = () => shortLayout.Draw(canvas, Origin, Origin, FontSize, paint);
        Action longDraw = () => longLayout.Draw(canvas, Origin, Origin, FontSize, paint);
        Action shortBounds = () => _ = shortLayout.GetInkBounds(FontSize);
        Action longBounds = () => _ = longLayout.GetInkBounds(FontSize);
        var shortDrawBytes = MeasureAllocations(shortDraw);
        var longDrawBytes = MeasureAllocations(longDraw);
        var shortBoundsBytes = MeasureAllocations(shortBounds);
        var longBoundsBytes = MeasureAllocations(longBounds);
        await Assert.That(longDrawBytes).IsLessThanOrEqualTo(shortDrawBytes + AllocationTolerance);
        await Assert.That(longBoundsBytes).IsLessThanOrEqualTo(shortBoundsBytes + AllocationTolerance);
    }

    /// <summary>Verifies that reusing a disposed layout does not expose shared cluster storage.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task RepeatedShortLayoutKeepsClusterResultsIndependent()
    {
        const string label = "Pump station online";
        var request = SkiaFontProvider.DefaultTypeface;
        using var first = SkiaTextLayout.Create(label, FontSize, request);
        var clusters = first.GetClusters(label);
        var expected = clusters.ToArray();
        clusters.Clear();
        first.Dispose();
        using var second = SkiaTextLayout.Create(label, FontSize, request);
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await Assert.That(second.GetClusters(label).SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies that one allocation spike is excluded while repeated allocation growth remains visible.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AllocationSamplesExcludeOnlyOneSpike()
    {
        const int SpikeSize = 8192;
        const int SpikeCount = 2;
        var calls = 0;
        var oneSpikeBytes = MeasureAllocations(() =>
        {
            calls++;
            if (calls != IterationCount + 1)
            {
                return;
            }

            GC.KeepAlive(new byte[SpikeSize]);
        });

        calls = 0;
        var twoSpikeBytes = MeasureAllocations(() =>
        {
            calls++;
            if (calls is <= IterationCount or > IterationCount + SpikeCount)
            {
                return;
            }

            GC.KeepAlive(new byte[SpikeSize]);
        });

        var sustainedBytes = MeasureAllocations(static () => GC.KeepAlive(new byte[128]));
        await Assert.That(oneSpikeBytes).IsLessThanOrEqualTo(AllocationTolerance);
        await Assert.That(twoSpikeBytes).IsGreaterThan(AllocationTolerance);
        await Assert.That(sustainedBytes).IsGreaterThan(AllocationTolerance);
    }

    /// <summary>Measures synchronous managed allocations after warming the native and pooled paths.</summary>
    /// <param name="operation">The operation to repeat.</param>
    /// <returns>The managed bytes allocated during the sample, excluding its largest measurement.</returns>
    private static long MeasureAllocations(Action operation)
    {
        for (var index = 0; index < IterationCount; index++)
        {
            operation();
        }

        Span<long> samples = stackalloc long[IterationCount];
        for (var index = 0; index < IterationCount; index++)
        {
            var sampleStart = GC.GetAllocatedBytesForCurrentThread();
            operation();
            samples[index] = GC.GetAllocatedBytesForCurrentThread() - sampleStart;
        }

        return TotalExcludingLargestSample(samples);
    }

    /// <summary>Removes at most one isolated allocation from a set of samples.</summary>
    /// <param name="samples">The measured managed allocations.</param>
    /// <returns>The sum of all samples except the largest.</returns>
    private static long TotalExcludingLargestSample(ReadOnlySpan<long> samples)
    {
        long total = 0;
        long largest = 0;
        foreach (var sample in samples)
        {
            total += sample;
            largest = Math.Max(largest, sample);
        }

        return total - largest;
    }

    /// <summary>Renders a drawing operation into deterministic encoded pixels.</summary>
    /// <param name="draw">The drawing operation.</param>
    /// <returns>The lossless encoded raster.</returns>
    private static byte[] Render(Action<SKCanvas> draw)
    {
        using var bitmap = new SKBitmap(RasterWidth, RasterHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        draw(canvas);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, EncodingQuality);
        return data.ToArray();
    }
}
