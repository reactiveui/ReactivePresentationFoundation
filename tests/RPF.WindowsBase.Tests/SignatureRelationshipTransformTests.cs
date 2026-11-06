// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the relationship bytes covered by an OPC signature.</summary>
public sealed class SignatureRelationshipTransformTests
{
    /// <summary>The canonical root opening element.</summary>
    private const string OpeningElement = "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">";

    /// <summary>The canonical root closing element.</summary>
    private const string ClosingElement = "</Relationships>";

    /// <summary>The relationship type selected by the test fixture.</summary>
    private const string ChosenType = "urn:test:chosen";

    /// <summary>Selectors union by ID and sort ordinally while preserving original targets.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task SelectionUnionUsesOrdinalIdsAndCanonicalAttributes()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        _ = package.CreateRelationship(new("https://example.test/a%2fb?x=1&y=2", UriKind.Absolute), TargetMode.External, ChosenType, "r2");
        _ = package.CreateRelationship(new("payload.txt", UriKind.Relative), TargetMode.Internal, ChosenType, "r10");
        _ = package.CreateRelationship(new("ignored.txt", UriKind.Relative), TargetMode.Internal, "urn:test:ignored", "r1");
        PackageRelationshipSelector[] selectors =
        [
            new(new Uri("/", UriKind.Relative), PackageRelationshipSelectorType.Type, ChosenType),
            new(new Uri("/", UriKind.Relative), PackageRelationshipSelectorType.Id, "r2"),
        ];
        var canonical = Encoding.UTF8.GetString(SignatureRelationshipTransform.Transform(package, selectors, false));
        await Assert.That(canonical).IsEqualTo(OpeningElement
            + "<Relationship Id=\"r10\" Target=\"payload.txt\" TargetMode=\"Internal\" Type=\"urn:test:chosen\"></Relationship>"
            + "<Relationship Id=\"r2\" Target=\"https://example.test/a%2fb?x=1&amp;y=2\" TargetMode=\"External\" Type=\"urn:test:chosen\"></Relationship>"
            + ClosingElement);
        var withComments = Convert.ToHexString(SignatureRelationshipTransform.Transform(package, selectors, true));
        await Assert.That(withComments).IsEqualTo(Convert.ToHexString(SignatureRelationshipTransform.Transform(package, selectors, false)));
    }

    /// <summary>A part source selects only its own relationships; missing IDs produce an empty document.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task PartSourceAndMissingIdAreRespected()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var source = new Uri("/source.xml", UriKind.Relative);
        var part = package.CreatePart(source, "application/xml");
        _ = part.CreateRelationship(new("child.xml", UriKind.Relative), TargetMode.Internal, "urn:test:child", "partId");
        _ = package.CreateRelationship(new("root.xml", UriKind.Relative), TargetMode.Internal, "urn:test:child", "rootId");
        var selected = SignatureRelationshipTransform.Transform(package, [new(source, PackageRelationshipSelectorType.Id, "partId")], false);
        await Assert.That(Encoding.UTF8.GetString(selected)).IsEqualTo(OpeningElement
            + "<Relationship Id=\"partId\" Target=\"child.xml\" TargetMode=\"Internal\" Type=\"urn:test:child\"></Relationship>"
            + ClosingElement);
        var missing = SignatureRelationshipTransform.Transform(package, [new(source, PackageRelationshipSelectorType.Id, "missing")], false);
        await Assert.That(Encoding.UTF8.GetString(missing)).IsEqualTo(OpeningElement
            + ClosingElement);
    }
}
