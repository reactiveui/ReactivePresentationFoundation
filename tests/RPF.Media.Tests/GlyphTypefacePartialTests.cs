// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;
using System.ComponentModel;
using RPF.FontOracle;

namespace RPF.Media.Tests;

/// <summary>Checks the explicitly incomplete boundaries of glyph typeface support.</summary>
public sealed class GlyphTypefacePartialTests
{
    /// <summary>A simulation value outside the four WPF combinations.</summary>
    private const int UndefinedSimulation = 4;

    /// <summary>A PostScript-outline font without a CFF or CFF2 table is damaged and fails at the glyph bounds, while the table metrics remain available.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PostScriptFontWithoutCffTableFailsAtGlyphBounds()
    {
        const double expectedAdvance = 0.6;
        var bytes = ControlledTrueTypeFont.Create();
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x4F54544F);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
        var bearings = face.RightSideBearings;

        await Assert.That(bearings.Count).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.AdvanceWidths[1]).IsEqualTo(expectedAdvance);
        await Assert.That(() => bearings[1]).ThrowsExactly<InvalidDataException>();
    }

    /// <summary>Valid metadata remains available when the other letter height needs glyph bounds that a PostScript-outline font without CFF data lacks.</summary>
    /// <param name="validCaps">Whether the capital height is the valid metadata field.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LetterHeightsAreResolvedIndependently(bool validCaps)
    {
        const int validCapitalHeight = 700;
        const int validXHeight = 500;
        const double expectedCapitalHeight = 0.7;
        const double expectedXHeight = 0.5;
        var bytes = ControlledTrueTypeFont.CreateLetterHeights(
            x: validCaps ? 0 : validXHeight,
            cap: validCaps ? validCapitalHeight : 0,
            variant: 1);
        BinaryPrimitives.WriteUInt32BigEndian(bytes, 0x4F54544F);
        var face = new GlyphTypeface(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);

        if (validCaps)
        {
            await Assert.That(face.CapsHeight).IsEqualTo(expectedCapitalHeight);
            await Assert.That(() => face.XHeight).ThrowsExactly<InvalidDataException>();
        }
        else
        {
            await Assert.That(face.XHeight).IsEqualTo(expectedXHeight);
            await Assert.That(() => face.CapsHeight).ThrowsExactly<InvalidDataException>();
        }
    }

    /// <summary>The bold simulations are accepted by the constructor and by initialization, as in WPF, and an undefined value is rejected.</summary>
    /// <param name="style">A valid WPF simulation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(StyleSimulations.BoldSimulation)]
    [Arguments(StyleSimulations.BoldItalicSimulation)]
    public async Task BoldStyleSimulationsAreAccepted(StyleSimulations style)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        await Assert.That(new GlyphTypeface(fixture.Uri, style).StyleSimulations).IsEqualTo(style);

        var face = new GlyphTypeface();
        var initialization = (ISupportInitialize)face;
        initialization.BeginInit();
        face.FontUri = fixture.Uri;
        face.StyleSimulations = style;
        initialization.EndInit();
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.StyleSimulations).IsEqualTo(style);
        await Assert.That(() => new GlyphTypeface(fixture.Uri, (StyleSimulations)UndefinedSimulation)).ThrowsExactly<InvalidEnumArgumentException>();
    }

    /// <summary>A zero face fragment preserves the original URI while opening the standalone face.</summary>
    /// <param name="fragment">A native-supported zero face index.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#")]
    [Arguments("#0")]
    [Arguments("#000")]
    public async Task ZeroFaceFragmentUsesTheStandaloneFont(string fragment)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var fontUri = new Uri($"{fixture.Uri.AbsoluteUri}{fragment}");
        var face = new GlyphTypeface(fontUri);
        await Assert.That(face.FontUri).IsEqualTo(fontUri);
        await Assert.That(face.GlyphCount).IsEqualTo(ControlledTrueTypeFont.GlyphCount);
        await Assert.That(face.Equals(new GlyphTypeface(fixture.Uri))).IsTrue();
    }

    /// <summary>Concurrent first access returns the same initialized character map to every caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConcurrentFirstAccessReturnsOneCharacterMap()
    {
        const int readerCount = 32;
        const int timeoutSeconds = 30;
        var fixture = new GlyphTypefaceContractTests.FontFixture();
        var face = new GlyphTypeface(fixture.Uri);
        var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var readers = new Task<IDictionary<int, ushort>>[readerCount];
        var started = 0;
        for (var index = 0; index < readers.Length; index++)
        {
            readers[index] = Task.Run(async () =>
            {
                if (Interlocked.Increment(ref started) == readerCount)
                {
                    ready.SetResult();
                }

                await start.Task;
                return face.CharacterToGlyphMap;
            });
        }

        try
        {
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(timeoutSeconds));
        }
        finally
        {
            _ = start.TrySetResult();
        }

        var maps = await Task.WhenAll(readers);
        foreach (var map in maps)
        {
            await Assert.That(ReferenceEquals(map, maps[0])).IsTrue();
        }
    }
}
