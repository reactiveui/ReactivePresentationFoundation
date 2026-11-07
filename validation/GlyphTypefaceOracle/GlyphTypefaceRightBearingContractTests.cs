// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks trailing bearings against independent native WPF glyph-header observations.</summary>
public sealed class GlyphTypefaceRightBearingContractTests
{
    /// <summary>Header widths, including empty and malformed intervals, control the trailing bearing.</summary>
    /// <param name="variant">The independent fixture mutation.</param>
    /// <param name="expected">Expected design-unit bearings in glyph order.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, "600,80,149,374,374,300,150")]
    [Arguments(1, "600,380,149,374,374,300,150")]
    [Arguments(2, "600,-620,149,374,374,300,150")]
    [Arguments(3, "600,80,149,374,374,300,150")]
    [Arguments(4, "600,480,149,374,374,300,150")]
    [Arguments(5, "600,80,149,374,374,-100,150")]
    [Arguments(6, "600,80,149,374,374,300,-550")]
    [Arguments(7, "600,80,149,374,374,300,-550")]
    [Arguments(8, "600,80,149,374,374,300,550")]
    [Arguments(9, "600,80,149,-525,374,300,150")]
    [Arguments(10, "600,480,550,575,575,300,550")]
    [Arguments(11, "600,880,149,374,374,300,150")]
    [Arguments(12, "600,480,149,374,374,300,150")]
    [Arguments(20, "600,480,550,575,575,300,550")]
    [Arguments(21, "600,480,550,575,575,300,550")]
    [Arguments(22, "200,480,150,374,374,300,150")]
    [Arguments(23, "600,480,550,374,374,300,150")]
    [Arguments(24, "600,80,149,374,374,300,150")]
    [Arguments(25, "600,80,149,374,374,300,150")]
    [Arguments(26, "600,80,149,374,374,300,150")]
    [Arguments(27, "600,480,149,374,374,300,150")]
    [Arguments(28, "600,480,149,374,374,300,150")]
    [Arguments(29, "600,480,149,374,374,300,150")]
    [Arguments(30, "600,480,149,374,374,300,150")]
    [Arguments(31, "600,80,149,374,374,300,150")]
    [Arguments(32, "600,80,149,374,374,300,550")]
    [Arguments(33, "600,480,550,374,374,300,150")]
    [Arguments(34, "600,480,550,374,374,300,150")]
    public async Task GlyphHeadersDetermineRightBearings(int variant, string expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateRightBearing(variant));
        var values = expected.Split(',');
        for (ushort glyph = 0; glyph < values.Length; glyph++)
        {
            var units = int.Parse(values[glyph], System.Globalization.CultureInfo.InvariantCulture);
            await Assert.That(face.RightSideBearings[glyph]).IsEqualTo(units / (double)ControlledTrueTypeFont.UnitsPerEm);
        }
    }

    /// <summary>Trailing bearings normalize independently encoded design units.</summary>
    /// <param name="units">The font em scale.</param>
    /// <param name="bearing">The independently encoded leading bearing.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, -70)]
    [Arguments(1000, 120)]
    [Arguments(2048, 70)]
    [Arguments(16_384, -70)]
    public async Task RightBearingsUseDesignUnitNormalization(int units, int bearing)
    {
        const double advance = 600;
        const double width = 400;
        const double emptyAdvance = 300;
        var face = CreateFace(ControlledTrueTypeFont.Create(unitsPerEm: units, bearing: bearing));
        await Assert.That(face.RightSideBearings[1]).IsEqualTo((advance - bearing - width) / units);
        await Assert.That(face.RightSideBearings[5]).IsEqualTo(emptyAdvance / units);
    }

    /// <summary>Reading trailing bearings requires completed initialization.</summary>
    /// <param name="begin">Whether initialization has begun.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RightBearingsRequireCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => face.RightSideBearings).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>Trailing-bearing maps preserve native readonly indexing semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightBearingDictionaryUsesNativeLookupSemantics()
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateRightBearing(0));
        var map = face.RightSideBearings;
        await Assert.That(ReferenceEquals(map, face.RightSideBearings)).IsFalse();
        await Assert.That(map.Count).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(string.Join(',', map.Keys)).IsEqualTo("0,1,2,3,4,5,6");
        await Assert.That(map.IsReadOnly).IsTrue();
        await Assert.That(map.Contains(new(1, -1))).IsTrue();
        await Assert.That(map.ContainsKey(ushort.MaxValue)).IsFalse();
        await Assert.That(map.TryGetValue(ControlledTrueTypeFont.GlyphCount, out var value)).IsFalse();
        await Assert.That(value).IsEqualTo(0D);
        var error = await Assert.That(() => map[ControlledTrueTypeFont.GlyphCount]).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(error!.ParamName).IsEqualTo("glyphIndex");
        await Assert.That(() => map.Add(0, 1)).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map[0] = 1).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => map.Remove(0)).ThrowsExactly<NotSupportedException>();
        await Assert.That(map.Clear).ThrowsExactly<NotSupportedException>();
    }

    /// <summary>Metrics retain the initialized font after replacing its path, including concurrent views.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RightBearingsRetainInitializedFontAcrossReplacementAndConcurrentReads()
    {
        const double expectedBearing = 0.08;
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateRightBearing(0));
        var face = new GlyphTypeface(fixture.Uri);
        var original = face.RightSideBearings;
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-right-bearing-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, ControlledTrueTypeFont.CreateRightBearing(0x2));
        var reads = new Task<double>[0x20];
        for (var index = 0; index < reads.Length; index++)
        {
            reads[index] = Task.Run(() => face.RightSideBearings[1]);
        }

        foreach (var value in await Task.WhenAll(reads))
        {
            await Assert.That(value).IsEqualTo(expectedBearing);
        }

        await Assert.That(original[1]).IsEqualTo(expectedBearing);
    }

    /// <summary>Writes an independent font retained for the native font-cache lifetime.</summary>
    /// <param name="bytes">The checksum-correct font bytes.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
