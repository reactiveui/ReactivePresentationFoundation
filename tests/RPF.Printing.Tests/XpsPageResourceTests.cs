// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO.Packaging;
using System.Windows.Xps;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests the resources, structure and signature definitions of XPS pages and documents.</summary>
public sealed class XpsPageResourceTests
{
    /// <summary>The number of bytes font obfuscation changes.</summary>
    private const int ObfuscatedLength = 32;

    /// <summary>The length of the font data used by the obfuscation test.</summary>
    private const int FontLength = 40;

    /// <summary>The length of the obfuscation key.</summary>
    private const int KeyLength = 16;

    /// <summary>The first byte of the GUID text used as a key, which obfuscation applies last within each half.</summary>
    private const byte KeyStart = 0x00;

    /// <summary>The last byte of the GUID text used as a key, which obfuscation applies first within each half.</summary>
    private const byte KeyEnd = 0xFF;

    /// <summary>The number of resource kinds a page keeps separately.</summary>
    private const int TwoItems = 2;

    /// <summary>The horizontal position of the signature spot.</summary>
    private const double SpotX = 12.5;

    /// <summary>The vertical position of the signature spot.</summary>
    private const double SpotY = 40;

    /// <summary>The year of the date to sign by.</summary>
    private const int SignYear = 2027;

    /// <summary>The GUID whose text is the ascending byte sequence 00 11 22 ... FF.</summary>
    private static readonly Guid AscendingGuid = new("00112233-4455-6677-8899-aabbccddeeff");

    /// <summary>Verifies font obfuscation changes only the first 32 bytes with the reversed GUID bytes and undoes itself.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FontObfuscationIsItsOwnInverse()
    {
        var data = new byte[FontLength];
        XpsFont.ObfuscateFontData(data, AscendingGuid);
        var first = data[0];
        var endOfFirstHalf = data[KeyLength - 1];
        var startOfSecondHalf = data[KeyLength];
        var untouched = data[ObfuscatedLength];
        XpsFont.ObfuscateFontData(data, AscendingGuid);

        await Assert.That(first).IsEqualTo(KeyEnd);
        await Assert.That(endOfFirstHalf).IsEqualTo(KeyStart);
        await Assert.That(startOfSecondHalf).IsEqualTo(KeyEnd);
        await Assert.That(untouched).IsEqualTo((byte)0);
        await Assert.That(data).IsEquivalentTo(new byte[FontLength]);
        await Assert.That(static () => XpsFont.ObfuscateFontData(null!, AscendingGuid)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the resources added to a page are written with suitable part names and read back by kind.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PageResourcesAreReadBackByKind()
    {
        await using var stream = new MemoryStream();
        Uri obfuscatedFont;
        Uri plainFont;
        Uri imageUri;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var page = fixedDocument.AddFixedPage();
            var font = page.AddFont();
            var restricted = page.AddFont(false, true);
            var image = page.AddImage(XpsImageType.PngImageType);
            var photo = page.AddImage("image/jpeg");
            var color = page.AddColorContext();
            var dictionary = page.AddResourceDictionary();
            obfuscatedFont = font.Uri;
            plainFont = restricted.Uri;
            imageUri = image.Uri;

            await Assert.That(font.IsObfuscated).IsTrue();
            await Assert.That(font.Uri.OriginalString).EndsWith(".ODTTF");
            await Assert.That(restricted.IsObfuscated).IsFalse();
            await Assert.That(restricted.IsRestricted).IsTrue();
            await Assert.That(restricted.Uri.OriginalString).EndsWith(".ttf");
            await Assert.That(image.Uri.OriginalString).EndsWith(".png");
            await Assert.That(photo.Uri.OriginalString).EndsWith(".jpg");
            await Assert.That(color.Uri.OriginalString).EndsWith(".icc");
            await Assert.That(dictionary.Uri.OriginalString).EndsWith(".dict");
            await Assert.That(font.RelativeUri(image.Uri).IsAbsoluteUri).IsFalse();
            await Assert.That(() => page.AddImage("image/gif")).Throws<XpsPackagingException>();
            await Assert.That(() => page.AddImage(string.Empty)).Throws<ArgumentException>();
            await Assert.That(() => page.AddImage((string)null!)).Throws<ArgumentNullException>();
            await Assert.That(page.AddResource(typeof(XpsImage), null)).IsTypeOf<XpsImage>();
            CommitAll(font, restricted, image, photo, color, dictionary);
            page.Commit();
            await Assert.That(() => page.AddFont()).Throws<ObjectDisposedException>();
            fixedDocument.Commit();
            sequence.Commit();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var readPage = read.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages[0];

        await Assert.That(readPage.Fonts.Count).IsEqualTo(TwoItems);
        await Assert.That(readPage.Images.Count).IsEqualTo(TwoItems + 1);
        await Assert.That(readPage.ColorContexts.Count).IsEqualTo(1);
        await Assert.That(readPage.ResourceDictionaries.Count).IsEqualTo(1);
        await Assert.That(readPage.GetFont(obfuscatedFont).IsObfuscated).IsTrue();
        await Assert.That(readPage.GetFont(obfuscatedFont).IsRestricted).IsFalse();
        await Assert.That(readPage.GetFont(plainFont).IsRestricted).IsTrue();
        await Assert.That(readPage.GetImage(imageUri)).IsNotNull();
        await Assert.That(readPage.GetResource(imageUri)).IsSameReferenceAs(readPage.GetImage(imageUri));
        await Assert.That(readPage.GetResource(plainFont)).IsSameReferenceAs(readPage.GetFont(plainFont));
        await Assert.That(readPage.GetColorContext(imageUri)).IsNull();
        await Assert.That(readPage.GetResourceDictionary(imageUri)).IsNull();
    }

    /// <summary>Verifies resources added by name take their content type from the name, and a resource stream keeps its data.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NamedResourcesTakeTheirTypeFromTheName()
    {
        byte[] data = [5, 6, 7];
        var fontName = new Uri($"/Resources/{Guid.NewGuid()}.odttf", UriKind.Relative);
        var imageName = new Uri("/Resources/photo.tif", UriKind.Relative);
        var otherName = new Uri("/Resources/notes.bin", UriKind.Relative);
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var page = fixedDocument.AddFixedPage();
            var font = page.AddResource(typeof(XpsFont), fontName);
            var image = page.AddResource(typeof(XpsImage), imageName);
            var other = page.AddResource(typeof(XpsResource), otherName);
            await other.GetStream().WriteAsync(data);

            await Assert.That(((XpsFont)font).IsObfuscated).IsTrue();
            await Assert.That(package.GetPart(imageName).ContentType).IsEqualTo("image/tiff");
            await Assert.That(other.GetStream()).IsSameReferenceAs(other.GetStream());
            await Assert.That(() => page.AddResource(typeof(XpsFont), new("/Resources/font.odttf", UriKind.Relative))).Throws<XpsPackagingException>();
            CommitAll(font, image, other);
            page.Commit();
            fixedDocument.Commit();
            sequence.Commit();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var readPage = read.FixedDocumentSequenceReader.FixedDocuments[0].FixedPages[0];
        var buffer = new byte[data.Length];
        var count = await readPage.GetResource(otherName).GetStream().ReadAsync(buffer);

        await Assert.That(count).IsEqualTo(data.Length);
        await Assert.That(buffer).IsEquivalentTo(data);
        await Assert.That(readPage.GetFont(fontName)).IsNotNull();
        await Assert.That(readPage.GetImage(imageName)).IsNotNull();
    }

    /// <summary>Verifies the document structure, the story fragments and the link targets of a page are written and read back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StructureFragmentsAndLinkTargetsAreWritten()
    {
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var structure = fixedDocument.AddDocumentStructure();
            var page = fixedDocument.AddFixedPage();
            var fragment = page.AddStoryFragment();
            page.LinkTargetStream.Add("Chapter1");

            await Assert.That(structure.Uri.OriginalString).IsEqualTo("/Documents/1/Structure/DocStructure.struct");
            await Assert.That(fragment.Uri.OriginalString).IsEqualTo("/Documents/1/Structure/Fragments/1.frag");
            await Assert.That(() => fixedDocument.AddDocumentStructure()).Throws<XpsPackagingException>();
            await Assert.That(() => page.AddStoryFragment()).Throws<XpsPackagingException>();
            await Assert.That(() => fixedDocument.AddFixedPage()).Throws<XpsPackagingException>();
            CommitAll(structure, fragment);
            page.Commit();
            fixedDocument.Commit();
            sequence.Commit();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var readDocument = read.FixedDocumentSequenceReader.FixedDocuments[0];
        var markup = await ReadTextAsync(readPackage, readDocument.Uri);

        await Assert.That(readDocument.DocumentStructure).IsNotNull();
        await Assert.That(readDocument.FixedPages[0].StoryFragment).IsNotNull();
        await Assert.That(markup).Contains("<PageContent Source=\"Pages/1.fpage\">");
        await Assert.That(markup).Contains("<LinkTarget Name=\"Chapter1\" />");
    }

    /// <summary>Verifies signature definitions are written with a document and read back, and need a spot identifier.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SignatureDefinitionsAreWrittenAndReadBack()
    {
        var spot = Guid.NewGuid();
        var other = Guid.NewGuid();
        var signBy = new DateTime(SignYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            var sequence = document.AddFixedDocumentSequence();
            var fixedDocument = sequence.AddFixedDocument();
            var reader = (IXpsFixedDocumentReader)fixedDocument;
            var definition = new XpsSignatureDefinition
            {
                SpotId = spot,
                RequestedSigner = "Ada",
                Intent = "Approved",
                SignBy = signBy,
                SigningLocale = "Leeds",
                Culture = CultureInfo.GetCultureInfo("en-GB"),
                SpotLocation = new() { PageUri = new("/Documents/1/Pages/1.fpage", UriKind.Relative), StartX = SpotX, StartY = SpotY },
            };
            var incomplete = new XpsSignatureDefinition { RequestedSigner = "Nobody" };
            reader.AddSignatureDefinition(incomplete);

            await Assert.That(definition.HasBeenModified).IsTrue();
            await Assert.That(() => reader.CommitSignatureDefinition()).Throws<XpsPackagingException>();
            reader.RemoveSignatureDefinition(incomplete);
            reader.AddSignatureDefinition(definition);
            reader.AddSignatureDefinition(new() { SpotId = other });
            reader.CommitSignatureDefinition();
            await Assert.That(definition.HasBeenModified).IsFalse();
            fixedDocument.Commit();
            sequence.Commit();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.Read);
        using var read = new XpsDocument(readPackage);
        var definitions = new List<XpsSignatureDefinition>(read.FixedDocumentSequenceReader.FixedDocuments[0].SignatureDefinitions);

        await Assert.That(definitions.Count).IsEqualTo(TwoItems);
        await Assert.That(definitions[0].SpotId).IsEqualTo(spot);
        await Assert.That(definitions[0].RequestedSigner).IsEqualTo("Ada");
        await Assert.That(definitions[0].Intent).IsEqualTo("Approved");
        await Assert.That(definitions[0].SignBy!.Value.ToUniversalTime()).IsEqualTo(signBy);
        await Assert.That(definitions[0].SigningLocale).IsEqualTo("Leeds");
        await Assert.That(definitions[0].Culture.Name).IsEqualTo("en-GB");
        await Assert.That(definitions[0].SpotLocation.PageUri.OriginalString).IsEqualTo("/Documents/1/Pages/1.fpage");
        await Assert.That(definitions[0].SpotLocation.StartX).IsEqualTo(SpotX);
        await Assert.That(definitions[0].SpotLocation.StartY).IsEqualTo(SpotY);
        await Assert.That(definitions[1].SpotId).IsEqualTo(other);
        await Assert.That(definitions[1].SpotLocation).IsNull();
    }

    /// <summary>Commits a set of resources.</summary>
    /// <param name="resources">The resources to commit.</param>
    private static void CommitAll(params ReadOnlySpan<XpsResource> resources)
    {
        foreach (var resource in resources)
        {
            resource.Commit();
        }
    }

    /// <summary>Reads the text of a package part.</summary>
    /// <param name="package">The package.</param>
    /// <param name="partUri">The name of the part.</param>
    /// <returns>The text of the part.</returns>
    private static async Task<string> ReadTextAsync(Package package, Uri partUri)
    {
        await using var stream = package.GetPart(partUri).GetStream(FileMode.Open, FileAccess.Read);
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}
