// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Windows.Media;
using RPF.FontOracle;

namespace RPF.FontsAot;

/// <summary>Checks bounded font enumeration and usage in a Native AOT executable.</summary>
public sealed class FontsAotTests
{
    /// <summary>The OpenType legacy face name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>The rendering size used by the run.</summary>
    private const int RenderingSize = 10;

    /// <summary>The French language identifier in the OpenType name table.</summary>
    private const int FrenchLanguageId = 0x040c;

    /// <summary>Enumerates and records a controlled standalone font.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesAndRecordsStandaloneFont()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"rpf-aot-font-{Guid.NewGuid():N}");
        _ = Directory.CreateDirectory(directory);
        try
        {
            var path = Path.Combine(directory, "fixture.ttf");
            var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Aot Family"), new(LegacyFaceNameId, "Regular"));
            await File.WriteAllBytesAsync(path, bytes);
            var uri = new Uri(path);
            var families = Fonts.GetFontFamilies(uri.AbsoluteUri);
            var typefaces = Fonts.GetTypefaces(uri.AbsoluteUri);
            await Assert.That(families.Count).IsEqualTo(1);
            await Assert.That(typefaces.Count).IsEqualTo(1);
            await Assert.That(Fonts.GetFontFamilies(uri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(uri).Count).IsEqualTo(1);
            var face = new GlyphTypeface(uri);
            var run = new GlyphRun(1);
            var initialization = (ISupportInitialize)run;
            initialization.BeginInit();
            run.GlyphTypeface = face;
            run.GlyphIndices = [1];
            run.AdvanceWidths = [1];
            run.FontRenderingEmSize = RenderingSize;
            initialization.EndInit();
            var manager = new FontEmbeddingManager();
            manager.RecordUsage(run);
            await Assert.That(manager.GetUsedGlyphs(uri).Contains(1)).IsTrue();
            var baseUri = new Uri(uri, "doc.xaml");
            var first = new FontFamily(baseUri, "./#Aot Family");
            var second = new FontFamily(baseUri, "./#AOT FAMILY");
            await Assert.That(first.Equals(second)).IsTrue();
            await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());

            var frenchPath = Path.Combine(directory, "french.ttf");
            var frenchBytes = ControlledTrueTypeFont.CreateFamilyNames(
                new(1, "Famille", FrenchLanguageId),
                new(LegacyFaceNameId, "Normal", FrenchLanguageId));
            await File.WriteAllBytesAsync(frenchPath, frenchBytes);
            await Assert.That(Fonts.GetFontFamilies(new Uri(frenchPath).AbsoluteUri).Count).IsEqualTo(1);

            const byte endChar = 14;
            var cffPath = Path.Combine(directory, "fixture.otf");
            await File.WriteAllBytesAsync(cffPath, ControlledTrueTypeFont.CreateCff([endChar]));
            await Assert.That(Fonts.GetFontFamilies(new Uri(cffPath).AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(new Uri(cffPath).AbsoluteUri).Count).IsEqualTo(1);

            var ttePath = Path.Combine(directory, "fixture.tte");
            await File.WriteAllBytesAsync(ttePath, bytes);
            await Assert.That(Fonts.GetFontFamilies(new Uri(ttePath).AbsoluteUri).Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(new Uri(ttePath).AbsoluteUri).Count).IsEqualTo(1);

            await CheckMacNameAsync(directory);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Checks matching ASCII Macintosh Roman names in a native executable.</summary>
    /// <param name="directory">The fixture directory.</param>
    /// <returns>The asynchronous assertion.</returns>
    private static async Task CheckMacNameAsync(string directory)
    {
        const string familyName = "Mac Family";
        var path = Path.Combine(directory, "mac.ttf");
        var bytes = ControlledTrueTypeFont.CreateFamilyNames(
            new(1, familyName),
            new(1, familyName, Language: 0, Platform: 1, Encoding: 0),
            new(LegacyFaceNameId, "Regular"));
        await File.WriteAllBytesAsync(path, bytes);
        await Assert.That(Fonts.GetFontFamilies(new Uri(path).AbsoluteUri).Count).IsEqualTo(1);
    }
}
