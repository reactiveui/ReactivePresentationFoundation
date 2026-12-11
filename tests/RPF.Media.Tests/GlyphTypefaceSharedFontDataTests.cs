// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks that typefaces of one font file share its parsed data, and that the sharing follows the file.</summary>
public sealed class GlyphTypefaceSharedFontDataTests
{
    /// <summary>The size that a font file is padded to, so that a copy of it is easy to see in the allocation of a typeface.</summary>
    private const int PaddedFontBytes = 1_000_000;

    /// <summary>The number of typefaces that are created in a measurement.</summary>
    private const int Typefaces = 20;

    /// <summary>The bytes that creating a typeface from a font file that was read before may allocate, a fraction of the file.</summary>
    private const int SharedAllocationBound = 64 * 1024;

    /// <summary>The design units of the first font.</summary>
    private const int FirstUnitsPerEm = 1000;

    /// <summary>The design units of the replacement font.</summary>
    private const int SecondUnitsPerEm = 2048;

    /// <summary>The number of threads that load one font at once.</summary>
    private const int Threads = 8;

    /// <summary>The first font of a cache test.</summary>
    private const int FirstSlot = 0;

    /// <summary>The second font of a cache test.</summary>
    private const int SecondSlot = 1;

    /// <summary>The third font of a cache test.</summary>
    private const int ThirdSlot = 2;

    /// <summary>A write time later than the first one that the tests use.</summary>
    private const long NewerWriteTicks = 2;

    /// <summary>The file name of the font.</summary>
    private const string FontFileName = "font.ttf";

    /// <summary>The extra bytes of the replacement font that has another length.</summary>
    private const int LengthDifference = 4;

    /// <summary>The seconds that the write time of a replaced file is moved on.</summary>
    private const int WriteTimeStep = 2;

    /// <summary>A byte budget that no font fits in.</summary>
    private const int TinyBudget = 100;

    /// <summary>The number of fonts that the small cache retains.</summary>
    private const int SmallCacheEntries = 2;

    /// <summary>The number of fonts that the larger cache retains.</summary>
    private const int LargeCacheEntries = 4;

    /// <summary>Typefaces that name a font file that was read before do not read or copy it again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ARepeatedFontFileIsNotCopiedAgain()
    {
        using var directory = new TemporaryDirectory();
        var uri = directory.Write(FontFileName, Padded(ControlledTrueTypeFont.Create(curve: Identity())));
        var first = new GlyphTypeface(uri);
        for (var index = 0; index < Typefaces; index++)
        {
            _ = new GlyphTypeface(uri).GlyphCount;
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Typefaces; index++)
        {
            _ = new GlyphTypeface(uri).GlyphCount;
        }

        var perTypeface = (GC.GetAllocatedBytesForCurrentThread() - before) / Typefaces;
        await Assert.That(perTypeface).IsLessThan(SharedAllocationBound);
        await Assert.That(new GlyphTypeface(uri).GlyphCount).IsEqualTo(first.GlyphCount);
    }

    /// <summary>A file that was replaced by another font is read again, also when the write time and the length look alike.</summary>
    /// <param name="sameLength">Whether the replacement has the length of the first font.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AReplacedFileIsReadAgain(bool sameLength)
    {
        using var directory = new TemporaryDirectory();
        var first = ControlledTrueTypeFont.Create(unitsPerEm: FirstUnitsPerEm, curve: Identity());
        var second = ControlledTrueTypeFont.Create(unitsPerEm: SecondUnitsPerEm, curve: Identity());
        var path = directory.PathOf(FontFileName);
        var uri = directory.Write(FontFileName, sameLength ? Padded(first) : first);
        var firstAdvance = new GlyphTypeface(uri).AdvanceWidths[1];
        _ = new GlyphTypeface(uri).AdvanceWidths[1];

        var firstWrite = File.GetLastWriteTimeUtc(path);
        await File.WriteAllBytesAsync(path, sameLength ? Padded(second) : Padded(second, PaddedFontBytes + LengthDifference));
        File.SetLastWriteTimeUtc(path, firstWrite.AddSeconds(WriteTimeStep));
        var secondAdvance = new GlyphTypeface(uri).AdvanceWidths[1];

        await Assert.That(secondAdvance).IsNotEqualTo(firstAdvance);
        await Assert.That(secondAdvance * SecondUnitsPerEm).IsEqualTo(firstAdvance * FirstUnitsPerEm);
    }

    /// <summary>A file written a moment ago is not shared: a replacement of the same size and write time must still be seen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AFileWrittenJustNowIsNotShared()
    {
        using var directory = new TemporaryDirectory();
        var first = ControlledTrueTypeFont.Create(unitsPerEm: FirstUnitsPerEm, curve: Identity());
        var second = ControlledTrueTypeFont.Create(unitsPerEm: SecondUnitsPerEm, curve: Identity());
        var path = directory.PathOf(FontFileName);
        _ = directory.Write(FontFileName, Padded(first));
        var writeTime = TimeProvider.System.GetUtcNow().UtcDateTime;
        File.SetLastWriteTimeUtc(path, writeTime);
        var uri = new Uri(path);
        var firstAdvance = new GlyphTypeface(uri).AdvanceWidths[1];

        await File.WriteAllBytesAsync(path, Padded(second));
        File.SetLastWriteTimeUtc(path, writeTime);
        var secondAdvance = new GlyphTypeface(uri).AdvanceWidths[1];

        await Assert.That(secondAdvance * SecondUnitsPerEm).IsEqualTo(firstAdvance * FirstUnitsPerEm);
        await Assert.That(secondAdvance).IsNotEqualTo(firstAdvance);
    }

    /// <summary>A file that was deleted is not served from the cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ADeletedFileIsNotServed()
    {
        using var directory = new TemporaryDirectory();
        var uri = directory.Write(FontFileName, ControlledTrueTypeFont.Create(curve: Identity()));
        _ = new GlyphTypeface(uri).GlyphCount;
        File.Delete(directory.PathOf(FontFileName));

        await Assert.That(() => new GlyphTypeface(uri)).Throws<FileNotFoundException>();
    }

    /// <summary>A face that a cache evicted stays usable by the typefaces that hold it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEvictedFaceStaysUsable()
    {
        using var directory = new TemporaryDirectory();
        var uri = directory.Write(FontFileName, ControlledTrueTypeFont.Create(curve: Identity()));
        var face = new GlyphTypeface(uri);
        var count = face.GlyphCount;
        OpenTypeFontDataCache.Shared.Clear();

        await Assert.That(face.GlyphCount).IsEqualTo(count);
        await Assert.That(new GlyphTypeface(uri).GlyphCount).IsEqualTo(count);
    }

    /// <summary>A font that is larger than the budget of a source is refused whether or not it was cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheByteBudgetAppliesToCachedFonts()
    {
        using var directory = new TemporaryDirectory();
        var uri = directory.Write(FontFileName, ControlledTrueTypeFont.Create(curve: Identity()));
        _ = new OpenTypeFontSource(uri, Array.MaxLength).Load();

        await Assert.That(() => new OpenTypeFontSource(uri, TinyBudget).Load()).ThrowsExactly<InvalidDataException>();
        await Assert.That(new OpenTypeFontSource(uri, Array.MaxLength).Load().Metrics.GlyphCount).IsGreaterThan(0);
    }

    /// <summary>Threads that load one font at once all get a working typeface and share one parsed copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentLoadsShareOneCopy()
    {
        using var directory = new TemporaryDirectory();
        var uri = directory.Write(FontFileName, ControlledTrueTypeFont.Create(curve: Identity()));
        var results = new ConcurrentBag<OpenTypeFontData>();
        var errors = new ConcurrentBag<Exception>();
        var start = new Barrier(Threads);
        var tasks = new Task[Threads];
        for (var index = 0; index < Threads; index++)
        {
            tasks[index] = Task.Run(() =>
            {
                try
                {
                    start.SignalAndWait();
                    results.Add(new OpenTypeFontSource(uri, Array.MaxLength).Load());
                }
                catch (Exception exception)
                {
                    errors.Add(exception);
                }
            });
        }

        await Task.WhenAll(tasks);
        var winner = new OpenTypeFontSource(uri, Array.MaxLength).Load();

        await Assert.That(errors.Count).IsEqualTo(0);
        await Assert.That(results.Count).IsEqualTo(Threads);
        var shared = 0;
        foreach (var result in results)
        {
            shared += ReferenceEquals(result, winner) ? 1 : 0;
        }

        // Threads that raced on the first load may each have parsed a copy before one was published; every later load shares it.
        await Assert.That(shared).IsGreaterThan(0);
    }

    /// <summary>The cache keeps no more than its entry bound, drops the least recently used face first and refuses data above its byte bound.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheCacheIsBounded()
    {
        using var directory = new TemporaryDirectory();
        var cache = new OpenTypeFontDataCache(maximumEntries: SmallCacheEntries, maximumBytes: PaddedFontBytes * (long)SmallCacheEntries);
        var a = Face(directory, "a.ttf", FirstSlot);
        var b = Face(directory, "b.ttf", SecondSlot);
        var c = Face(directory, "c.ttf", ThirdSlot);
        var stamp = new FontFileStamp(1, 1);

        _ = cache.Add("a", 0, stamp, a);
        _ = cache.Add("b", 0, stamp, b);
        await Assert.That(cache.TryGet("a", 0, stamp, out _)).IsTrue();
        _ = cache.Add("c", 0, stamp, c);

        await Assert.That(cache.Count).IsEqualTo(SmallCacheEntries);
        await Assert.That(cache.TryGet("b", 0, stamp, out _)).IsFalse();
        await Assert.That(cache.TryGet("a", 0, stamp, out var keptA)).IsTrue();
        await Assert.That(ReferenceEquals(keptA, a)).IsTrue();
        await Assert.That(cache.RetainedBytes).IsEqualTo(a.ByteCount + c.ByteCount);

        var tooLarge = new OpenTypeFontDataCache(maximumEntries: LargeCacheEntries, maximumBytes: TinyBudget);
        await Assert.That(ReferenceEquals(tooLarge.Add("a", 0, stamp, a), a)).IsTrue();
        await Assert.That(tooLarge.Count).IsEqualTo(0);
    }

    /// <summary>An entry is valid only for the stamp it was published with; another stamp drops it, and a racing publication keeps the first copy.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnEntryFollowsItsStamp()
    {
        using var directory = new TemporaryDirectory();
        var cache = new OpenTypeFontDataCache(maximumEntries: LargeCacheEntries, maximumBytes: PaddedFontBytes * (long)LargeCacheEntries);
        var first = Face(directory, "a.ttf", 0);
        var other = Face(directory, "b.ttf", 1);
        var stamp = new FontFileStamp(1, first.ByteCount);
        var newer = new FontFileStamp(NewerWriteTicks, first.ByteCount);

        await Assert.That(ReferenceEquals(cache.Add("a", 0, stamp, first), first)).IsTrue();
        await Assert.That(ReferenceEquals(cache.Add("a", 0, stamp, other), first)).IsTrue();
        await Assert.That(cache.TryGet("a", 0, newer, out _)).IsFalse();
        await Assert.That(cache.Count).IsEqualTo(0);
        await Assert.That(cache.RetainedBytes).IsEqualTo(0);
        await Assert.That(cache.TryGet("a", 0, stamp, out _)).IsFalse();
    }

    /// <summary>Gives each font a distinct identity so that no two fixtures are equal.</summary>
    /// <returns>The curve description.</returns>
    private static ControlledTrueTypeFont.CurveFixture Identity() => new(Guid.NewGuid().ToString("N"), null, null);

    /// <summary>Appends zero bytes to a font, which the table directory does not reach.</summary>
    /// <param name="font">The font bytes.</param>
    /// <param name="length">The length of the result.</param>
    /// <returns>The padded bytes.</returns>
    private static byte[] Padded(byte[] font, int length = PaddedFontBytes)
    {
        var bytes = new byte[length];
        font.CopyTo(bytes, 0);
        return bytes;
    }

    /// <summary>Loads the parsed data of a new font file.</summary>
    /// <param name="directory">The directory of the file.</param>
    /// <param name="name">The file name.</param>
    /// <param name="units">A number that makes the font distinct.</param>
    /// <returns>The data.</returns>
    private static OpenTypeFontData Face(TemporaryDirectory directory, string name, int units)
    {
        var uri = directory.Write(name, Padded(ControlledTrueTypeFont.Create(unitsPerEm: FirstUnitsPerEm + units, curve: Identity())));
        return new OpenTypeFontSource(uri, Array.MaxLength).Load();
    }

    /// <summary>A directory that is removed with its files at the end of a test.</summary>
    private sealed class TemporaryDirectory : IDisposable
    {
        /// <summary>The hours before now at which the files were written, so that they count as settled.</summary>
        private const int SettledHours = 1;

        /// <summary>The directory path.</summary>
        private readonly string _path = Path.Combine(Path.GetTempPath(), $"rpf-shared-font-{Guid.NewGuid():N}");

        /// <summary>Initializes a new instance of the <see cref="TemporaryDirectory"/> class.</summary>
        internal TemporaryDirectory() => _ = Directory.CreateDirectory(_path);

        /// <inheritdoc />
        public void Dispose() => Directory.Delete(_path, recursive: true);

        /// <summary>Gets the path of a file of the directory.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The full path.</returns>
        internal string PathOf(string name) => Path.Combine(_path, name);

        /// <summary>Writes a file.</summary>
        /// <param name="name">The file name.</param>
        /// <param name="bytes">The content.</param>
        /// <returns>The file URI.</returns>
        internal Uri Write(string name, byte[] bytes)
        {
            var path = PathOf(name);
            File.WriteAllBytes(path, bytes);
            File.SetLastWriteTimeUtc(path, TimeProvider.System.GetUtcNow().UtcDateTime.AddHours(-SettledHours));
            return new(path);
        }
    }
}
