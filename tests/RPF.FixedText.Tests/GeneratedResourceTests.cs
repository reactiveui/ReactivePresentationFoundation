// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.IO.Packaging;
using System.Windows.Media;
using RPF.FontOracle;

[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("content/prior.ttf")]
[assembly: System.Windows.Resources.AssemblyAssociatedContentFile("escaped%23content/font%23content.ttf")]

#if RPF_TEST_NEUTRAL_RESOURCES
[assembly: System.Resources.NeutralResourcesLanguage("fr-FR", System.Resources.UltimateResourceFallbackLocation.Satellite)]
#elif RPF_TEST_MAIN_NEUTRAL_RESOURCES
[assembly: System.Resources.NeutralResourcesLanguage("fr-FR", System.Resources.UltimateResourceFallbackLocation.MainAssembly)]
#endif

namespace RPF.FontsGeneratedResourcesAot;

/// <summary>Checks bounded generated application font-resource enumeration.</summary>
[NotInParallel]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "SST1486", Justification = "Test inputs are kept explicit at each assertion.")]
public sealed class GeneratedResourceTests
{
    /// <summary>Regular, oblique, bold and bold oblique from one upright regular face.</summary>
    private const int SimulatedFaceCount = 4;

    /// <summary>The application package identity.</summary>
    private const string ApplicationPackageUri = "application://";

    /// <summary>The application document part used as a base URI.</summary>
    private const string DocumentPart = "/document.xaml";

#if RPF_TEST_NEUTRAL_RESOURCES
    /// <summary>Satellite-neutral resource sets remain explicitly unsupported.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task RejectsSatelliteNeutralResourceDirectory()
    {
        var baseUri = PackUriHelper.Create(new(ApplicationPackageUri), new(DocumentPart, UriKind.Relative));
        await Assert.That(() => Fonts.GetFontFamilies(baseUri, "fonts/")).ThrowsExactly<NotSupportedException>();
    }
#else
    /// <summary>An entry-assembly generated resource resolves without a registered package.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesGeneratedResourceDirectory()
    {
        var packageUri = new Uri(ApplicationPackageUri);
        var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
        var families = Fonts.GetFontFamilies(baseUri, "fonts/");
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo("fonts/#RPF Controlled Outline");
        await Assert.That(Fonts.GetTypefaces(baseUri, "fonts/").Count).IsEqualTo(SimulatedFaceCount);

        // The two resources have different extensions but identical font bytes.
        var duplicateFamily = Fonts.GetFontFamilies(baseUri, "multi/");
        await Assert.That(duplicateFamily.Count).IsEqualTo(1);
        using var duplicate = duplicateFamily.GetEnumerator();
        await Assert.That(duplicate.MoveNext()).IsTrue();
        await Assert.That(duplicate.Current.Source).IsEqualTo("multi/#RPF Controlled Outline");
        const int resourceCount = 2;
        await Assert.That(duplicate.Current.GetTypefaces().Count).IsEqualTo(resourceCount * SimulatedFaceCount);

        var fontUri = PackUriHelper.Create(packageUri, new("/fonts/example.ttf", UriKind.Relative));
        var face = new GlyphTypeface(fontUri);
        await using var stream = face.GetFontStream();
        await Assert.That(stream.ReadByte()).IsEqualTo(0);
    }

    /// <summary>Content files take precedence over generated resources, including when the file is missing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PreservesContentFilePrecedence()
    {
        var packageUri = new Uri(ApplicationPackageUri);
        var missing = PackUriHelper.Create(packageUri, new("/fonts/missing.ttf", UriKind.Relative));
        var content = PackUriHelper.Create(packageUri, new("/content/prior.ttf", UriKind.Relative));
        await Assert.That(() => new GlyphTypeface(missing)).ThrowsExactly<FileNotFoundException>();
        var directory = Path.Combine(AppContext.BaseDirectory, "content");
        var path = Path.Combine(directory, "prior.ttf");
        if (File.Exists(path))
        {
            throw new IOException("The content font fixture already exists.");
        }

        var directoryExisted = Directory.Exists(directory);
        _ = Directory.CreateDirectory(directory);
        var created = false;
        try
        {
            await Assert.That(() => new GlyphTypeface(content)).ThrowsExactly<FileNotFoundException>();

            const int legacyFaceNameId = 2;
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                created = true;
                var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Content Family"), new(legacyFaceNameId, "Regular"));
                await stream.WriteAsync(bytes);
            }

            var face = new GlyphTypeface(content);
            await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo("en-US")]).IsEqualTo("Content Family");
            var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
            await Assert.That(Fonts.GetFontFamilies(baseUri, "content/").Count).IsEqualTo(1);
        }
        finally
        {
            if (created)
            {
                File.Delete(path);
            }

            if (!directoryExisted)
            {
                Directory.Delete(directory);
            }
        }
    }

    /// <summary>Escaped spaces in an application resource directory and filename resolve to the generated resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesEscapedSpaceResource()
    {
        var packageUri = new Uri(ApplicationPackageUri);
        var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
        await Assert.That(Fonts.GetFontFamilies(baseUri, "escaped%20folder/font%20name.ttf").Count).IsEqualTo(1);

        var families = Fonts.GetFontFamilies(baseUri, "escaped%20folder/");
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo("escaped%20folder/#RPF Controlled Outline");
        await Assert.That(Fonts.GetTypefaces(baseUri, "escaped%20folder/").Count).IsEqualTo(SimulatedFaceCount);
        await Assert.That(Fonts.GetFontFamilies(baseUri, "escaped%3Bfolder/").Count).IsEqualTo(0);
    }

    /// <summary>Escaped content paths open the corresponding literal file path.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpensEscapedContentPath()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "escaped%23content");
        var path = Path.Combine(directory, "font%23content.ttf");
        if (File.Exists(path))
        {
            throw new IOException("The escaped content font fixture already exists.");
        }

        var directoryExisted = Directory.Exists(directory);
        _ = Directory.CreateDirectory(directory);
        var created = false;
        try
        {
            const int legacyFaceNameId = 2;
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                created = true;
                await stream.WriteAsync(ControlledTrueTypeFont.CreateFamilyNames(new(1, "Escaped Content"), new(legacyFaceNameId, "Regular")));
            }

            var packageUri = new Uri(ApplicationPackageUri);
            var source = PackUriHelper.Create(packageUri, new("/escaped%23content/font%23content.ttf", UriKind.Relative));
            var face = new GlyphTypeface(source);
            await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo("en-US")]).IsEqualTo("Escaped Content");
            var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
            await Assert.That(Fonts.GetFontFamilies(baseUri, "escaped%23content/").Count).IsEqualTo(1);
        }
        finally
        {
            if (created)
            {
                File.Delete(path);
            }

            if (!directoryExisted)
            {
                Directory.Delete(directory);
            }
        }
    }

    /// <summary>Valid UTF-8 escapes in application resource paths resolve to the generated resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumeratesEscapedUnicodeResource()
    {
        var packageUri = new Uri(ApplicationPackageUri);
        var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
        await Assert.That(Fonts.GetFontFamilies(baseUri, "caf%C3%A9/font%C3%A9.ttf").Count).IsEqualTo(1);

        var families = Fonts.GetFontFamilies(baseUri, "caf%C3%A9/");
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo("caf%C3%A9/#RPF Controlled Outline");
        await Assert.That(Fonts.GetTypefaces(baseUri, "caf%C3%A9/").Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>Supported encoded name characters resolve generated resource files and directories.</summary>
    /// <param name="directory">The escaped directory reference.</param>
    /// <param name="file">The escaped font-file reference.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("hash%23folder/", "hash%23folder/font%23name.ttf")]
    [Arguments("percent%25folder/", "percent%25folder/font%25name.ttf")]
    [Arguments("query%3Ffolder/", "query%3Ffolder/font%3Fname.ttf")]
    public async Task EnumeratesEscapedNameCharacters(string directory, string file)
    {
        var packageUri = new Uri(ApplicationPackageUri);
        var baseUri = PackUriHelper.Create(packageUri, new(DocumentPart, UriKind.Relative));
        await Assert.That(Fonts.GetFontFamilies(baseUri, file).Count).IsEqualTo(1);

        var families = Fonts.GetFontFamilies(baseUri, directory);
        await Assert.That(families.Count).IsEqualTo(1);
        using var enumerator = families.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current.Source).IsEqualTo($"{directory}#RPF Controlled Outline");
        await Assert.That(Fonts.GetTypefaces(baseUri, directory).Count).IsEqualTo(SimulatedFaceCount);
    }

    /// <summary>A registered package remains authoritative over a generated resource at the same URI.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task PrefersRegisteredPackageOverGeneratedResource()
    {
        const int legacyFaceNameId = 2;
        var packageUri = new Uri(ApplicationPackageUri);
        await using var storage = new MemoryStream();
        using var package = Package.Open(storage, FileMode.Create, FileAccess.ReadWrite);
        PackageStore.AddPackage(packageUri, package);
        try
        {
            var partUri = new Uri("/priority/font.ttf", UriKind.Relative);
            await using (var stream = package.CreatePart(partUri, "application/vnd.ms-opentype").GetStream(FileMode.Create, FileAccess.Write))
            {
                var bytes = ControlledTrueTypeFont.CreateFamilyNames(new(1, "Registered Family"), new(legacyFaceNameId, "Regular"));
                await stream.WriteAsync(bytes);
            }

            var face = new GlyphTypeface(PackUriHelper.Create(packageUri, partUri));
            await Assert.That(face.Win32FamilyNames[CultureInfo.GetCultureInfo("en-US")]).IsEqualTo("Registered Family");
        }
        finally
        {
            PackageStore.RemovePackage(packageUri);
        }
    }
#endif
}
