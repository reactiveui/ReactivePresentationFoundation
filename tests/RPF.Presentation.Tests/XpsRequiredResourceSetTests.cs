// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;

namespace RPF.Presentation.Tests;

/// <summary>Checks required-resource membership independently of document loading.</summary>
public sealed class XpsRequiredResourceSetTests
{
    /// <summary>The relationship identifying required resources.</summary>
    private const string RelationshipType = "http://schemas.microsoft.com/xps/2005/06/required-resource";

    /// <summary>The resource media type accepted for these fixtures.</summary>
    private const string ImageType = "image/png";

    /// <summary>The originating package location.</summary>
    private static readonly Uri PackageUri = new("file:///document.xps");

    /// <summary>The nested source part location.</summary>
    private static readonly Uri SourceUri = new("/Pages/page.fpage", UriKind.Relative);

    /// <summary>The declared resource location.</summary>
    private static readonly Uri ResourceUri = new("/Resources/image", UriKind.Relative);

    /// <summary>The internal set's runtime type.</summary>
    private static readonly Type ResourceSetType = typeof(System.Windows.Markup.XamlReader).Assembly.GetType("System.Windows.Documents.XpsRequiredResourceSet", true)!;

    /// <summary>Accepts the exact fixed-page resource MIME list and ASCII case variants.</summary>
    /// <param name="contentType">The target resource media type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("application/vnd.ms-package.xps-resourcedictionary+xml")]
    [Arguments("application/vnd.ms-opentype")]
    [Arguments("application/vnd.ms-color.iccprofile")]
    [Arguments("application/vnd.ms-package.obfuscated-opentype")]
    [Arguments("image/jpeg")]
    [Arguments(ImageType)]
    [Arguments("image/tiff")]
    [Arguments("image/vnd.ms-photo")]
    [Arguments("IMAGE/PNG")]
    public async Task DeclaredSupportedResourceIsAccepted(string contentType)
    {
        using Package package = CreatePackage();
        PackagePart source = package.GetPart(SourceUri);
        _ = package.CreatePart(ResourceUri, contentType);
        _ = source.CreateRelationship(new("../Resources/image", UriKind.Relative), TargetMode.Internal, RelationshipType);
        object set = Create(package);

        await Assert.That(Validate(set, PackUriHelper.Create(PackageUri, ResourceUri))).IsNull();
    }

    /// <summary>Unsupported declarations fail when referenced, rather than while taking the snapshot.</summary>
    /// <param name="contentType">The unsupported target media type.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("text/plain")]
    [Arguments("image/png; version=1")]
    [Arguments("application/vnd.ms-package.xps-fixedpage+xml")]
    public async Task DeclaredUnsupportedResourceFailsWhenReferenced(string contentType)
    {
        using Package package = CreatePackage();
        _ = package.CreatePart(ResourceUri, contentType);
        _ = package.GetPart(SourceUri).CreateRelationship(ResourceUri, TargetMode.Internal, RelationshipType);
        object set = Create(package);

        await Assert.That(Validate(set, PackUriHelper.Create(PackageUri, ResourceUri))).IsTypeOf<FileFormatException>();
    }

    /// <summary>A matching part without the required relationship does not authorize a reference.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UndeclaredAndCrossPackageResourcesAreRejected()
    {
        using Package package = CreatePackage();
        _ = package.CreatePart(ResourceUri, ImageType);
        object emptySet = Create(package);
        _ = package.GetPart(SourceUri).CreateRelationship(ResourceUri, TargetMode.Internal, RelationshipType);
        object declaredSet = Create(package);

        await Assert.That(Validate(emptySet, PackUriHelper.Create(PackageUri, ResourceUri))).IsTypeOf<FileFormatException>();
        await Assert.That(Validate(declaredSet, PackUriHelper.Create(new("file:///other.xps"), ResourceUri))).IsTypeOf<FileFormatException>();
    }

    /// <summary>Duplicate declarations and repeated references are permitted.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateDeclarationsAndCaseEquivalentReferencesAreAccepted()
    {
        using Package package = CreatePackage();
        _ = package.CreatePart(ResourceUri, ImageType);
        PackagePart source = package.GetPart(SourceUri);
        _ = source.CreateRelationship(ResourceUri, TargetMode.Internal, RelationshipType);
        _ = source.CreateRelationship(ResourceUri, TargetMode.Internal, RelationshipType);
        object set = Create(package);
        Uri reference = PackUriHelper.Create(PackageUri, new("/RESOURCES/IMAGE", UriKind.Relative));

        await Assert.That(Validate(set, reference)).IsNull();
        await Assert.That(Validate(set, reference)).IsNull();
    }

    /// <summary>The captured set is independent of later relationship removal and package lifetime.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SnapshotSurvivesRelationshipRemovalAndPackageDisposal()
    {
        object set;
        using (Package package = CreatePackage())
        {
            _ = package.CreatePart(ResourceUri, ImageType);
            PackagePart source = package.GetPart(SourceUri);
            PackageRelationship relationship = source.CreateRelationship(ResourceUri, TargetMode.Internal, RelationshipType);
            set = Create(package);
            source.DeleteRelationship(relationship.Id);
        }

        await Assert.That(Validate(set, PackUriHelper.Create(PackageUri, ResourceUri))).IsNull();
    }

    /// <summary>Missing or external relationship targets fail during snapshot creation.</summary>
    /// <param name="external">Whether the target is external.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingOrExternalDeclarationFails(bool external)
    {
        using Package package = CreatePackage();
        _ = package.GetPart(SourceUri).CreateRelationship(
            external ? new Uri("https://example.invalid/image") : ResourceUri,
            external ? TargetMode.External : TargetMode.Internal,
            RelationshipType);
        Exception? failure = null;
        try
        {
            _ = Create(package);
        }
        catch (TargetInvocationException exception)
        {
            failure = exception.InnerException;
        }

        await Assert.That(failure).IsNotNull();
    }

    /// <summary>Creates an in-memory package containing the fixed page fixture.</summary>
    /// <returns>The owned package.</returns>
    private static Package CreatePackage()
    {
        Package package = Package.Open(new MemoryStream(), FileMode.Create, FileAccess.ReadWrite);
        _ = package.CreatePart(SourceUri, "application/vnd.ms-package.xps-fixedpage+xml");
        return package;
    }

    /// <summary>Constructs the internal resource set.</summary>
    /// <param name="package">The package to snapshot.</param>
    /// <returns>The internal set.</returns>
    private static object Create(Package package) => ResourceSetType.GetMethod(nameof(Create), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [package, PackageUri, SourceUri])!;

    /// <summary>Invokes resource checking and returns its unwrapped failure.</summary>
    /// <param name="set">The captured set.</param>
    /// <param name="reference">The resolved resource location.</param>
    /// <returns>The validation failure, or null on success.</returns>
    private static Exception? Validate(object set, Uri reference)
    {
        MethodInfo method = ResourceSetType.GetMethod("ValidateReference", BindingFlags.NonPublic | BindingFlags.Instance)!;
        try
        {
            _ = method.Invoke(set, [reference]);
            return null;
        }
        catch (TargetInvocationException exception)
        {
            return exception.InnerException;
        }
    }
}
