// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;

namespace RPF.Presentation.Tests;

/// <summary>Checks XPS relationship constraints without constructing XAML objects.</summary>
public sealed class XpsFixedPayloadRelationshipValidatorTests
{
    /// <summary>The fixed payload media type prefix.</summary>
    private const string Prefix = "application/vnd.ms-package.xps-";

    /// <summary>The sequence media type.</summary>
    private const string SequenceType = $"{Prefix}fixeddocumentsequence+xml";

    /// <summary>The document media type.</summary>
    private const string DocumentType = $"{Prefix}fixeddocument+xml";

    /// <summary>The page media type.</summary>
    private const string PageType = $"{Prefix}fixedpage+xml";

    /// <summary>The discard-control media type.</summary>
    private const string DiscardType = $"{Prefix}discard-control+xml";

    /// <summary>The discard relationship name.</summary>
    private const string DiscardRelationship = "discard-control";

    /// <summary>The restricted-font relationship name.</summary>
    private const string RestrictedFontRelationship = "restricted-font";

    /// <summary>The root-level source path.</summary>
    private const string SourcePath = "/source.part";

    /// <summary>The unsupported resource media type.</summary>
    private const string PlainTextType = "text/plain";

    /// <summary>The XPS relationship prefix.</summary>
    private const string RelationshipPrefix = "http://schemas.microsoft.com/xps/2005/06/";

    /// <summary>The package thumbnail relationship.</summary>
    private const string Thumbnail = "http://schemas.openxmlformats.org/package/2006/relationships/metadata/thumbnail";

    /// <summary>Accepts valid groups with case-insensitive MIME comparisons.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidRelationshipsAndCaseInsensitiveMediaTypesAreAccepted()
    {
        using Package package = CreatePackage();
        Uri source = new("/Documents/source.part", UriKind.Relative);
        PackagePart part = package.CreatePart(source, SequenceType);
        Add(package, part, "printticket", "APPLICATION/VND.MS-PRINTING.PRINTTICKET+XML", false);
        Add(package, part, Thumbnail, "IMAGE/PNG", false);
        Add(package, part, DiscardRelationship, DiscardType, true);
        Add(package, part, Thumbnail, "image/jpeg", true);

        await Assert.That(Validate(package, source, "APPLICATION/VND.MS-PACKAGE.XPS-FIXEDDOCUMENTSEQUENCE+XML")).IsNull();
    }

    /// <summary>Parameters are forbidden by WPF's default content-type comparison.</summary>
    /// <param name="parameterizedPayload">Whether the payload rather than the target has parameters.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ParameterizedMediaTypesAreRejected(bool parameterizedPayload)
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        string payloadType = $"{PageType}{(parameterizedPayload ? "; version=1" : string.Empty)}";
        PackagePart part = package.CreatePart(source, payloadType);
        Add(package, part, Thumbnail, $"image/png{(parameterizedPayload ? string.Empty : "; version=1")}", false);

        await Assert.That(Validate(package, source, payloadType)).IsTypeOf<FileFormatException>();
    }

    /// <summary>WPF resolves package-level relationship targets against the nested payload part.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativePackageTargetIsResolvedAgainstNestedPayloadPart()
    {
        using Package package = CreatePackage();
        Uri source = new("/Documents/source.part", UriKind.Relative);
        _ = package.CreatePart(source, SequenceType);
        _ = package.CreatePart(new("/Documents/discard.part", UriKind.Relative), DiscardType);
        _ = package.CreatePart(new("/discard.part", UriKind.Relative), PlainTextType);
        _ = package.CreateRelationship(new("discard.part", UriKind.Relative), TargetMode.Internal, $"{RelationshipPrefix}{DiscardRelationship}");

        await Assert.That(Validate(package, source, SequenceType)).IsNull();
    }

    /// <summary>Rejects a second constrained relationship on both the part and package.</summary>
    /// <param name="relationship">The relationship type.</param>
    /// <param name="targetType">The accepted target media type.</param>
    /// <param name="packageLevel">Whether the relationship belongs to the package.</param>
    /// <param name="expectedMessage">The pinned WPF diagnostic.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("printticket", "application/vnd.ms-printing.printticket+xml", false, "PackagePart has more than one Print Ticket relationship.")]
    [Arguments(Thumbnail, "image/jpeg", false, "PackagePart has more than one Thumbnail relationship.")]
    [Arguments(DiscardRelationship, DiscardType, true, "Package has more than one Discard Control relationship.")]
    [Arguments(Thumbnail, "image/png", true, "Package has more than one Thumbnail relationship.")]
    public async Task DuplicateConstrainedRelationshipsFail(string relationship, string targetType, bool packageLevel, string expectedMessage)
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        PackagePart part = package.CreatePart(source, SequenceType);
        Add(package, part, relationship, targetType, packageLevel);
        Add(package, part, relationship, targetType, packageLevel);

        Exception? failure = Validate(package, source, SequenceType);
        await Assert.That(failure).IsTypeOf<FileFormatException>();
        await Assert.That(failure?.Message).IsEqualTo(expectedMessage);
    }

    /// <summary>Rejects targets whose media types do not satisfy their relationship.</summary>
    /// <param name="relationship">The relationship type.</param>
    /// <param name="packageLevel">Whether the relationship belongs to the package.</param>
    /// <param name="expectedMessage">The pinned WPF diagnostic.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("printticket", false, "PackagePart references a Print Ticket that has an incorrect content type.")]
    [Arguments(Thumbnail, false, "PackagePart references a Thumbnail that has an incorrect content type.")]
    [Arguments(RestrictedFontRelationship, false, "PackagePart references a Restricted Font that has an incorrect content type.")]
    [Arguments(DiscardRelationship, true, "PackagePart references a Discard Control that has an incorrect content type.")]
    [Arguments(Thumbnail, true, "PackagePart references a Thumbnail that has an incorrect content type.")]
    public async Task IncorrectTargetMediaTypeFails(string relationship, bool packageLevel, string expectedMessage)
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        string payloadType = relationship == RestrictedFontRelationship ? DocumentType : SequenceType;
        PackagePart part = package.CreatePart(source, payloadType);
        Add(package, part, relationship, PlainTextType, packageLevel);

        Exception? failure = Validate(package, source, payloadType);
        await Assert.That(failure).IsTypeOf<FileFormatException>();
        await Assert.That(failure?.Message).IsEqualTo(expectedMessage);
    }

    /// <summary>Restricted font relationships permit multiple targets and both accepted font types.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedDocumentAllowsMultipleRestrictedFonts()
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        PackagePart part = package.CreatePart(source, DocumentType);
        Add(package, part, RestrictedFontRelationship, "application/vnd.ms-opentype", false);
        Add(package, part, RestrictedFontRelationship, "application/vnd.ms-package.obfuscated-opentype", false);

        await Assert.That(Validate(package, source, DocumentType)).IsNull();
    }

    /// <summary>Only fixed documents validate restricted fonts, and only sequences inspect package groups.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FixedPageDoesNotApplyDocumentOrSequenceSpecificConstraints()
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        PackagePart part = package.CreatePart(source, PageType);
        Add(package, part, RestrictedFontRelationship, PlainTextType, false);
        Add(package, part, DiscardRelationship, PlainTextType, true);

        await Assert.That(Validate(package, source, PageType)).IsNull();
        await Assert.That(Validate(package, source, PlainTextType)).IsTypeOf<FileFormatException>();
    }

    /// <summary>Missing targets and external targets fail before loading any objects.</summary>
    /// <param name="external">Whether to reference an external URI.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingOrExternalTargetFails(bool external)
    {
        using Package package = CreatePackage();
        Uri source = new(SourcePath, UriKind.Relative);
        PackagePart part = package.CreatePart(source, PageType);
        _ = part.CreateRelationship(
            external ? new Uri("https://example.invalid/ticket") : new Uri("/missing", UriKind.Relative),
            external ? TargetMode.External : TargetMode.Internal,
            $"{RelationshipPrefix}printticket");

        await Assert.That(Validate(package, source, PageType)).IsNotNull();
    }

    /// <summary>Creates an empty in-memory package.</summary>
    /// <returns>The owned package.</returns>
    private static Package CreatePackage() => Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);

    /// <summary>Adds a target and a relationship to it.</summary>
    /// <param name="package">The source package.</param>
    /// <param name="part">The source part.</param>
    /// <param name="relationship">The relationship name or full URI.</param>
    /// <param name="contentType">The target media type.</param>
    /// <param name="packageLevel">Whether the relationship belongs to the package.</param>
    private static void Add(Package package, PackagePart part, string relationship, string contentType, bool packageLevel)
    {
        Uri target = new($"/target{Guid.NewGuid():N}", UriKind.Relative);
        _ = package.CreatePart(target, contentType);
        string relationshipType = relationship.StartsWith("http", StringComparison.Ordinal) ? relationship : RelationshipPrefix + relationship;
        if (packageLevel)
        {
            _ = package.CreateRelationship(target, TargetMode.Internal, relationshipType);
        }
        else
        {
            _ = part.CreateRelationship(target, TargetMode.Internal, relationshipType);
        }
    }

    /// <summary>Invokes the internal foundation, exposing the original validation exception.</summary>
    /// <param name="package">The source package.</param>
    /// <param name="source">The source part URI.</param>
    /// <param name="contentType">The fixed payload media type.</param>
    /// <returns>The failure, or null on success.</returns>
    private static Exception? Validate(Package package, Uri source, string contentType)
    {
        Type type = typeof(System.Windows.Markup.XamlReader).Assembly.GetType("System.Windows.Documents.XpsFixedPayloadRelationshipValidator", true)!;
        MethodInfo method = type.GetMethod(nameof(Validate), BindingFlags.NonPublic | BindingFlags.Static)!;
        try
        {
            _ = method.Invoke(null, [package, new Uri("file:///document.xps"), source, contentType]);
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException;
        }
    }
}
