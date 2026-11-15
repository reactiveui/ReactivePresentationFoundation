// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks font lookup identity, allocation, concurrency, and shared native lifetime.</summary>
[NotInParallel]
public sealed class SkiaFontProviderCacheTests
{
    /// <summary>Defines enough iterations to warm generic hashing and lookup.</summary>
    private const int WarmupCount = 256;

    /// <summary>Defines the measured retained lookup count.</summary>
    private const int LookupCount = 1_024;

    /// <summary>Defines concurrent native font consumers.</summary>
    private const int ConcurrentCount = 8;

    /// <summary>Defines the native reference font size.</summary>
    private const int FontSize = 16;

    /// <summary>Defines the maximum number of retained requested faces.</summary>
    private const int RetainedCapacity = 32;

    /// <summary>Defines enough unique requests to exceed requested admission.</summary>
    private const int ChurnCount = 64;

    /// <summary>Defines the requested family used to verify retained hits.</summary>
    private const string RequestedFamily = "Segoe UI";

    /// <summary>Defines the normalized sans-serif fallback family.</summary>
    private const string SansFamily = "Sans";

    /// <summary>Defines one visible glyph supported by the installed reference fonts.</summary>
    private const string TestGlyph = "A";

    /// <summary>Verifies case-insensitive key equality and hashing without losing request dimensions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestedKeysPreserveCaseInsensitiveNamesAndExactDimensions()
    {
        var normal = new Typeface(RequestedFamily);
        var key = FontFaceKey.Requested(normal);
        var equivalent = key with { Family = "sEgOe uI", Style = "nOrMaL" };
        var entries = new Dictionary<FontFaceKey, int> { [key] = 1 };
        Typeface[] changes =
        [
            new(new(RequestedFamily), FontStyles.Italic, FontWeights.Normal, FontStretches.Normal),
            new(new(RequestedFamily), FontStyles.Oblique, FontWeights.Normal, FontStretches.Normal),
            new(new(RequestedFamily), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal),
            new(new(RequestedFamily), FontStyles.Normal, FontWeights.Normal, FontStretches.Condensed),
            new("Segoe UI Mono")
        ];
        await Assert.That(key.Equals(equivalent)).IsTrue();
        await Assert.That(key.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
        await Assert.That(entries.ContainsKey(equivalent)).IsTrue();
        foreach (var changed in changes)
        {
            await Assert.That(key.Equals(FontFaceKey.Requested(changed))).IsFalse();
        }

        var italic = FontFaceKey.Requested(changes[0]);
        await Assert.That(italic.Equals(FontFaceKey.Requested(changes[1]))).IsFalse();
        var defaultWeight = new Typeface(normal.FontFamily, FontStyles.Normal, default, default);
        await Assert.That(key.Equals(FontFaceKey.Requested(defaultWeight))).IsTrue();
    }

    /// <summary>Verifies normalized fallback groups retain family, boldness, slant, and namespace.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FallbackKeysRetainTheExistingGroupBoundaries()
    {
        var regular = FontFaceKey.Fallback(SansFamily, false, false);
        var equivalent = FontFaceKey.Fallback("sAnS", false, false);
        await Assert.That(regular.Equals(equivalent)).IsTrue();
        await Assert.That(regular.GetHashCode()).IsEqualTo(equivalent.GetHashCode());
        await Assert.That(regular.Equals(FontFaceKey.Fallback("Serif", false, false))).IsFalse();
        await Assert.That(regular.Equals(FontFaceKey.Fallback(SansFamily, true, false))).IsFalse();
        await Assert.That(regular.Equals(FontFaceKey.Fallback(SansFamily, false, true))).IsFalse();
        await Assert.That(regular.Equals(regular with { IsFallback = false })).IsFalse();
    }

    /// <summary>Verifies a retained lookup creates no temporary managed keys or formatting boxes.</summary>
    /// <param name="forceFallback">Whether to fill requested admission before warming an unseen family.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WarmedResolveAllocatesNoManagedMemory(bool forceFallback)
    {
        if (forceFallback)
        {
            ChurnRequests(RequestedFamily, FontStyles.Normal);
        }

        var request = new Typeface(forceFallback ? "RPF Warmed Fallback Sans" : RequestedFamily);
        var expected = SkiaFontProvider.Resolve(request);
        for (var index = 0; index < WarmupCount; index++)
        {
            _ = SkiaFontProvider.Resolve(request);
        }

        var sameFace = true;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < LookupCount; index++)
        {
            sameFace &= ReferenceEquals(expected, SkiaFontProvider.Resolve(request));
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(sameFace).IsTrue();
        var equivalent = new Typeface(request.FontFamily.Source.ToUpperInvariant());
        await Assert.That(ReferenceEquals(expected, SkiaFontProvider.Resolve(equivalent))).IsTrue();
    }

    /// <summary>Verifies concurrent callers reuse one face while independently disposing native fonts.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConcurrentResolveKeepsTheSharedFaceAlive()
    {
        var request = new Typeface("RPF Concurrent Cache Sans");
        var tasks = new Task<(SKTypeface Face, float Width)>[ConcurrentCount];
        for (var index = 0; index < tasks.Length; index++)
        {
            tasks[index] = Task.Run(() => ResolveAndMeasure(request));
        }

        var results = await Task.WhenAll(tasks);
        var expected = results[0].Face;
        foreach (var result in results)
        {
            await Assert.That(ReferenceEquals(expected, result.Face)).IsTrue();
            await Assert.That(result.Width).IsGreaterThan(0);
        }

        using var surviving = new SKFont(expected, FontSize);
        await Assert.That(surviving.MeasureText(TestGlyph)).IsGreaterThan(0);
        await Assert.That(ReferenceEquals(expected, SkiaFontProvider.Resolve(request))).IsTrue();
    }

    /// <summary>Verifies unique requests cannot retain more than the existing requested and fallback bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RequestChurnIsBoundedAndDoesNotDisposeEarlierFaces()
    {
        var retained = SkiaFontProvider.Resolve(new(RequestedFamily));
        string[] families = ["RPF Cache Sans", "RPF Cache Serif", "RPF Cache Mono"];
        FontStyle[] styles = [FontStyles.Normal, FontStyles.Italic, FontStyles.Oblique];
        foreach (var family in families)
        {
            foreach (var style in styles)
            {
                ChurnRequests(family, style);
            }
        }

        await Assert.That(SkiaFontProvider.RetainedFaceCount).IsLessThanOrEqualTo(RetainedCapacity);
        using var surviving = new SKFont(retained, FontSize);
        await Assert.That(surviving.MeasureText(TestGlyph)).IsGreaterThan(0);
        var reloaded = SkiaFontProvider.Resolve(new(RequestedFamily));
        await Assert.That(reloaded.FamilyName).IsEqualTo(retained.FamilyName);
        using var reloadedFont = new SKFont(reloaded, FontSize);
        await Assert.That(reloadedFont.MeasureText(TestGlyph)).IsEqualTo(surviving.MeasureText(TestGlyph));
    }

    /// <summary>Verifies newly admitted faces remain cached together after saturation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaturatedCacheRetainsAlternatingRecentRequests()
    {
        ChurnRequests("RPF Saturated Cache", FontStyles.Normal);
        var first = new Typeface("RPF Saturated Recent First");
        var second = new Typeface("RPF Saturated Recent Second");
        var firstFace = SkiaFontProvider.Resolve(first);
        var secondFace = SkiaFontProvider.Resolve(second);

        for (var index = 0; index < WarmupCount; index++)
        {
            await Assert.That(ReferenceEquals(firstFace, SkiaFontProvider.Resolve(first))).IsTrue();
            await Assert.That(ReferenceEquals(secondFace, SkiaFontProvider.Resolve(second))).IsTrue();
        }

        await Assert.That(SkiaFontProvider.RetainedFaceCount).IsLessThanOrEqualTo(RetainedCapacity);
    }

    /// <summary>Verifies saturation evicts the oldest insertion while preserving later faces.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SaturatedCacheEvictsOldestRequestedFace()
    {
        const int capacity = 32;
        var requests = new Typeface[capacity];
        var faces = new SKTypeface[capacity];
        for (var index = 0; index < capacity; index++)
        {
            requests[index] = new($"RPF FIFO Cache {index}");
            faces[index] = SkiaFontProvider.Resolve(requests[index]);
        }

        _ = SkiaFontProvider.Resolve(new("RPF FIFO Cache Overflow"));
        for (var index = 1; index < capacity; index++)
        {
            await Assert.That(ReferenceEquals(faces[index], SkiaFontProvider.Resolve(requests[index]))).IsTrue();
        }

        if (OperatingSystem.IsLinux())
        {
            // Skia may canonicalize system faces on other platforms even after cache eviction.
            await Assert.That(ReferenceEquals(faces[0], SkiaFontProvider.Resolve(requests[0]))).IsFalse();
        }

        using var surviving = new SKFont(faces[0], FontSize);
        await Assert.That(surviving.MeasureText(TestGlyph)).IsGreaterThan(0);
    }

    /// <summary>Exercises each weight and width without retaining caller-created native fonts.</summary>
    /// <param name="family">The logical family prefix.</param>
    /// <param name="style">The requested slant.</param>
    private static void ChurnRequests(string family, FontStyle style)
    {
        for (var index = 0; index < ChurnCount; index++)
        {
            var weight = (index & 1) == 0 ? FontWeights.Normal : FontWeights.Bold;
            var stretch = (index & 1) == 0 ? FontStretches.Condensed : FontStretches.Expanded;
            _ = SkiaFontProvider.Resolve(new(new($"{family} {index}"), style, weight, stretch));
        }
    }

    /// <summary>Resolves repeatedly and disposes only the caller-owned native font.</summary>
    /// <param name="request">The shared requested identity.</param>
    /// <returns>The retained face and independently measured native width.</returns>
    private static (SKTypeface Face, float Width) ResolveAndMeasure(Typeface request)
    {
        var face = SkiaFontProvider.Resolve(request);
        for (var index = 0; index < WarmupCount; index++)
        {
            if (!ReferenceEquals(face, SkiaFontProvider.Resolve(request)))
            {
                throw new InvalidOperationException("Concurrent lookup changed the retained face.");
            }
        }

        using var font = new SKFont(face, FontSize);
        return (face, font.MeasureText(TestGlyph));
    }
}
