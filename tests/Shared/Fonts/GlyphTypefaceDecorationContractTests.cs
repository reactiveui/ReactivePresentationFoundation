// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks decoration metrics observed on native WPF 10.0.13.</summary>
public sealed class GlyphTypefaceDecorationContractTests
{
    /// <summary>The controlled underline design position.</summary>
    private const double NativeUnderlineDesignPosition = -101;

    /// <summary>The controlled underline design thickness.</summary>
    private const double NativeUnderlineDesignThickness = 51;

    /// <summary>The controlled strike design position.</summary>
    private const double NativeStrikeDesignPosition = 301;

    /// <summary>The controlled strike design thickness.</summary>
    private const double NativeStrikeDesignThickness = 49;

    /// <summary>The observed ordinary underline position.</summary>
    private const double NativeUnderlinePosition = -0.101;

    /// <summary>The observed ordinary underline thickness.</summary>
    private const double NativeUnderlineThickness = 0.051;

    /// <summary>The observed ordinary strike position.</summary>
    private const double NativeStrikePosition = 0.301;

    /// <summary>The observed ordinary strike thickness.</summary>
    private const double NativeStrikeThickness = 0.049;

    /// <summary>The observed missing-post position.</summary>
    private const double FallbackUnderlinePosition = -0.1;

    /// <summary>The observed synthesized thickness.</summary>
    private const double FallbackThickness = 0.071;

    /// <summary>The observed missing-OS/2 position.</summary>
    private const double FallbackStrikePosition = 0.333;

    /// <summary>Positions are signed while nonzero thickness words are unsigned.</summary>
    /// <param name="raw">The independent raw word.</param>
    /// <param name="thickness">The observed effective unsigned thickness.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-32_768, 32_768)]
    [Arguments(-101, 65_435)]
    [Arguments(-1, 65_535)]
    [Arguments(0, 71)]
    [Arguments(1, 1)]
    [Arguments(51, 51)]
    [Arguments(32_767, 32_767)]
    public async Task SignedPositionsAndUnsignedThicknessMatchNative(int raw, int thickness)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecoration(
            underlinePosition: raw,
            underlineThickness: raw,
            strikePosition: raw,
            strikeThickness: raw));
        await Check(
            face,
            raw / (double)ControlledTrueTypeFont.UnitsPerEm,
            thickness / (double)ControlledTrueTypeFont.UnitsPerEm,
            raw / (double)ControlledTrueTypeFont.UnitsPerEm,
            thickness / (double)ControlledTrueTypeFont.UnitsPerEm);
    }

    /// <summary>All four source metrics use the font's independent design scale.</summary>
    /// <param name="units">The independent design scale.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16)]
    [Arguments(1000)]
    [Arguments(2048)]
    [Arguments(16_384)]
    public async Task MetricsUseUnitsPerEm(int units)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecoration(units));
        await Check(
            face,
            NativeUnderlineDesignPosition / units,
            NativeUnderlineDesignThickness / units,
            NativeStrikeDesignPosition / units,
            NativeStrikeDesignThickness / units);
    }

    /// <summary>Absent tables synthesize native rounded underline metrics and truncated strike position.</summary>
    /// <param name="units">The independent design scale.</param>
    /// <param name="position">The observed underline position in design units.</param>
    /// <param name="thickness">The observed thickness in design units.</param>
    /// <param name="strike">The observed strike position in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(16, -2, 1, 5)]
    [Arguments(17, -2, 1, 5)]
    [Arguments(21, -2, 2, 7)]
    [Arguments(25, -3, 2, 8)]
    [Arguments(35, -4, 3, 11)]
    [Arguments(45, -5, 3, 15)]
    [Arguments(49, -5, 4, 16)]
    [Arguments(65, -7, 5, 21)]
    [Arguments(1000, -100, 71, 333)]
    [Arguments(1001, -100, 72, 333)]
    [Arguments(1005, -101, 72, 335)]
    [Arguments(1024, -102, 73, 341)]
    [Arguments(2048, -205, 146, 682)]
    [Arguments(16_384, -1638, 1170, 5461)]
    public async Task MissingTablesUseNativeSynthesis(int units, int position, int thickness, int strike)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecoration(units, postLength: null, os2Length: null));
        await Check(
            face,
            (double)position / units,
            (double)thickness / units,
            (double)strike / units,
            (double)thickness / units);
    }

    /// <summary>Zero strike thickness inherits the effective underline thickness.</summary>
    /// <param name="underline">The raw underline thickness.</param>
    /// <param name="expected">The observed thickness in design units.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 71)]
    [Arguments(51, 51)]
    [Arguments(-1, 65_535)]
    public async Task ZeroStrikeThicknessUsesEffectiveUnderline(int underline, int expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecoration(underlineThickness: underline, strikeThickness: 0));
        await Check(
            face,
            NativeUnderlinePosition,
            expected / (double)ControlledTrueTypeFont.UnitsPerEm,
            NativeStrikePosition,
            expected / (double)ControlledTrueTypeFont.UnitsPerEm);
    }

    /// <summary>Underline fields require the complete common post header.</summary>
    /// <param name="length">The physical and declared table length.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(7)]
    [Arguments(8)]
    [Arguments(9)]
    [Arguments(10)]
    [Arguments(11)]
    [Arguments(12)]
    [Arguments(13)]
    [Arguments(31)]
    [Arguments(32)]
    public async Task PostLengthControlsUnderlineFallback(int length)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecoration(postLength: length));
        await Check(
            face,
            length < 0x20 ? FallbackUnderlinePosition : NativeUnderlinePosition,
            length < 0x20 ? FallbackThickness : NativeUnderlineThickness,
            NativeStrikePosition,
            NativeStrikeThickness);
    }

    /// <summary>Unknown post versions use the same complete-header threshold.</summary>
    /// <param name="length">The physical and declared post length.</param>
    /// <param name="version">The independent raw post version.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(31, 0U)]
    [Arguments(32, 0U)]
    [Arguments(33, 0U)]
    [Arguments(31, 0xFFFFFFFFU)]
    [Arguments(32, 0xFFFFFFFFU)]
    [Arguments(33, 0xFFFFFFFFU)]
    public async Task UnknownPostVersionsRetainLengthThreshold(int length, uint version)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecorationPostVersion(length, version));
        await Check(
            face,
            length < 0x20 ? FallbackUnderlinePosition : NativeUnderlinePosition,
            length < 0x20 ? FallbackThickness : NativeUnderlineThickness,
            NativeStrikePosition,
            NativeStrikeThickness);
    }

    /// <summary>OS/2 decoding requires 78 bytes regardless of the version word.</summary>
    /// <param name="length">The physical and declared table length.</param>
    /// <param name="version">The independent version word.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 4)]
    [Arguments(1, 4)]
    [Arguments(26, 4)]
    [Arguments(28, 4)]
    [Arguments(30, 4)]
    [Arguments(68, 0)]
    [Arguments(77, 0)]
    [Arguments(78, 0)]
    [Arguments(77, 1)]
    [Arguments(78, 1)]
    [Arguments(77, 4)]
    [Arguments(78, 4)]
    [Arguments(77, 5)]
    [Arguments(78, 5)]
    [Arguments(77, 65_535)]
    [Arguments(78, 65_535)]
    [Arguments(96, 65_535)]
    public async Task Os2LengthControlsStrikeFallback(int length, int version)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateDecorationVersion(length, version));
        await Check(
            face,
            NativeUnderlinePosition,
            NativeUnderlineThickness,
            length < 0x4E ? FallbackStrikePosition : NativeStrikePosition,
            length < 0x4E ? NativeUnderlineThickness : NativeStrikeThickness);
    }

    /// <summary>Every metric getter rejects incomplete initialization.</summary>
    /// <param name="begin">Whether initialization has begun.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MetricsRequireCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        foreach (var getter in new Func<double>[]
        {
            () => face.UnderlinePosition,
            () => face.UnderlineThickness,
            () => face.StrikethroughPosition,
            () => face.StrikethroughThickness,
        })
        {
            var error = await Assert.That(() => getter()).ThrowsExactly<InvalidOperationException>();
            await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
        }
    }

    /// <summary>Cached decoration metrics retain their original values after source replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetricsRetainInitializedSourceAfterReplacement()
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(ControlledTrueTypeFont.CreateDecoration());
        var face = new GlyphTypeface(fixture.Uri);
        await Check(
            face,
            NativeUnderlinePosition,
            NativeUnderlineThickness,
            NativeStrikePosition,
            NativeStrikeThickness);

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-decoration-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, ControlledTrueTypeFont.CreateDecoration(underlinePosition: 1, underlineThickness: 2, strikePosition: 3, strikeThickness: 4));
        await Check(
            face,
            NativeUnderlinePosition,
            NativeUnderlineThickness,
            NativeStrikePosition,
            NativeStrikeThickness);
    }

    /// <summary>Loads a separately named fixture whose lifetime covers native font caching.</summary>
    /// <param name="bytes">The independent fixture bytes.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

    /// <summary>Checks all four normalized metrics with exact native-observed values.</summary>
    /// <param name="face">The initialized face.</param>
    /// <param name="underlinePosition">The expected underline position.</param>
    /// <param name="underlineThickness">The expected underline thickness.</param>
    /// <param name="strikePosition">The expected strike position.</param>
    /// <param name="strikeThickness">The expected strike thickness.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task Check(GlyphTypeface face, double underlinePosition, double underlineThickness, double strikePosition, double strikeThickness)
    {
        await Assert.That(face.UnderlinePosition).IsEqualTo(underlinePosition);
        await Assert.That(face.UnderlineThickness).IsEqualTo(underlineThickness);
        await Assert.That(face.StrikethroughPosition).IsEqualTo(strikePosition);
        await Assert.That(face.StrikethroughThickness).IsEqualTo(strikeThickness);
    }
}
