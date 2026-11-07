// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks face classification against native WPF 10.0.13 observations.</summary>
public sealed class GlyphTypefaceFaceTraitsContractTests
{
    /// <summary>Weight bounds and legacy one-digit weights follow native normalization.</summary>
    /// <param name="raw">The raw weight word.</param>
    /// <param name="expected">The recorded native weight.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 1)]
    [Arguments(1, 100)]
    [Arguments(2, 200)]
    [Arguments(3, 300)]
    [Arguments(4, 400)]
    [Arguments(5, 500)]
    [Arguments(6, 600)]
    [Arguments(7, 700)]
    [Arguments(8, 800)]
    [Arguments(9, 900)]
    [Arguments(10, 10)]
    [Arguments(99, 99)]
    [Arguments(100, 100)]
    [Arguments(400, 400)]
    [Arguments(499, 499)]
    [Arguments(500, 500)]
    [Arguments(501, 501)]
    [Arguments(999, 999)]
    [Arguments(1000, 999)]
    [Arguments(65_535, 999)]
    public Task WeightNormalizationMatchesNative(int raw, int expected) =>
        Check(ControlledTrueTypeFont.CreateFaceTraits(weight: raw), expected, 0x05, FontStyles.Normal);

    /// <summary>Bold selection promotes normalized weights through medium only.</summary>
    /// <param name="raw">The raw weight word.</param>
    /// <param name="expected">The recorded native weight.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 700)]
    [Arguments(1, 700)]
    [Arguments(5, 700)]
    [Arguments(6, 600)]
    [Arguments(9, 900)]
    [Arguments(10, 700)]
    [Arguments(499, 700)]
    [Arguments(500, 700)]
    [Arguments(501, 501)]
    [Arguments(700, 700)]
    [Arguments(1000, 999)]
    [Arguments(65_535, 999)]
    public Task BoldThresholdMatchesNative(int raw, int expected) =>
        Check(ControlledTrueTypeFont.CreateFaceTraits(weight: raw, selection: 0x60), expected, 0x05, FontStyles.Normal);

    /// <summary>Width zero defaults to normal and oversized widths clamp.</summary>
    /// <param name="raw">The raw width.</param>
    /// <param name="expected">The recorded native stretch.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 5)]
    [Arguments(1, 1)]
    [Arguments(2, 2)]
    [Arguments(3, 3)]
    [Arguments(4, 4)]
    [Arguments(5, 5)]
    [Arguments(6, 6)]
    [Arguments(7, 7)]
    [Arguments(8, 8)]
    [Arguments(9, 9)]
    [Arguments(10, 9)]
    [Arguments(65_535, 9)]
    public Task StretchNormalizationMatchesNative(int raw, int expected) =>
        Check(ControlledTrueTypeFont.CreateFaceTraits(width: raw), 0x190, expected, FontStyles.Normal);

    /// <summary>Oblique requires version four; regular does not override italic or oblique.</summary>
    /// <param name="version">The OS/2 version.</param>
    /// <param name="selection">The selection flags.</param>
    /// <param name="style">Zero normal, one italic, two oblique.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0, 512, 0)]
    [Arguments(3, 512, 0)]
    [Arguments(3, 513, 1)]
    [Arguments(4, 512, 2)]
    [Arguments(5, 512, 2)]
    [Arguments(65_535, 512, 2)]
    [Arguments(4, 513, 2)]
    [Arguments(4, 577, 2)]
    [Arguments(4, 65, 1)]
    [Arguments(4, 64, 0)]
    [Arguments(4, 0, 0)]
    [Arguments(0, 1, 1)]
    public Task SelectionAndVersionDetermineStyle(int version, int selection, int style) =>
        Check(
            ControlledTrueTypeFont.CreateFaceTraits(selection: selection, macStyle: 0x03, angle: -0xC0000, version: version),
            0x190,
            0x05,
            style switch { 0 => FontStyles.Normal, 1 => FontStyles.Italic, _ => FontStyles.Oblique });

    /// <summary>Only complete OS/2 classification data overrides the independent header flags.</summary>
    /// <param name="length">The OS/2 size; minus one removes it.</param>
    /// <param name="mac">The header style flags.</param>
    /// <param name="weight">The observed weight.</param>
    /// <param name="italic">Whether native reports italic.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(-1, 0, 400, false)]
    [Arguments(-1, 1, 700, false)]
    [Arguments(-1, 2, 400, true)]
    [Arguments(-1, 3, 700, true)]
    [Arguments(77, 0, 400, false)]
    [Arguments(77, 3, 700, true)]
    [Arguments(78, 0, 600, true)]
    [Arguments(78, 3, 600, true)]
    public Task HeaderFallbackRequiresMissingOrShortOs2(int length, int mac, int weight, bool italic) =>
        Check(
            ControlledTrueTypeFont.CreateFaceTraits(weight: 0x258, width: length == 0x4E ? 0x03 : 0x09, selection: 0x01, macStyle: mac, angle: -0xC0000, length: length < 0 ? null : length),
            weight,
            length == 0x4E ? 0x03 : 0x05,
            italic ? FontStyles.Italic : FontStyles.Normal);

    /// <summary>All classification getters require completed initialization.</summary>
    /// <param name="begin">Whether BeginInit has run.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TraitsRequireInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        _ = await Assert.That(() => face.Style).ThrowsExactly<InvalidOperationException>();
        _ = await Assert.That(() => face.Weight).ThrowsExactly<InvalidOperationException>();
        _ = await Assert.That(() => face.Stretch).ThrowsExactly<InvalidOperationException>();
    }

    /// <summary>Initialized traits survive moving and replacing the backing font.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task TraitsRetainInitializedSnapshot()
    {
        var path = WriteFont(ControlledTrueTypeFont.CreateFaceTraits(weight: 0x258, width: 0x03, selection: 0x200));
        var face = new GlyphTypeface(new Uri(path));
        var movedDirectory = Path.Combine(Path.GetTempPath(), $"rpf-face-traits-snapshot-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(movedDirectory);
        var moved = Path.Combine(movedDirectory, "original.ttf");
        File.Move(path, moved);
        FixtureFileLifetime.CreatedPaths.Add(moved);
        await File.WriteAllBytesAsync(path, ControlledTrueTypeFont.CreateFaceTraits());
        await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(0x258);
        await Assert.That(face.Stretch.ToOpenTypeStretch()).IsEqualTo(0x03);
        await Assert.That(face.Style).IsEqualTo(FontStyles.Oblique);
    }

    /// <summary>Checks the three independent native classification observations.</summary>
    /// <param name="font">The fixture bytes.</param>
    /// <param name="weight">The observed weight.</param>
    /// <param name="stretch">The observed stretch.</param>
    /// <param name="style">The observed style.</param>
    /// <returns>The assertions.</returns>
    private static async Task Check(byte[] font, int weight, int stretch, FontStyle style)
    {
        var face = new GlyphTypeface(new Uri(WriteFont(font)));
        await Assert.That(face.Weight.ToOpenTypeWeight()).IsEqualTo(weight);
        await Assert.That(face.Stretch.ToOpenTypeStretch()).IsEqualTo(stretch);
        await Assert.That(face.Style).IsEqualTo(style);
    }

    /// <summary>Writes a unique source to avoid native directory cache collisions.</summary>
    /// <param name="font">The complete font.</param>
    /// <returns>The absolute path.</returns>
    private static string WriteFont(byte[] font)
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-face-traits-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "traits.ttf");
        File.WriteAllBytes(path, font);
        FixtureFileLifetime.CreatedPaths.Add(path);
        return path;
    }
}
