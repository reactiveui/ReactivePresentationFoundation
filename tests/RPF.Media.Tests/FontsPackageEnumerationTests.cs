// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using RPF.FontOracle;

[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("fonts/fixture.ttf")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("FONTS/FIXTURE.TTF")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("fonts/nested/other.ttf")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("multi/first.ttf")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("multi/second.otf")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("unsupported/family.compositefont")]

namespace RPF.Media.Tests;

/// <summary>Checks bounded font enumeration from an application package.</summary>
[NotInParallel]
public sealed class FontsPackageEnumerationTests
{
    /// <summary>Regular, oblique, bold and bold oblique from one upright regular face.</summary>
    private const int SimulatedFaceCount = 4;

    /// <summary>The OpenType legacy face-name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>A relative file reference uses the supplied application package and base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesApplicationPackageFontPart()
    {
        var packageUri = new Uri("application://");
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var partUri = new Uri("/fonts/fixture.ttf", UriKind.Relative);
            await using (var stream = package.CreatePart(partUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Package Family"), new(LegacyFaceNameId, "Regular"));
                stream.Write(bytes);
            }

            var baseUri = PackUriHelper.Create(packageUri, new("/document.xaml", UriKind.Relative));
            var families = Fonts.GetFontFamilies(baseUri, "fonts/fixture.ttf");
            await Assert.That(families.Count).IsEqualTo(1);
            using var enumerator = families.GetEnumerator();
            await Assert.That(enumerator.MoveNext()).IsTrue();
            await Assert.That(enumerator.Current.BaseUri).IsSameReferenceAs(baseUri);
            await Assert.That(enumerator.Current.Source).IsEqualTo("fonts/fixture.ttf#Package Family");
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.ttf").Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            var directoryFamilies = Fonts.GetFontFamilies(baseUri, "fonts/");
            await Assert.That(directoryFamilies.Count).IsEqualTo(1);
            using var directoryEnumerator = directoryFamilies.GetEnumerator();
            await Assert.That(directoryEnumerator.MoveNext()).IsTrue();
            await Assert.That(directoryEnumerator.Current.Source).IsEqualTo("fonts/#Package Family");
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/").Count).IsEqualTo(SimulatedFaceCount);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/empty/").Count).IsEqualTo(0);

            foreach (var family in new[] { enumerator.Current, directoryEnumerator.Current })
            {
                await Assert.That(family.FamilyTypefaces.Count).IsEqualTo(SimulatedFaceCount);
                var typeface = new Typeface(family, FontStyles.Italic, FontWeights.Bold, FontStretches.Normal);
                await Assert.That(typeface.TryGetGlyphTypeface(out var resolved)).IsTrue();
                await Assert.That(resolved.FontUri).IsEqualTo(PackUriHelper.Create(packageUri, partUri));
                await Assert.That(resolved.StyleSimulations).IsEqualTo(StyleSimulations.BoldItalicSimulation);
            }

            const byte endChar = 14;
            var cffUri = new Uri("/fonts/fixture.otf", UriKind.Relative);
            await using (var stream = package.CreatePart(cffUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                await stream.WriteAsync(ControlledTrueTypeFont.CreateCff([endChar]));
            }

            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/fixture.otf").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.otf").Count).IsEqualTo(SimulatedFaceCount);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }
}
