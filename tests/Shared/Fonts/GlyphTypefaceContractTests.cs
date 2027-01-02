// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks native GlyphTypeface lifecycle and immutable map behavior against independent fonts.</summary>
public sealed class GlyphTypefaceContractTests
{
    /// <summary>The unsupported style flag used to observe validation timing.</summary>
    private const int InvalidStyle = 4;

    /// <summary>The constructor URI parameter name.</summary>
    private const string SourceParameter = "typefaceSource";

    /// <summary>The independently created font filename.</summary>
    private const string FontFileName = "fixture.ttf";

    /// <summary>The mapped capital A scalar.</summary>
    private const int CapitalA = 65;

    /// <summary>The complete count of nonzero mappings.</summary>
    private const int MappedCharacterCount = 6;

    /// <summary>The ordinary normalized fixture advance.</summary>
    private const double NormalizedAdvance = 0.6;

    /// <summary>Every selected public getter requires completed initialization.</summary>
    /// <param name="property">The selected getter.</param>
    /// <param name="begin">Whether initialization has begun.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FontUri", false)]
    [Arguments("StyleSimulations", false)]
    [Arguments("GlyphCount", false)]
    [Arguments("CharacterToGlyphMap", false)]
    [Arguments("AdvanceWidths", false)]
    [Arguments("LeftSideBearings", false)]
    [Arguments("FontUri", true)]
    [Arguments("GlyphCount", true)]
    [Arguments("AdvanceWidths", true)]
    public async Task GettersRequireCompletedInitialization(string property, bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => Read(face, property)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Lifecycle state is checked before setter argument validation.</summary>
    /// <param name="operation">The selected operation outside initialization.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FontUri")]
    [Arguments("StyleSimulations")]
    [Arguments("EndInit")]
    public async Task OperationsRequireInitialization(string operation)
    {
        var face = new GlyphTypeface();
        var error = await Assert.That(() => SetOutsideInitialization(face, operation)).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The object is not being initialized.");
    }

    /// <summary>A failed missing-URI or invalid-style EndInit leaves initialization open for repair.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedInitializationCanBeCorrectedAndRetried()
    {
        var fixture = new FontFixture();
        var face = new GlyphTypeface();
        var initialization = (ISupportInitialize)face;
        initialization.BeginInit();
        var missing = await Assert.That(initialization.EndInit).ThrowsExactly<ArgumentNullException>();
        await Assert.That(missing!.ParamName).IsEqualTo(SourceParameter);
        face.FontUri = fixture.Uri;
        face.StyleSimulations = (StyleSimulations)InvalidStyle;
        var style = await Assert.That(initialization.EndInit).ThrowsExactly<InvalidEnumArgumentException>();
        await Assert.That(style!.ParamName).IsEqualTo("styleSimulations");
        face.StyleSimulations = StyleSimulations.None;
        initialization.EndInit();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(ReferenceEquals(face.FontUri, fixture.Uri)).IsTrue();
        var begin = await Assert.That(initialization.BeginInit).ThrowsExactly<InvalidOperationException>();
        await Assert.That(begin!.Message).IsEqualTo("The object is already initialized and cannot be initialized again.");
        var end = await Assert.That(initialization.EndInit).ThrowsExactly<InvalidOperationException>();
        await Assert.That(end!.Message).IsEqualTo("The object is not being initialized.");
    }

    /// <summary>Nested initialization and URI validation preserve native exception details.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializingStateValidatesUriAndRejectsNestedBegin()
    {
        var face = new GlyphTypeface();
        var initialization = (ISupportInitialize)face;
        initialization.BeginInit();
        var nested = await Assert.That(initialization.BeginInit).ThrowsExactly<InvalidOperationException>();
        await Assert.That(nested!.Message).IsEqualTo("The object is already being initialized.");
        var missing = await Assert.That(() => face.FontUri = null!).ThrowsExactly<ArgumentNullException>();
        await Assert.That(missing!.ParamName).IsEqualTo("value");
        var relative = await Assert.That(() => face.FontUri = new(FontFileName, UriKind.Relative)).ThrowsExactly<ArgumentException>();
        await Assert.That(relative!.ParamName).IsEqualTo("value");
    }

    /// <summary>Direct constructors use the source parameter name for URI validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsValidateUriBeforeStyles()
    {
        var missing = await Assert.That(static () => new GlyphTypeface(null!, (StyleSimulations)InvalidStyle)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(missing!.ParamName).IsEqualTo(SourceParameter);
        var relative = await Assert.That(static () => new GlyphTypeface(new Uri(FontFileName, UriKind.Relative), (StyleSimulations)InvalidStyle)).ThrowsExactly<ArgumentException>();
        await Assert.That(relative!.ParamName).IsEqualTo(SourceParameter);
    }

    /// <summary>File-format failures do not terminate a caller's initialization transaction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedFontInitializationCanBeRetried()
    {
        var malformed = new FontFixture(new byte[8]);
        var valid = new FontFixture();
        var face = new GlyphTypeface();
        var initialization = (ISupportInitialize)face;
        initialization.BeginInit();
        face.FontUri = malformed.Uri;
        await Assert.That(initialization.EndInit).ThrowsExactly<FileFormatException>();
        face.FontUri = valid.Uri;
        initialization.EndInit();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
    }

    /// <summary>The original URI is retained and equivalent font sources compare equal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityUsesSourceUriAndStyle()
    {
        var fixture = new FontFixture();
        var first = new GlyphTypeface(fixture.Uri);
        var second = new GlyphTypeface(fixture.Uri);
        var fragment = new GlyphTypeface(new Uri($"{fixture.Uri}#0"));
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
        await Assert.That(first.Equals(fragment)).IsTrue();
        await Assert.That(ReferenceEquals(first.FontUri, fixture.Uri)).IsTrue();
    }

    /// <summary>Character maps retain identity and omit missing-glyph mappings.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CharacterMapIsStableAndIncludesOnlyNonzeroMappings()
    {
        var face = new GlyphTypeface(new FontFixture().Uri);
        var map = face.CharacterToGlyphMap;
        await Assert.That(ReferenceEquals(map, face.CharacterToGlyphMap)).IsTrue();
        await Assert.That(map.Count).IsEqualTo(MappedCharacterCount);
        await Assert.That(string.Join(',', map.Keys)).IsEqualTo("32,65,66,67,68,69");
        await Assert.That(map[CapitalA]).IsEqualTo((ushort)1);
        await Assert.That(map.IsReadOnly).IsTrue();
        await Assert.That(map.Contains(new(CapitalA, ushort.MaxValue))).IsTrue();
        await Assert.That(() => map.Add(CapitalA, 1)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map[CapitalA] = 1).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Remove(CapitalA)).ThrowsExactly<NotSupportedException>();
        await Assert.That(map.Clear).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Character lookups distinguish negative integers from absent Unicode values.</summary>
    /// <param name="scalar">The absent nonnegative scalar.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(0xD800)]
    [Arguments(0xFFFF)]
    [Arguments(0x10000)]
    [Arguments(0x110000)]
    [Arguments(int.MaxValue)]
    public async Task AbsentCharactersReturnFalseAndThrowOnIndexing(int scalar)
    {
        var map = new GlyphTypeface(new FontFixture().Uri).CharacterToGlyphMap;
        await Assert.That(map.ContainsKey(scalar)).IsFalse();
        await Assert.That(map.TryGetValue(scalar, out var glyph)).IsFalse();
        await Assert.That(glyph).IsEqualTo((ushort)0);
        await Assert.That(() => map[scalar]).ThrowsExactly<KeyNotFoundException>();
        await Assert.That(() => map.ContainsKey(-1)).ThrowsExactly<OverflowException>();
        await Assert.That(() => map.TryGetValue(-1, out _)).ThrowsExactly<OverflowException>();
        await Assert.That(() => map[-1]).ThrowsExactly<OverflowException>();
    }

    /// <summary>Metric maps are fresh readonly views and use glyph-index validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricMapHasSequentialKeysAndNativeLookupSemantics()
    {
        var face = new GlyphTypeface(new FontFixture().Uri);
        var map = face.AdvanceWidths;
        await Assert.That(ReferenceEquals(map, face.AdvanceWidths)).IsFalse();
        await Assert.That(map.Count).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(string.Join(',', map.Keys)).IsEqualTo("0,1,2,3,4,5,6");
        await Assert.That(map.IsReadOnly).IsTrue();
        await Assert.That(map.Contains(new(1, -1))).IsTrue();
        await Assert.That(map.ContainsKey(ControlledTrueTypeFont.GlyphCount)).IsFalse();
        await Assert.That(map.TryGetValue(ControlledTrueTypeFont.GlyphCount, out var value)).IsFalse();
        await Assert.That(value).IsEqualTo(0D);
        var error = await Assert.That(() => map[ControlledTrueTypeFont.GlyphCount]).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
        await Assert.That(() => map.Add(0, 1)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map[0] = 1).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Remove(0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(map.Clear).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Advance and horizontal bearings are expressed in em units.</summary>
    /// <param name="units">The independently encoded units per em.</param>
    /// <param name="bearing">The independently encoded left bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, -70)]
    [Arguments(1000, 120)]
    [Arguments(2048, 70)]
    [Arguments(16_384, -70)]
    public async Task HorizontalMetricsUseDesignUnitNormalization(int units, int bearing)
    {
        var face = new GlyphTypeface(new FontFixture(ControlledTrueTypeFont.Create(unitsPerEm: units, bearing: bearing)).Uri);
        const double advance = 600;
        const double emptyAdvance = 300;
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(advance / units);
        await Assert.That(face.LeftSideBearings[1]).IsEqualTo((double)bearing / units);
        await Assert.That(face.AdvanceWidths[5]).IsEqualTo(emptyAdvance / units);
        await Assert.That(face.LeftSideBearings[5]).IsEqualTo(0D);
    }

    /// <summary>Each font stream is independent, seekable, readonly and contains the complete source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontStreamsHaveIndependentLifetimeAndCompleteBytes()
    {
        var fixture = new FontFixture();
        var face = new GlyphTypeface(fixture.Uri);
        await using var first = face.GetFontStream();
        await using var second = face.GetFontStream();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first.CanRead).IsTrue();
        await Assert.That(first.CanSeek).IsTrue();
        await Assert.That(first.CanWrite).IsFalse();
        await Assert.That(first.Position).IsEqualTo(0L);
        await Assert.That(first.Length).IsEqualTo((long)fixture.Bytes.Length);
        var bytes = new byte[fixture.Bytes.Length];
        await first.ReadExactlyAsync(bytes);
        await Assert.That(bytes.SequenceEqual(fixture.Bytes)).IsTrue();
        await Assert.That(second.Position).IsEqualTo(0L);
        await Assert.That(() => second.WriteByte(1)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => second.Seek(-1, SeekOrigin.Begin)).ThrowsExactly<IOException>();
        await Assert.That(second.Seek(second.Length + 1, SeekOrigin.Begin)).IsEqualTo(second.Length + 1);
        await Assert.That(second.ReadByte()).IsEqualTo(-1);
        await first.DisposeAsync();
        await using var third = face.GetFontStream();
        await Assert.That(third.Length).IsEqualTo(second.Length);
    }

    /// <summary>Font streams reopen the current URI after the original source is moved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FontStreamReopensSourceAfterAtomicReplacement()
    {
        var fixture = new FontFixture();
        var face = new GlyphTypeface(fixture.Uri);

        // Native WPF can reopen the original file lazily to read glyph metrics.
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(NormalizedAdvance);

        var replacement = new FontFixture(new byte[8]);
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, FontFileName);
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        File.Move(replacement.Uri.LocalPath, fixture.Uri.LocalPath);
        await using var stream = face.GetFontStream();
        await Assert.That(stream.Length).IsEqualTo((long)replacement.Bytes.Length);
        var bytes = new byte[replacement.Bytes.Length];
        await stream.ReadExactlyAsync(bytes);
        await Assert.That(bytes.SequenceEqual(replacement.Bytes)).IsTrue();
    }

    /// <summary>Read-only metric collections preserve their unusual copy bounds checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricCopyValidatesArrayIndexAndCopiesSequentialEntries()
    {
        var map = new GlyphTypeface(new FontFixture().Uri).AdvanceWidths;
        var missing = await Assert.That(() => map.CopyTo(null!, 0)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(missing!.ParamName).IsEqualTo("array");
        var small = await Assert.That(() => map.CopyTo(new KeyValuePair<ushort, double>[1], 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(small!.ParamName).IsEqualTo("arrayIndex");
        var copied = new KeyValuePair<ushort, double>[ControlledTrueTypeFont.GlyphCount];
        map.CopyTo(copied, 0);
        await Assert.That(copied[1]).IsEqualTo(new(1, NormalizedAdvance));
        await Assert.That(() => map.CopyTo(copied, copied.Length)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>The independently rebuilt composite fixture retains its glyph and character identities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompositeFixtureRetainsCharacterAndGlyphIdentities()
    {
        var bytes = ControlledTrueTypeFont.CreateComposite(new(new Dictionary<int, ControlledTrueTypeFont.CompositeGlyph>()));
        var face = new GlyphTypeface(new FontFixture(bytes).Uri);
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.CharacterToGlyphMap[CapitalA]).IsEqualTo((ushort)1);
    }

    /// <summary>Reads a selected public getter without reflection.</summary>
    /// <param name="face">The uninitialized face.</param>
    /// <param name="property">The selected property.</param>
    /// <returns>The property's value.</returns>
    private static object Read(GlyphTypeface face, string property) => property switch
    {
        "FontUri" => face.FontUri,
        "StyleSimulations" => face.StyleSimulations,
        "GlyphCount" => face.GlyphCount,
        "CharacterToGlyphMap" => face.CharacterToGlyphMap,
        "AdvanceWidths" => face.AdvanceWidths,
        "LeftSideBearings" => face.LeftSideBearings,
        _ => throw new ArgumentException("Unknown getter.", nameof(property)),
    };

    /// <summary>Invokes an operation outside its required initialization state.</summary>
    /// <param name="face">The uninitialized face.</param>
    /// <param name="operation">The selected operation.</param>
    private static void SetOutsideInitialization(GlyphTypeface face, string operation)
    {
        if (operation == "FontUri")
        {
            face.FontUri = null!;
        }
        else if (operation == "StyleSimulations")
        {
            face.StyleSimulations = (StyleSimulations)InvalidStyle;
        }
        else
        {
            ((ISupportInitialize)face).EndInit();
        }
    }

    /// <summary>Keeps an independently generated complete font alive through native font-cache access.</summary>
    internal sealed class FontFixture
    {
        /// <summary>Initializes a new instance of the <see cref="FontFixture"/> class.</summary>
        /// <param name="bytes">Optional malformed or controlled source bytes.</param>
        internal FontFixture(byte[]? bytes = null)
        {
            Bytes = bytes ?? ControlledTrueTypeFont.Create(curve: new(Guid.NewGuid().ToString("N"), null, null));
            var directory = Path.Combine(Path.GetTempPath(), $"rpf-glyph-contract-{Guid.NewGuid():N}");
            _ = Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, FontFileName);
            File.WriteAllBytes(path, Bytes);
            FixtureFileLifetime.CreatedPaths.Add(path);
            Uri = new(path);
        }

        /// <summary>Gets the complete independent font source.</summary>
        internal byte[] Bytes { get; }

        /// <summary>Gets the absolute file URI.</summary>
        internal Uri Uri { get; }
    }
}
