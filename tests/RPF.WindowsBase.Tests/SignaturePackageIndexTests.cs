// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks OPC signature origin discovery and relationship traversal.</summary>
public sealed class SignaturePackageIndexTests
{
    /// <summary>A future media type which WPF ignores.</summary>
    private const string UnknownContentType = "application/unknown";

    /// <summary>Origins are created once and removed with their root relationship.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CreatesAndRemovesOrigin()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        await Assert.That(SignaturePackageIndex.FindOrigin(package)).IsNull();
        var origin = SignaturePackageIndex.EnsureOrigin(package);
        await Assert.That(origin.Uri).IsEqualTo(SignaturePackageIndex.DefaultOriginUri);
        await Assert.That(SignaturePackageIndex.EnsureOrigin(package)).IsSameReferenceAs(origin);
        var originUri = origin.Uri;
        SignaturePackageIndex.RemoveOrigin(package, origin);
        await Assert.That(SignaturePackageIndex.FindOrigin(package)).IsNull();
        await Assert.That(package.PartExists(originUri)).IsFalse();
    }

    /// <summary>Only recognized origins are selected, independently of their URI.</summary>
    /// <param name="contentType">The media type being inspected.</param>
    /// <param name="recognized">Whether the origin is recognized.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(UnknownContentType, false)]
    [Arguments("application/vnd.openxmlformats-package.digital-signature-origin;version=1", false)]
    [Arguments("APPLICATION/VND.OPENXMLFORMATS-PACKAGE.DIGITAL-SIGNATURE-ORIGIN", true)]
    public async Task RecognizesOriginContentType(string contentType, bool recognized)
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        Uri uri = new("/custom/origin", UriKind.Relative);
        _ = package.CreatePart(uri, contentType);
        _ = package.CreateRelationship(uri, TargetMode.Internal, SignaturePackageIndex.OriginRelationshipType);
        await Assert.That(SignaturePackageIndex.FindOrigin(package) is not null).IsEqualTo(recognized);
    }

    /// <summary>External, dangling and repeated recognized origin relationships are corrupt.</summary>
    /// <param name="corruption">The corruption to create.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("external")]
    [Arguments("missing")]
    [Arguments("duplicate")]
    public async Task RejectsCorruptOrigins(string corruption)
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        if (corruption == "duplicate")
        {
            var origin = SignaturePackageIndex.EnsureOrigin(package);
            _ = package.CreateRelationship(origin.Uri, TargetMode.Internal, SignaturePackageIndex.OriginRelationshipType);
        }
        else
        {
            var external = corruption == "external";
            _ = package.CreateRelationship(
                new(external ? "https://example.org/origin" : "/missing", external ? UriKind.Absolute : UriKind.Relative),
                external ? TargetMode.External : TargetMode.Internal,
                SignaturePackageIndex.OriginRelationshipType);
        }

        await Assert.That(() => SignaturePackageIndex.FindOrigin(package)).Throws<FileFormatException>();
    }

    /// <summary>Signature enumeration preserves order and duplicates, ignoring future media types.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task TraversesSignaturesInRelationshipOrder()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        var origin = SignaturePackageIndex.EnsureOrigin(package);
        var first = package.CreatePart(new("/first", UriKind.Relative), SignaturePackageIndex.SignatureContentType);
        var second = package.CreatePart(new("/second", UriKind.Relative), SignaturePackageIndex.SignatureContentType);
        var unknown = package.CreatePart(new("/future", UriKind.Relative), UnknownContentType);
        _ = origin.CreateRelationship(second.Uri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType, "z");
        _ = origin.CreateRelationship(unknown.Uri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType, "u");
        _ = origin.CreateRelationship(first.Uri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType, "a");
        _ = origin.CreateRelationship(second.Uri, TargetMode.Internal, SignaturePackageIndex.SignatureRelationshipType, "b");
        var signatures = SignaturePackageIndex.GetSignatureParts(origin);
        const int ExpectedSignatureCount = 3;
        await Assert.That(signatures.Count).IsEqualTo(ExpectedSignatureCount);
        await Assert.That(signatures[0].Uri).IsEqualTo(second.Uri);
        await Assert.That(signatures[1].Uri).IsEqualTo(first.Uri);
        await Assert.That(signatures[2].Uri).IsEqualTo(second.Uri);
    }

    /// <summary>Signature relationships reject both external and dangling targets.</summary>
    /// <param name="external">Whether the target is external.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsCorruptSignatureTargets(bool external)
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        var origin = SignaturePackageIndex.EnsureOrigin(package);
        _ = origin.CreateRelationship(
            new(external ? "https://example.org/signature" : "/missing", external ? UriKind.Absolute : UriKind.Relative),
            external ? TargetMode.External : TargetMode.Internal,
            SignaturePackageIndex.SignatureRelationshipType);
        await Assert.That(() => SignaturePackageIndex.GetSignatureParts(origin)).Throws<FileFormatException>();
    }

    /// <summary>Removal leaves future origin parts and unrelated relationships intact.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RemovesOnlyRelationshipsToSelectedOrigin()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        var origin = SignaturePackageIndex.EnsureOrigin(package);
        var future = package.CreatePart(new("/future", UriKind.Relative), UnknownContentType);
        var futureRelationship = package.CreateRelationship(future.Uri, TargetMode.Internal, SignaturePackageIndex.OriginRelationshipType);
        var unrelated = package.CreateRelationship(origin.Uri, TargetMode.Internal, "urn:unrelated");
        _ = package.CreateRelationship(origin.Uri, TargetMode.Internal, SignaturePackageIndex.OriginRelationshipType);
        SignaturePackageIndex.RemoveOrigin(package, origin);
        List<PackageRelationship> relationships = [.. package.GetRelationshipsByType(SignaturePackageIndex.OriginRelationshipType)];
        await Assert.That(relationships.Count).IsEqualTo(1);
        await Assert.That(package.RelationshipExists(futureRelationship.Id)).IsTrue();
        await Assert.That(package.RelationshipExists(unrelated.Id)).IsTrue();
        await Assert.That(package.PartExists(future.Uri)).IsTrue();
    }

    /// <summary>An unreferenced part at the default name is never silently overwritten.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RejectsDefaultOriginNameCollision()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create);
        _ = package.CreatePart(SignaturePackageIndex.DefaultOriginUri, UnknownContentType);
        await Assert.That(() => SignaturePackageIndex.EnsureOrigin(package)).Throws<InvalidOperationException>();
    }
}
