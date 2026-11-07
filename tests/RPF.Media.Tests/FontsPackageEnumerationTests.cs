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
    /// <summary>The OpenType legacy face-name identifier.</summary>
    private const int LegacyFaceNameId = 2;

    /// <summary>Multiple font content items and composite fonts remain outside the supported directory subset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectsUnsupportedApplicationContentDirectories()
    {
        var packageUri = new Uri("application://");
        var baseUri = PackUriHelper.Create(packageUri, new("/document.xaml", UriKind.Relative));
        await Assert.That(() => Fonts.GetFontFamilies(baseUri, "multi/")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => Fonts.GetTypefaces(baseUri, "multi/")).ThrowsExactly<NotSupportedException>();
        await Assert.That(() => Fonts.GetFontFamilies(baseUri, "unsupported/")).ThrowsExactly<NotSupportedException>();
    }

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
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.ttf").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/ignored.txt").Count).IsEqualTo(0);
            var directoryFamilies = Fonts.GetFontFamilies(baseUri, "fonts/");
            await Assert.That(directoryFamilies.Count).IsEqualTo(1);
            using var directoryEnumerator = directoryFamilies.GetEnumerator();
            await Assert.That(directoryEnumerator.MoveNext()).IsTrue();
            await Assert.That(directoryEnumerator.Current.Source).IsEqualTo("fonts/#Package Family");
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/empty/").Count).IsEqualTo(0);

            const byte endChar = 14;
            var cffUri = new Uri("/fonts/fixture.otf", UriKind.Relative);
            await using (var stream = package.CreatePart(cffUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                await stream.WriteAsync(ControlledTrueTypeFont.CreateCff([endChar]));
            }

            await Assert.That(Fonts.GetFontFamilies(baseUri, "fonts/fixture.otf").Count).IsEqualTo(1);
            await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/fixture.otf").Count).IsEqualTo(1);
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }
}
