// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;
using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks installed fallback against a private Fontconfig configuration.</summary>
public sealed partial class LinuxFontConfigFallbackTests
{
    /// <summary>Private-use base scalar absent from normal text fonts.</summary>
    private const int BaseScalar = 0xF0042;

    /// <summary>Combining acute accent used to require coverage from one face.</summary>
    private const int Accent = 0x0301;

    /// <summary>A request that requires matching another family for glyph coverage.</summary>
    private const string MissingFamily = "Missing requested family";

    /// <summary>The native Fontconfig library.</summary>
    private const string FontConfigLibrary = "libfontconfig.so.1";

    /// <summary>Rejects partial faces and selects the requested weight among complete faces.</summary>
    /// <param name="bold">Whether to request the bold physical face.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TryLoadFallbackSelectsRequestedWeightWithCompleteCoverage(bool bold)
    {
        using var config = OpenConfig();
        var directory = Directory.CreateTempSubdirectory("rpf-fallback-fonts-");
        try
        {
            await CheckMatching(config, directory.FullName, bold);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Verifies repeated requests survive hundreds of distinct graphemes without another native lookup.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveReusesMatchesAfterFontconfigLosesCoverage()
    {
        const int distinctGraphemes = 160;
        using var config = OpenConfig();
        var directory = Directory.CreateTempSubdirectory("rpf-warm-fallback-");
        try
        {
            var mappings = new (int Code, int Glyph)[distinctGraphemes];
            for (var offset = 0; offset < mappings.Length; offset++)
            {
                mappings[offset] = (BaseScalar + offset, 1);
            }

            await Assert.That(config.Add(WriteFont(directory.FullName, "Warm", false, mappings))).IsTrue();
            var cache = new SkiaFontProvider.LinuxFallbackCache();
            var request = new Typeface(MissingFamily);
            var first = await Assert.That(config.ResolveCached(cache, request, char.ConvertFromUtf32(BaseScalar))).IsNotNull();
            for (var offset = 1; offset < distinctGraphemes; offset++)
            {
                var match = config.ResolveCached(cache, request, char.ConvertFromUtf32(BaseScalar + offset));
                await Assert.That(ReferenceEquals(match?.Face, first.Face)).IsTrue();
            }

            config.Clear();
            await Assert.That(config.Resolve(request, char.ConvertFromUtf32(BaseScalar), [], out _)).IsNull();
            for (var offset = 0; offset < distinctGraphemes; offset++)
            {
                var match = config.ResolveCached(cache, request, char.ConvertFromUtf32(BaseScalar + offset));
                await Assert.That(ReferenceEquals(match?.Face, first.Face)).IsTrue();
            }

            await Assert.That(cache.FaceCount).IsEqualTo(1);
            await Assert.That(cache.MatchCount).IsEqualTo(distinctGraphemes);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Bounds cached misses, evicts the oldest, and does not retain oversized keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveBoundsMissesAndBypassesOversizedKeys()
    {
        const int oversizedLength = 130;
        using var config = OpenConfig();
        var directory = Directory.CreateTempSubdirectory("rpf-missing-fallback-");
        try
        {
            var cache = new SkiaFontProvider.LinuxFallbackCache();
            var request = new Typeface(MissingFamily);
            var first = char.ConvertFromUtf32(BaseScalar);
            var second = char.ConvertFromUtf32(BaseScalar + 1);
            for (var offset = 0; offset <= SkiaFontProvider.LinuxFallbackCache.MatchCapacity; offset++)
            {
                await Assert.That(config.ResolveCached(cache, request, char.ConvertFromUtf32(BaseScalar + offset))).IsNull();
            }

            await Assert.That(cache.MatchCount).IsEqualTo(SkiaFontProvider.LinuxFallbackCache.MatchCapacity);
            var mappings = new[] { (BaseScalar, 1), (BaseScalar + 1, 1) };
            await Assert.That(config.Add(WriteFont(directory.FullName, "Miss", false, mappings))).IsTrue();
            await Assert.That(config.ResolveCached(cache, request, second)).IsNull();
            await Assert.That(config.ResolveCached(cache, request, first)).IsNotNull();
            await Assert.That(cache.MatchCount).IsEqualTo(SkiaFontProvider.LinuxFallbackCache.MatchCapacity);

            var oversizedText = first + new string('\u0301', oversizedLength);
            var oversizedFamily = new Typeface(new string('X', oversizedLength));
            _ = config.ResolveCached(cache, request, oversizedText);
            _ = config.ResolveCached(cache, oversizedFamily, first);
            await Assert.That(cache.MatchCount).IsEqualTo(SkiaFontProvider.LinuxFallbackCache.MatchCapacity);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Checks that eviction bounds retained faces and leaves a previously returned face usable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResolveEvictsOldPhysicalFacesWithoutDisposingConsumers()
    {
        using var config = OpenConfig();
        var directory = Directory.CreateTempSubdirectory("rpf-evict-fallback-");
        try
        {
            await CheckPhysicalEviction(config, directory.FullName);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    /// <summary>Fills the cache with independently identifiable generated fonts.</summary>
    /// <param name="config">The private configuration.</param>
    /// <param name="directory">The private font directory.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task CheckPhysicalEviction(TestFontConfig config, string directory)
    {
        const int count = SkiaFontProvider.LinuxFallbackCache.FaceCapacity;
        for (var offset = 0; offset <= count; offset++)
        {
            await Assert.That(config.Add(WriteFont(directory, $"Evict{offset}", false, (BaseScalar + offset, 1)))).IsTrue();
        }

        var cache = new SkiaFontProvider.LinuxFallbackCache();
        var request = new Typeface(MissingFamily);
        var grapheme = char.ConvertFromUtf32(BaseScalar);
        var first = await Assert.That(config.ResolveCached(cache, request, grapheme)).IsNotNull();
        for (var offset = 1; offset <= count; offset++)
        {
            await Assert.That(config.ResolveCached(cache, request, char.ConvertFromUtf32(BaseScalar + offset))).IsNotNull();
        }

        await Assert.That(cache.FaceCount).IsEqualTo(count);
        await Assert.That(cache.MatchCount).IsEqualTo(1);
        await Assert.That(first.CanCacheShape).IsFalse();
        await Assert.That(SkiaFontProvider.HasCoverage(first.Face, grapheme)).IsTrue();

        var reloaded = await Assert.That(config.ResolveCached(cache, request, grapheme)).IsNotNull();
        await Assert.That(ReferenceEquals(first.Face, reloaded.Face)).IsFalse();
        await Assert.That(cache.FaceCount).IsEqualTo(count);
    }

    /// <summary>Exercises incomplete and complete coverage in the private configuration.</summary>
    /// <param name="config">The private configuration.</param>
    /// <param name="directory">The private font directory.</param>
    /// <param name="bold">Whether to request the bold physical face.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task CheckMatching(TestFontConfig config, string directory, bool bold)
    {
        const int accentGlyph = 2;
        await Assert.That(config.Add(WriteFont(directory, "BaseOnly", false, (BaseScalar, 1)))).IsTrue();
        await Assert.That(config.Add(WriteFont(directory, "AccentOnly", false, (Accent, accentGlyph)))).IsTrue();
        var regular = WriteFont(directory, "Complete", false, (Accent, accentGlyph), (BaseScalar, 1));
        var heavy = WriteFont(directory, "Complete", true, (Accent, accentGlyph), (BaseScalar, 1));
        var request = new Typeface(new(MissingFamily), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        var grapheme = char.ConvertFromUtf32(BaseScalar) + (char)Accent + '\uFE0F';
        Dictionary<(string Path, int Index), SKTypeface> retained = [];

        var incomplete = config.Resolve(request, grapheme, retained, out _);
        using var incompleteFace = incomplete?.Face;
        await Assert.That(incomplete).IsNull();

        await Assert.That(config.Add(regular)).IsTrue();
        await Assert.That(config.Add(heavy)).IsTrue();
        var resolved = config.Resolve(request, grapheme, retained, out var identity);
        using var ownedFace = resolved?.Face;
        await Assert.That(identity.Path).IsEqualTo(bold ? heavy : regular);
        await Assert.That(identity.Index).IsEqualTo(0);
        await Assert.That(ownedFace).IsNotNull();
        await Assert.That(SkiaFontProvider.HasCoverage(ownedFace!, grapheme)).IsTrue();

        retained.Add(identity, ownedFace!);
        var repeated = config.Resolve(request, grapheme, retained, out var repeatedIdentity);
        await Assert.That(repeatedIdentity).IsEqualTo(identity);
        await Assert.That(ReferenceEquals(repeated?.Face, ownedFace)).IsTrue();
    }

    /// <summary>Writes a generated font to a distinct path in the private fixture directory.</summary>
    /// <param name="directory">The private fixture directory.</param>
    /// <param name="identity">The family suffix.</param>
    /// <param name="bold">Whether the face reports bold weight.</param>
    /// <param name="mappings">The ordered Unicode and glyph pairs.</param>
    /// <returns>The path registered with Fontconfig.</returns>
    private static string WriteFont(string directory, string identity, bool bold, params (int Code, int Glyph)[] mappings)
    {
        var path = Path.Combine(directory, $"{identity}-{bold}.ttf");
        File.WriteAllBytes(path, ControlledTrueTypeFont.CreateFallbackFace(identity, bold, mappings));
        return path;
    }

    /// <summary>Creates a private Fontconfig configuration without changing process defaults.</summary>
    /// <returns>The owned configuration.</returns>
    private static TestFontConfig OpenConfig()
    {
        if (!OperatingSystem.IsLinux())
        {
            Skip.Test("Fontconfig fallback is Linux-specific.");
        }

        try
        {
            var value = NativeMethods.CreateConfig();
            if (value == 0)
            {
                throw new InvalidOperationException("Unable to create a private Fontconfig configuration.");
            }

            return new(value);
        }
        catch (DllNotFoundException)
        {
            Skip.Test("Fontconfig is unavailable.");
            throw;
        }
    }

    /// <summary>Provides private Fontconfig fixture bindings.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Creates a Fontconfig configuration without loading the system font directories.</summary>
        /// <returns>An owned configuration.</returns>
        [LibraryImport(FontConfigLibrary, EntryPoint = "FcConfigCreate")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial nint CreateConfig();

        /// <summary>Adds a file to the application fonts in the supplied configuration.</summary>
        /// <param name="config">The private configuration.</param>
        /// <param name="path">The absolute font file path.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport(FontConfigLibrary, EntryPoint = "FcConfigAppFontAddFile", StringMarshalling = StringMarshalling.Utf8)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int AddFont(nint config, string path);

        /// <summary>Removes the application-registered fonts from a private configuration.</summary>
        /// <param name="config">The private configuration.</param>
        [LibraryImport(FontConfigLibrary, EntryPoint = "FcConfigAppFontClear")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void ClearFonts(nint config);

        /// <summary>Releases the test configuration.</summary>
        /// <param name="config">The owned configuration.</param>
        [LibraryImport(FontConfigLibrary, EntryPoint = "FcConfigDestroy")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial void DestroyConfig(nint config);
    }

    /// <summary>Owns a private Fontconfig configuration and its registered font patterns.</summary>
    private sealed class TestFontConfig : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="TestFontConfig"/> class.</summary>
        /// <param name="config">The owned native configuration.</param>
        internal TestFontConfig(nint config)
            : base(true) => SetHandle(config);

        /// <summary>Registers a font file with the private configuration.</summary>
        /// <param name="path">The absolute font file path.</param>
        /// <returns>Whether Fontconfig successfully registered the file.</returns>
        internal bool Add(string path) => NativeMethods.AddFont(handle, path) != 0;

        /// <summary>Removes all application fonts from the private configuration.</summary>
        internal void Clear() => NativeMethods.ClearFonts(handle);

        /// <summary>Resolves a cluster through a caller-owned isolated provider cache.</summary>
        /// <param name="cache">The isolated provider cache.</param>
        /// <param name="request">The requested font and style.</param>
        /// <param name="grapheme">The complete grapheme.</param>
        /// <returns>A resolved face, or null if the fixture provides no complete coverage.</returns>
        internal SkiaResolvedFont? ResolveCached(SkiaFontProvider.LinuxFallbackCache cache, Typeface request, string grapheme) =>
            cache.Resolve(request, grapheme, handle);

        /// <summary>Resolves a cluster using this test's private Fontconfig configuration.</summary>
        /// <param name="request">The requested font and style.</param>
        /// <param name="grapheme">The complete grapheme.</param>
        /// <param name="retained">Previously retained faces keyed by physical identity.</param>
        /// <param name="identity">The chosen file and full index.</param>
        /// <returns>A resolved face, or null if the fixture provides no complete coverage.</returns>
        internal SkiaResolvedFont? Resolve(
            Typeface request,
            string grapheme,
            Dictionary<(string Path, int Index), SKTypeface> retained,
            out (string Path, int Index) identity) => LinuxFontConfig.TryLoadFallback(request, grapheme, retained, out identity, handle);

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            NativeMethods.DestroyConfig(handle);
            return true;
        }
    }
}
