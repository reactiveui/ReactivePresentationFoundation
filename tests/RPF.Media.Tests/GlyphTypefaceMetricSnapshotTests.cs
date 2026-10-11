// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks metrics derived from RPF's initialized font snapshot.</summary>
public sealed class GlyphTypefaceMetricSnapshotTests
{
    /// <summary>First baseline and height reads after replacement use the initialized font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstLineMetricReadsAfterSourceReplacementUseInitializedFont()
    {
        const double originalBaseline = 0.911;
        const double originalHeight = 1.222;
        const double replacementBaseline = 0.601;
        const double replacementHeight = 0.732;
        var (original, uri) = InitializeAndReplace(
            ControlledTrueTypeFont.CreateLineMetrics(),
            ControlledTrueTypeFont.CreateLineMetrics([0x3E8, 0x2BD, -0xD3, 0x5B, 0x259, -0x83, 0x35, 0x38F, 0x137, 0x80, -1, 0x04]));

        await Assert.That(original.Baseline).IsEqualTo(originalBaseline);
        await Assert.That(original.Height).IsEqualTo(originalHeight);

        var replacement = new GlyphTypeface(uri);
        await Assert.That(replacement.Baseline).IsEqualTo(replacementBaseline);
        await Assert.That(replacement.Height).IsEqualTo(replacementHeight);
    }

    /// <summary>First cap and x height reads after replacement use the initialized font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstLetterHeightReadsAfterSourceReplacementUseInitializedFont()
    {
        const int originalCapHeightUnits = 719;
        const int originalXHeightUnits = 413;
        const int replacementCapHeightUnits = 777;
        const int replacementXHeightUnits = 333;
        const double unitsPerEm = ControlledTrueTypeFont.UnitsPerEm;
        var (original, uri) = InitializeAndReplace(
            ControlledTrueTypeFont.CreateLetterHeights(),
            ControlledTrueTypeFont.CreateLetterHeights(x: replacementXHeightUnits, cap: replacementCapHeightUnits));

        await Assert.That(original.CapsHeight).IsEqualTo(originalCapHeightUnits / unitsPerEm);
        await Assert.That(original.XHeight).IsEqualTo(originalXHeightUnits / unitsPerEm);

        var replacement = new GlyphTypeface(uri);
        await Assert.That(replacement.CapsHeight).IsEqualTo(replacementCapHeightUnits / unitsPerEm);
        await Assert.That(replacement.XHeight).IsEqualTo(replacementXHeightUnits / unitsPerEm);
    }

    /// <summary>First decoration metric reads after replacement use the initialized font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstDecorationMetricReadsAfterSourceReplacementUseInitializedFont()
    {
        const double originalUnderlinePosition = -0.101;
        const double originalUnderlineThickness = 0.051;
        const double originalStrikethroughPosition = 0.301;
        const double originalStrikethroughThickness = 0.049;
        const double replacementUnderlinePosition = 0.001;
        const double replacementUnderlineThickness = 0.002;
        const double replacementStrikethroughPosition = 0.003;
        const double replacementStrikethroughThickness = 0.004;
        const int replacementUnderlinePositionUnits = 1;
        const int replacementUnderlineThicknessUnits = 2;
        const int replacementStrikethroughPositionUnits = 3;
        const int replacementStrikethroughThicknessUnits = 4;
        var (original, uri) = InitializeAndReplace(
            ControlledTrueTypeFont.CreateDecoration(),
            ControlledTrueTypeFont.CreateDecoration(
                underlinePosition: replacementUnderlinePositionUnits,
                underlineThickness: replacementUnderlineThicknessUnits,
                strikePosition: replacementStrikethroughPositionUnits,
                strikeThickness: replacementStrikethroughThicknessUnits));

        await Assert.That(original.UnderlinePosition).IsEqualTo(originalUnderlinePosition);
        await Assert.That(original.UnderlineThickness).IsEqualTo(originalUnderlineThickness);
        await Assert.That(original.StrikethroughPosition).IsEqualTo(originalStrikethroughPosition);
        await Assert.That(original.StrikethroughThickness).IsEqualTo(originalStrikethroughThickness);

        var replacement = new GlyphTypeface(uri);
        await Assert.That(replacement.UnderlinePosition).IsEqualTo(replacementUnderlinePosition);
        await Assert.That(replacement.UnderlineThickness).IsEqualTo(replacementUnderlineThickness);
        await Assert.That(replacement.StrikethroughPosition).IsEqualTo(replacementStrikethroughPosition);
        await Assert.That(replacement.StrikethroughThickness).IsEqualTo(replacementStrikethroughThickness);
    }

    /// <summary>Initializes a face and replaces its source before reading any metrics.</summary>
    /// <param name="originalBytes">The original font bytes.</param>
    /// <param name="replacementBytes">The replacement font bytes.</param>
    /// <returns>The initialized face and the URI now pointing to the replacement.</returns>
    private static (GlyphTypeface Original, Uri Uri) InitializeAndReplace(byte[] originalBytes, byte[] replacementBytes)
    {
        var source = new GlyphTypefaceContractTests.FontFixture(originalBytes);
        var replacement = new GlyphTypefaceContractTests.FontFixture(replacementBytes);
        var original = new GlyphTypeface(source.Uri);

        File.Move(replacement.Uri.LocalPath, source.Uri.LocalPath, overwrite: true);

        return (original, source.Uri);
    }
}
