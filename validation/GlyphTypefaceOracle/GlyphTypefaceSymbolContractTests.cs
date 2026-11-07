// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;

namespace RPF.FontOracle;

/// <summary>Checks observed native WPF Symbol classification on independent supported cmap fixtures.</summary>
public sealed class GlyphTypefaceSymbolContractTests
{
    /// <summary>Observed native symbol classification depends on cmap platform/encoding records.</summary>
    /// <param name="scenario">The independent cmap directory case.</param>
    /// <param name="expected">The measured native classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(1, true)]
    [Arguments(0x02, true)]
    [Arguments(0x03, true)]
    [Arguments(0x04, true)]
    [Arguments(0x05, true)]
    [Arguments(0x06, false)]
    [Arguments(0x07, false)]
    [Arguments(0x08, false)]
    [Arguments(0x09, false)]
    [Arguments(0x0A, false)]
    [Arguments(0x0B, false)]
    [Arguments(0x0C, true)]
    [Arguments(0x0D, true)]
    [Arguments(0x0E, false)]
    [Arguments(0x0F, false)]
    [Arguments(0x10, true)]
    public async Task SymbolMatchesObservedCmapDirectoryCases(int scenario, bool expected)
    {
        var face = CreateFace(CreateCase(scenario));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Other encoding identities affect classification independently of the selected Unicode map.</summary>
    /// <param name="platform">The additional cmap platform.</param>
    /// <param name="encoding">The additional cmap encoding.</param>
    /// <param name="expected">The measured native classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0x05, true)]
    [Arguments(0, 0x06, false)]
    [Arguments(0x03, 0x02, false)]
    [Arguments(0x03, 0x03, false)]
    [Arguments(0x03, 0x04, false)]
    [Arguments(0x03, 0x05, false)]
    [Arguments(0x03, 0x06, true)]
    [Arguments(0x03, 0x07, true)]
    [Arguments(0x03, 0x08, true)]
    [Arguments(0x03, 0x09, true)]
    [Arguments(0x03, 0x0B, true)]
    public async Task AdditionalEncodingRecordsAffectSymbolClassification(int platform, int encoding, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x03, 0x04, false), (platform, encoding, 0x04, false)));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Checks measured PANOSE family influence against symbol and Unicode cmap directories.</summary>
    /// <param name="family">The independent PANOSE family.</param>
    /// <param name="symbolRecord">Whether the sole cmap record has Windows symbol identity.</param>
    /// <param name="expected">The measured native Symbol value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, false, false)]
    [Arguments(0, true, true)]
    [Arguments(1, false, false)]
    [Arguments(0x03, false, false)]
    [Arguments(0x04, false, false)]
    [Arguments(0x06, false, false)]
    [Arguments(0x07, false, false)]
    [Arguments(0x08, false, false)]
    [Arguments(0x09, false, false)]
    [Arguments(0x0A, false, false)]
    [Arguments(0x0B, false, false)]
    [Arguments(0x02, false, false)]
    [Arguments(0x02, true, true)]
    [Arguments(0x05, false, true)]
    [Arguments(0x05, true, true)]
    public async Task SymbolMatchesObservedPanoseFamilyCases(int family, bool symbolRecord, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolFamily(family, (0x03, symbolRecord ? 0 : 1, 0x04, false), (0, 0x03, 0x04, false)));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Native PANOSE classification requires a sufficiently long OS/2 table regardless of version.</summary>
    /// <param name="length">The independently declared OS/2 length.</param>
    /// <param name="version">The independent OS/2 version word.</param>
    /// <param name="expected">The measured native Symbol classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0x4D, 0, false)]
    [Arguments(0x4E, 0, true)]
    [Arguments(0x4F, 0, true)]
    [Arguments(0x4D, 0x04, false)]
    [Arguments(0x4E, 0x04, true)]
    [Arguments(0x4F, 0x04, true)]
    [Arguments(0x4D, 0xFFFF, false)]
    [Arguments(0x4E, 0xFFFF, true)]
    [Arguments(0x4F, 0xFFFF, true)]
    public async Task SymbolPanoseRequiresMinimumOs2LengthRegardlessOfVersion(int length, int version, bool expected)
    {
        var face = CreateFace(ControlledTrueTypeFont.CreateSymbolOs2(0x05, length, version));
        await Assert.That(face.Symbol).IsEqualTo(expected);
    }

    /// <summary>Reading Symbol requires completed initialization.</summary>
    /// <param name="begin">Whether initialization has started.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SymbolRequiresCompletedInitialization(bool begin)
    {
        var face = new GlyphTypeface();
        if (begin)
        {
            ((ISupportInitialize)face).BeginInit();
        }

        var error = await Assert.That(() => face.Symbol).ThrowsExactly<InvalidOperationException>();
        await Assert.That(error!.Message).IsEqualTo("The operation fails because the object is not fully initialized.");
    }

    /// <summary>The cached classification survives relocation and replacement of the source font.</summary>
    /// <param name="symbol">The initialized classification.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SymbolRetainsInitializedFontAfterReplacement(bool symbol)
    {
        var fixture = new GlyphTypefaceContractTests.FontFixture(CreateCase(symbol ? 1 : 0));
        var face = new GlyphTypeface(fixture.Uri);
        await Assert.That(face.Symbol).IsEqualTo(symbol);

        var directory = Path.Combine(Path.GetTempPath(), $"rpf-symbol-relocated-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        var relocated = Path.Combine(directory, "relocated.ttf");
        File.Move(fixture.Uri.LocalPath, relocated);
        FixtureFileLifetime.CreatedPaths.Add(relocated);
        await File.WriteAllBytesAsync(fixture.Uri.LocalPath, CreateCase(symbol ? 0 : 1));
        await Assert.That(face.Symbol).IsEqualTo(symbol);
    }

    /// <summary>Defines only explicitly measured directory combinations, without computing expected results.</summary>
    /// <param name="scenario">The selected independent combination.</param>
    /// <returns>The complete self-authored font bytes.</returns>
    private static byte[] CreateCase(int scenario) => scenario switch
    {
        0 => ControlledTrueTypeFont.CreateSymbol((0x03, 1, 0x04, false)),
        1 or 0x05 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x03, 0x04, false)),
        0x02 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0, 0x04, false)),
        0x03 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 1, 0x04, false)),
        0x04 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x02, 0x04, false)),
        0x06 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0, 0x04, 0x04, false)),
        0x07 => ControlledTrueTypeFont.CreateSymbol((0, 0x04, 0x04, false), (0x03, 0, 0x04, false)),
        0x08 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 1, 0x04, false)),
        0x09 => ControlledTrueTypeFont.CreateSymbol((0x03, 1, 0x04, false), (0x03, 0, 0x04, false)),
        0x0A => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0x0A, 0x0C, false)),
        0x0B => ControlledTrueTypeFont.CreateSymbol((0x03, 0x0A, 0x0C, false), (0x03, 0, 0x04, false)),
        0x0C => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x0C, false), (0, 0x03, 0x04, false)),
        0x0D => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0, 0x04, false), (0, 0x03, 0x04, false)),
        0x0E => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 1, 0x04, true), (0, 0x03, 0x04, false)),
        0x0F => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, false), (0x03, 0x0A, 0x0C, true), (0, 0x03, 0x04, false)),
        0x10 => ControlledTrueTypeFont.CreateSymbol((0x03, 0, 0x04, true), (0, 0x03, 0x04, false)),
        _ => throw new ArgumentOutOfRangeException(nameof(scenario)),
    };

    /// <summary>Retains each independently named font through native font-cache lifetime.</summary>
    /// <param name="bytes">The self-authored fixture bytes.</param>
    /// <returns>The initialized face.</returns>
    private static GlyphTypeface CreateFace(byte[] bytes) => new(new GlyphTypefaceContractTests.FontFixture(bytes).Uri);
}
