// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using RPF.FontOracle;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Checks that macOS fonts that the system did not activate are still drawn.</summary>
[NotInParallel]
public sealed class MacUserFontsTests
{
    /// <summary>The regular OpenType weight.</summary>
    private const int RegularWeight = 400;

    /// <summary>Registering a folder makes its inactive fonts match by name and skips files that are not fonts or are already active.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistersInactiveFontsOfAFolderOnce()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Core Text registration requires macOS.");
        }

        const int FullNameId = 4;
        const int PostScriptNameId = 6;
        const int NameLength = 20;
        var family = $"Rpf{Guid.NewGuid():N}"[..NameLength];
        var folder = Directory.CreateTempSubdirectory("rpf-mac-fonts-");
        try
        {
            var face = ControlledTrueTypeFont.CreateSystemFace(family, "Regular", RegularWeight, italic: false, width: 5, new(FullNameId, family), new(PostScriptNameId, family));
            await File.WriteAllBytesAsync(Path.Combine(folder.CreateSubdirectory("nested").FullName, "font.TTF"), face);
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "broken.otf"), "not a font");
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "notes.txt"), "not a font");
            using var before = SKFontManager.Default.MatchFamily(family);
            var first = MacUserFonts.Register(folder.FullName, Path.Combine(folder.FullName, "missing"));
            using var after = SKFontManager.Default.MatchFamily(family);
            var second = MacUserFonts.Register(folder.FullName);

            await Assert.That(before).IsNull();
            await Assert.That(first).IsEqualTo(1);
            await Assert.That(after?.FamilyName).IsEqualTo(family);
            await Assert.That(second).IsEqualTo(0);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    /// <summary>Every family that the catalog lists from the font folder of the user is drawn with its own face.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DrawsEveryListedUserFamilyWithItsOwnFace()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Fonts");
        if (!OperatingSystem.IsMacOS() || !Directory.Exists(folder))
        {
            Skip.Test("Requires macOS with a user font folder.");
        }

        var families = Fonts.GetFontFamilies($"{folder}{Path.DirectorySeparatorChar}");
        foreach (var family in families)
        {
            var name = family.Source[(family.Source.IndexOf('#', StringComparison.Ordinal) + 1)..];
            var regular = SkiaFontProvider.Resolve(new(name));
            await Assert.That(regular.FamilyName).IsEqualTo(name);
        }
    }

    /// <summary>A family that no font has still falls back to a face of the system.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingFamilyKeepsTheSystemFallback()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Skip.Test("Checks the macOS fallback.");
        }

        const string Missing = "RPF No Such Family";
        using var expected = SKTypeface.FromFamilyName(Missing, SKFontStyle.Bold);
        var face = SkiaFontProvider.Resolve(new(new(Missing), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal));
        await Assert.That(face.FamilyName).IsEqualTo("Helvetica");
        await Assert.That(face.FamilyName).IsEqualTo(expected.FamilyName);
        await Assert.That(face.FontWeight).IsEqualTo(expected.FontWeight);
    }
}
