// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks managed shaping reuse against independent native shaping.</summary>
public sealed class SkiaShapingCacheTests
{
    /// <summary>Defines the regular shaping font size.</summary>
    private const int FontSize = 24;

    /// <summary>Defines the larger isolation font size.</summary>
    private const int LargerFontSize = 32;

    /// <summary>Defines the maximum retained entries.</summary>
    private const int EntryCapacity = 256;

    /// <summary>Defines the maximum retained bytes.</summary>
    private const int ByteCapacity = 512 * 1024;

    /// <summary>Defines a run that exceeds text admission.</summary>
    private const int OversizedLength = EntryCapacity + 1;

    /// <summary>Defines enough unique long runs to exceed byte admission before entry admission.</summary>
    private const int BytePressureCount = 160;

    /// <summary>Defines the churn iteration count.</summary>
    private const int ChurnCount = 600;

    /// <summary>Defines concurrent native shaping callers.</summary>
    private const int ConcurrentCount = 8;

    /// <summary>Defines the horizontal isolation scale.</summary>
    private const float HorizontalScale = 1.5F;

    /// <summary>Defines the isolation skew.</summary>
    private const float FontSkew = 0.25F;

    /// <summary>Defines the raster width.</summary>
    private const int RasterWidth = 8192;

    /// <summary>Defines the raster height.</summary>
    private const int RasterHeight = 64;

    /// <summary>Defines the raster baseline.</summary>
    private const int RasterBaseline = 40;

    /// <summary>Defines the raster origin.</summary>
    private const int RasterOrigin = 4;

    /// <summary>Defines PNG encoding quality.</summary>
    private const int EncodingQuality = 100;

    /// <summary>Defines the ligature run shared by isolation cases.</summary>
    private const string OfficeText = "office";

    /// <summary>Defines the combining run shared by reuse cases.</summary>
    private const string CombiningText = "office e\u0301";

    /// <summary>Defines independent transient face reloads.</summary>
    private const int TransientReloadCount = 2;

    /// <summary>Defines direction isolation.</summary>
    private const int DirectionConfiguration = 1;

    /// <summary>Defines script isolation.</summary>
    private const int ScriptConfiguration = 2;

    /// <summary>Defines language isolation.</summary>
    private const int LanguageConfiguration = 3;

    /// <summary>Defines shaping flag isolation.</summary>
    private const int FlagsConfiguration = 4;

    /// <summary>Defines cluster policy isolation.</summary>
    private const int ClusterConfiguration = 5;

    /// <summary>Defines a second controlled font design scale.</summary>
    private const int AlternateUnitsPerEm = 2048;

    /// <summary>Verifies pooled shapers retain exact native results across different runs and font sizes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PooledShaperMatchesIndependentNativeRuns()
    {
        var creations = 0;
        using var pool = new SkiaShaperPool(1, face =>
        {
            _ = Interlocked.Increment(ref creations);
            return new(face);
        });
        using var normal = new SKFont(SkiaFontProvider.Default, FontSize);
        using var larger = new SKFont(SkiaFontProvider.Default, LargerFontSize);
        foreach (var font in new[] { normal, larger })
        {
            foreach (var text in new[] { "office ffi", "e\u0301 A\u0308", "\u05E9\u05DC\u05D5\u05DD", "A\U0001F600B" })
            {
                using var nativeBuffer = CreateBuffer(text);
                using var native = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
                var expected = native.Shape(nativeBuffer, font);
                using var buffer = CreateBuffer(text);
                var actual = pool.Shape(buffer, font, true);
                await AssertResult(expected, actual, font);
                await Assert.That(pool.RetainedCount).IsEqualTo(1);
            }
        }

        await Assert.That(creations).IsEqualTo(1);

        using var transientPool = new SkiaShaperPool(1);
        using var source = SkiaFontProvider.Default.OpenStream(out var faceIndex);
        using var transientFace = SKTypeface.FromStream(source, faceIndex);
        using var transientFont = new SKFont(transientFace, FontSize);
        using var transient = CreateBuffer(OfficeText);
        _ = transientPool.Shape(transient, transientFont, false);
        await Assert.That(transientPool.RetainedCount).IsEqualTo(0);
    }

    /// <summary>Verifies simultaneous calls use bounded, independently leased native shapers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PooledShapersRemainBoundedUnderConcurrentCalls()
    {
        using var pool = new SkiaShaperPool(TransientReloadCount);
        var tasks = new Task[ConcurrentCount];
        for (var index = 0; index < tasks.Length; index++)
        {
            var taskIndex = index;
            tasks[index] = Task.Run(async () =>
            {
                using var font = new SKFont(SkiaFontProvider.Default, (taskIndex & 1) == 0 ? FontSize : LargerFontSize);
                var text = $"office {taskIndex} e\u0301";
                using var baselineBuffer = CreateBuffer(text);
                using var native = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
                var expected = native.Shape(baselineBuffer, font);
                using var buffer = CreateBuffer(text);
                var actual = pool.Shape(buffer, font, true);
                await AssertResult(expected, actual, font);
            });
        }

        await Task.WhenAll(tasks);
        await Assert.That(pool.RetainedCount).IsLessThanOrEqualTo(TransientReloadCount);
    }

    /// <summary>Verifies disposing the pool releases idle shapers and rejects further leases.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedShaperPoolReleasesAndRejectsLeases()
    {
        var pool = new SkiaShaperPool(1);
        using var font = new SKFont(SkiaFontProvider.Default, FontSize);
        using var buffer = CreateBuffer(OfficeText);
        _ = pool.Shape(buffer, font, true);
        pool.Dispose();
        pool.Dispose();
        await Assert.That(pool.RetainedCount).IsEqualTo(0);
        using var next = CreateBuffer(OfficeText);
        await Assert.That(() => pool.Shape(next, font, true)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies disposal during an outstanding lease does not retain or share its shaper.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposingPoolDuringOutstandingLeaseDiscardsTheReturn()
    {
        const int WaitSeconds = 10;
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var creations = 0;
        using var pool = new SkiaShaperPool(1, face =>
        {
            var shaper = new SkiaFeatureShaper(face);
            if (Interlocked.Increment(ref creations) == 1)
            {
                entered.Set();
                release.Wait();
            }

            return shaper;
        });
        var first = Task.Run(() =>
        {
            using var font = new SKFont(SkiaFontProvider.Default, FontSize);
            using var buffer = CreateBuffer(OfficeText);
            return pool.Shape(buffer, font, true);
        });
        try
        {
            await Assert.That(entered.Wait(TimeSpan.FromSeconds(WaitSeconds))).IsTrue();
            using var font = new SKFont(SkiaFontProvider.Default, FontSize);
            using var buffer = CreateBuffer(CombiningText);
            _ = pool.Shape(buffer, font, true);
            await Assert.That(creations).IsEqualTo(TransientReloadCount);
            pool.Dispose();
        }
        finally
        {
            release.Set();
        }

        _ = await first;
        await Assert.That(pool.RetainedCount).IsEqualTo(0);
        using var nextFont = new SKFont(SkiaFontProvider.Default, FontSize);
        using var nextBuffer = CreateBuffer(OfficeText);
        await Assert.That(() => pool.Shape(nextBuffer, nextFont, true)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies the retention limit applies across distinct face identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PooledShapersBoundDistinctFaces()
    {
        using var source = SkiaFontProvider.Default.OpenStream(out var faceIndex);
        using var otherFace = SKTypeface.FromStream(source, faceIndex);
        using var original = new SKFont(SkiaFontProvider.Default, FontSize);
        using var other = new SKFont(otherFace, FontSize);
        using var pool = new SkiaShaperPool(1);
        foreach (var font in new[] { original, other, original })
        {
            using var expectedBuffer = CreateBuffer(CombiningText);
            using var native = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
            var expected = native.Shape(expectedBuffer, font);
            using var actualBuffer = CreateBuffer(CombiningText);
            var actual = pool.Shape(actualBuffer, font, true);
            await AssertResult(expected, actual, font);
            await Assert.That(pool.RetainedCount).IsEqualTo(1);
        }
    }

    /// <summary>Verifies alternating pooled faces retain their distinct native advances.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PooledShapersKeepDifferentFacesSeparate()
    {
        using var firstData = SKData.CreateCopy(ControlledTrueTypeFont.Create());
        using var secondData = SKData.CreateCopy(ControlledTrueTypeFont.Create(unitsPerEm: AlternateUnitsPerEm));
        using var firstFace = SKTypeface.FromData(firstData);
        using var secondFace = SKTypeface.FromData(secondData);
        using var first = new SKFont(firstFace, FontSize);
        using var second = new SKFont(secondFace, FontSize);
        using var pool = new SkiaShaperPool(TransientReloadCount);
        using var firstBuffer = CreateBuffer("ABC");
        using var secondBuffer = CreateBuffer("ABC");
        using var firstNative = new SkiaSharp.HarfBuzz.SKShaper(firstFace);
        using var secondNative = new SkiaSharp.HarfBuzz.SKShaper(secondFace);
        var firstExpected = firstNative.Shape(firstBuffer, first);
        var secondExpected = secondNative.Shape(secondBuffer, second);
        await Assert.That(firstExpected.Width).IsNotEqualTo(secondExpected.Width);
        foreach (var font in new[] { first, second, first, second })
        {
            using var buffer = CreateBuffer("ABC");
            var actual = pool.Shape(buffer, font, true);
            await AssertResult(ReferenceEquals(font, first) ? firstExpected : secondExpected, actual, font);
        }

        await Assert.That(pool.RetainedCount).IsEqualTo(TransientReloadCount);
    }

    /// <summary>Verifies that reused glyphs preserve native positions and raster output.</summary>
    /// <param name="text">The Unicode run to shape.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("office ffi")]
    [Arguments("e\u0301 A\u0308")]
    [Arguments("A\U0001F600B")]
    [Arguments("\u05E9\u05DC\u05D5\u05DD")]
    [Arguments("\u4E2D\u6587")]
    public async Task RepeatedRunMatchesIndependentNativeResult(string text)
    {
        var cache = new SkiaShapingCache();
        using var font = new SKFont(SkiaFontProvider.Default, FontSize);
        using var baselineBuffer = CreateBuffer(text);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        var expected = shaper.Shape(baselineBuffer, font);
        using var firstBuffer = CreateBuffer(text);
        var first = cache.Shape(text, firstBuffer, font, true);
        using var secondBuffer = CreateBuffer(text);
        var second = cache.Shape(text, secondBuffer, font, true);
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
        await AssertResult(expected, second, font);
    }

    /// <summary>Verifies that all font geometry and actual face identities distinguish results.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DifferentFontsMatchNativeResults()
    {
        var cache = new SkiaShapingCache();
        using var source = SkiaFontProvider.Default.OpenStream(out var faceIndex);
        using var otherFace = SKTypeface.FromStream(source, faceIndex);
        await Assert.That(ReferenceEquals(SkiaFontProvider.Default, otherFace)).IsFalse();
        using var original = new SKFont(SkiaFontProvider.Default, FontSize);
        using var size = new SKFont(SkiaFontProvider.Default, LargerFontSize);
        using var scale = new SKFont(SkiaFontProvider.Default, FontSize, HorizontalScale);
        using var skew = new SKFont(SkiaFontProvider.Default, FontSize, 1, FontSkew);
        using var face = new SKFont(otherFace, FontSize);
        SKFont[] fonts = [original, size, scale, skew, face];
        foreach (var font in fonts)
        {
            using var baselineBuffer = CreateBuffer(OfficeText);
            using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
            var expected = shaper.Shape(baselineBuffer, font);
            using var buffer = CreateBuffer(OfficeText);
            var actual = cache.Shape(OfficeText, buffer, font, true);
            await AssertResult(expected, actual, font);
        }

        await Assert.That(cache.Count).IsEqualTo(fonts.Length);
    }

    /// <summary>Verifies that eviction and oversized runs retain native output and bounded storage.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChurnAndOversizedRunRemainBounded()
    {
        var cache = new SkiaShapingCache();
        using var font = new SKFont(SkiaFontProvider.Default, FontSize);
        for (var index = 0; index < ChurnCount; index++)
        {
            var text = $"office {index}";
            using var buffer = CreateBuffer(text);
            _ = cache.Shape(text, buffer, font, true);
            await Assert.That(cache.Count).IsLessThanOrEqualTo(EntryCapacity);
            await Assert.That(cache.Bytes).IsLessThanOrEqualTo(ByteCapacity);
        }

        var count = cache.Count;
        var oversized = new string('W', OversizedLength);
        using var baselineBuffer = CreateBuffer(oversized);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        var expected = shaper.Shape(baselineBuffer, font);
        using var oversizedBuffer = CreateBuffer(oversized);
        var actual = cache.Shape(oversized, oversizedBuffer, font, true);
        await AssertResult(expected, actual, font);
        await Assert.That(cache.Count).IsEqualTo(count);
    }

    /// <summary>Verifies that transient face results are shaped without admission.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TransientFacesAreNeverRetained()
    {
        var cache = new SkiaShapingCache();
        for (var index = 0; index < TransientReloadCount; index++)
        {
            using var source = SkiaFontProvider.Default.OpenStream(out var faceIndex);
            using var face = SKTypeface.FromStream(source, faceIndex);
            using var font = new SKFont(face, FontSize);
            using var baselineBuffer = CreateBuffer(OfficeText);
            using var shaper = new SkiaSharp.HarfBuzz.SKShaper(face);
            var expected = shaper.Shape(baselineBuffer, font);
            using var buffer = CreateBuffer(OfficeText);
            var actual = cache.Shape(OfficeText, buffer, font, false);
            await AssertResult(expected, actual, font);
        }

        await Assert.That(cache.Count).IsEqualTo(0);
        await Assert.That(cache.Bytes).IsEqualTo(0);
    }

    /// <summary>Verifies that concurrent misses use independent native buffers and fonts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConcurrentCallsMatchNativeResults()
    {
        var cache = new SkiaShapingCache();
        var tasks = new Task[ConcurrentCount];
        for (var index = 0; index < tasks.Length; index++)
        {
            tasks[index] = Task.Run(async () =>
            {
                using var font = new SKFont(SkiaFontProvider.Default, FontSize);
                using var baselineBuffer = CreateBuffer(CombiningText);
                using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
                var expected = shaper.Shape(baselineBuffer, font);
                using var buffer = CreateBuffer(CombiningText);
                var actual = cache.Shape(CombiningText, buffer, font, true);
                await AssertResult(expected, actual, font);
            });
        }

        await Task.WhenAll(tasks);
        await Assert.That(cache.Count).IsEqualTo(1);
    }

    /// <summary>Verifies that byte eviction occurs before the entry limit for long admissible runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BytePressureEvictsBeforeEntryLimit()
    {
        var cache = new SkiaShapingCache();
        using var font = new SKFont(SkiaFontProvider.Default, FontSize);
        for (var index = 0; index < BytePressureCount; index++)
        {
            var text = $"{index}".PadRight(EntryCapacity, 'W');
            using var buffer = CreateBuffer(text);
            _ = cache.Shape(text, buffer, font, true);
        }

        await Assert.That(cache.Count).IsLessThan(BytePressureCount);
        await Assert.That(cache.Bytes).IsLessThanOrEqualTo(ByteCapacity);
        var repeated = "0".PadRight(EntryCapacity, 'W');
        using var baselineBuffer = CreateBuffer(repeated);
        using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
        var expected = shaper.Shape(baselineBuffer, font);
        using var repeatedBuffer = CreateBuffer(repeated);
        await AssertResult(expected, cache.Shape(repeated, repeatedBuffer, font, true), font);
    }

    /// <summary>Verifies that explicitly overridden segment properties isolate the same text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitSegmentPropertiesIsolateResults()
    {
        const int ConfigurationCount = 6;
        var cache = new SkiaShapingCache();
        using var font = new SKFont(SkiaFontProvider.Default, FontSize);
        for (var configuration = 0; configuration < ConfigurationCount; configuration++)
        {
            using var baselineBuffer = CreateBuffer(CombiningText);
            ConfigureBuffer(baselineBuffer, configuration);
            using var shaper = new SkiaSharp.HarfBuzz.SKShaper(font.Typeface);
            var expected = shaper.Shape(baselineBuffer, font);
            using var buffer = CreateBuffer(CombiningText);
            ConfigureBuffer(buffer, configuration);
            _ = cache.Shape(CombiningText, buffer, font, true);
            using var reusedBuffer = CreateBuffer(CombiningText);
            ConfigureBuffer(reusedBuffer, configuration);
            await AssertResult(expected, cache.Shape(CombiningText, reusedBuffer, font, true), font);
        }

        await Assert.That(cache.Count).IsEqualTo(ConfigurationCount);
    }

    /// <summary>Verifies that mutating publicly projected clusters cannot mutate retained glyphs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PublicClusterMutationDoesNotChangeLaterLayout()
    {
        var measurer = new SkiaTextMeasurer();
        var request = SkiaFontProvider.DefaultTypeface;
        var expected = new List<TextCluster>(measurer.Shape(CombiningText, FontSize, request));
        var projected = measurer.Shape(CombiningText, FontSize, request);
        ((List<TextCluster>)projected).Clear();
        var actual = measurer.Shape(CombiningText, FontSize, request);
        await Assert.That(actual.SequenceEqual(expected)).IsTrue();
    }

    /// <summary>Verifies that a reused fallback-separated substring projects its current logical offset.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SameSubstringAtDifferentOffsetsProjectsCurrentOffsets()
    {
        const string Prefix = "日本語";
        var request = new Typeface("Arial");
        var measurer = new SkiaTextMeasurer();
        var expected = measurer.Shape(OfficeText, FontSize, request);
        foreach (var prefix in new[] { Prefix, Prefix + Prefix })
        {
            var actual = new List<TextCluster>();
            foreach (var cluster in measurer.Shape(prefix + OfficeText, FontSize, request))
            {
                if (cluster.Start >= prefix.Length)
                {
                    actual.Add(cluster);
                }
            }

            await Assert.That(actual.Count).IsEqualTo(expected.Count);
            for (var index = 0; index < actual.Count; index++)
            {
                await Assert.That(actual[index].Start).IsEqualTo(prefix.Length + expected[index].Start);
                await Assert.That(actual[index].Length).IsEqualTo(expected[index].Length);
                await Assert.That(actual[index].Width).IsEqualTo(expected[index].Width);
            }
        }
    }

    /// <summary>Verifies available CJK fallback glyphs with an independent native raster baseline.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AvailableCjkFaceMatchesNativeGlyphs()
    {
        const string Text = "日本語";
        var ownedFaces = new List<SKTypeface>();
        var fallback = SkiaFontProvider.ResolveFallback(SkiaFontProvider.DefaultTypeface, Text, ownedFaces);
        try
        {
            if (fallback is not { } resolved)
            {
                Skip.Test("No installed face covers the CJK sample.");
                return;
            }

            var cache = new SkiaShapingCache();
            using var font = resolved.CreateFont(FontSize);
            using var baselineBuffer = CreateBuffer(Text);
            using var shaper = new SkiaSharp.HarfBuzz.SKShaper(resolved.Face);
            var expected = shaper.Shape(baselineBuffer, font);
            using var firstBuffer = CreateBuffer(Text);
            _ = cache.Shape(Text, firstBuffer, font, ownedFaces.Count == 0);
            using var secondBuffer = CreateBuffer(Text);
            var actual = cache.Shape(Text, secondBuffer, font, ownedFaces.Count == 0);
            await Assert.That(Array.TrueForAll(actual.Codepoints, static glyph => glyph != 0)).IsTrue();
            await AssertResult(expected, actual, font);
        }
        finally
        {
            foreach (var ownedFace in ownedFaces)
            {
                ownedFace.Dispose();
            }
        }
    }

    /// <summary>Overrides one effective shaping setting for each independent key case.</summary>
    /// <param name="buffer">The unshaped buffer to configure.</param>
    /// <param name="configuration">The setting isolation case.</param>
    private static void ConfigureBuffer(HarfBuzzSharp.Buffer buffer, int configuration)
    {
        buffer.Language = new("en");
        if (configuration == DirectionConfiguration)
        {
            buffer.Direction = HarfBuzzSharp.Direction.RightToLeft;
        }
        else if (configuration == ScriptConfiguration)
        {
            buffer.Script = HarfBuzzSharp.Script.Hebrew;
        }
        else if (configuration == LanguageConfiguration)
        {
            buffer.Language = new("tr");
        }
        else if (configuration == FlagsConfiguration)
        {
            buffer.Flags = HarfBuzzSharp.BufferFlags.BeginningOfText;
        }
        else if (configuration == ClusterConfiguration)
        {
            buffer.ClusterLevel = HarfBuzzSharp.ClusterLevel.Characters;
        }
    }

    /// <summary>Creates an independent UTF-8 buffer with guessed segment properties.</summary>
    /// <param name="text">The run to encode.</param>
    /// <returns>The owned native buffer.</returns>
    private static HarfBuzzSharp.Buffer CreateBuffer(string text)
    {
        var buffer = new HarfBuzzSharp.Buffer();
        buffer.AddUtf8(text);
        buffer.GuessSegmentProperties();
        return buffer;
    }

    /// <summary>Compares native glyph data and rendered pixels.</summary>
    /// <param name="expected">The independent native result.</param>
    /// <param name="actual">The reused result.</param>
    /// <param name="font">The rendering font.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task AssertResult(SkiaSharp.HarfBuzz.SKShaper.Result expected, SkiaShapingResult actual, SKFont font)
    {
        await Assert.That(actual.Width).IsEqualTo(expected.Width);
        await Assert.That(actual.Codepoints.SequenceEqual(expected.Codepoints)).IsTrue();
        await Assert.That(actual.Clusters.SequenceEqual(expected.Clusters)).IsTrue();
        await Assert.That(actual.Points.SequenceEqual(expected.Points)).IsTrue();
        await Assert.That(Render(actual.Codepoints, actual.Points, font).SequenceEqual(Render(expected.Codepoints, expected.Points, font))).IsTrue();
    }

    /// <summary>Renders positioned glyphs into a deterministic pixel buffer.</summary>
    /// <param name="codepoints">The glyph identifiers.</param>
    /// <param name="points">The glyph positions.</param>
    /// <param name="font">The rendering font.</param>
    /// <returns>The encoded raster.</returns>
    private static byte[] Render(uint[] codepoints, SKPoint[] points, SKFont font)
    {
        using var bitmap = new SKBitmap(RasterWidth, RasterHeight);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        using var paint = new SKPaint { Color = SKColors.Black, IsAntialias = true };
        using var builder = new SKTextBlobBuilder();
        var glyphs = new ushort[codepoints.Length];
        for (var index = 0; index < glyphs.Length; index++)
        {
            glyphs[index] = checked((ushort)codepoints[index]);
        }

        builder.AddPositionedRun(glyphs, font, points);
        using var blob = builder.Build();
        canvas.DrawText(blob, RasterOrigin, RasterBaseline, paint);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, EncodingQuality);
        return data.ToArray();
    }
}
