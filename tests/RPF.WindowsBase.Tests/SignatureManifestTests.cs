// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Verifies the OPC manifest wire format and transform validation.</summary>
public sealed class SignatureManifestTests
{
    /// <summary>The number of independently selected relationship criteria.</summary>
    private const int SelectorCount = 2;

    /// <summary>The digest fields shared by well-formed reference fixtures.</summary>
    private const string ReferenceDigestSuffix = "<DigestMethod Algorithm='urn:digest'/><DigestValue>AQ==</DigestValue></Reference>";

    /// <summary>Part references authenticate the original content type and digest.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PartReferenceRoundTrips()
    {
        var document = new XmlDocument();
        var entry = new SignatureManifest.Entry(new Uri("/data.xml", UriKind.Relative), "application/xml; charset=utf-8", "urn:digest", [1], [], []);
        var xml = SignatureManifest.Serialize(document, [entry]);
        var parsed = SignatureManifest.Parse(xml)[0];
        await Assert.That(xml.FirstChild!.Attributes!["URI"]!.Value).IsEqualTo("/data.xml?ContentType=application/xml; charset=utf-8");
        await Assert.That(parsed.ContentType).IsEqualTo(entry.ContentType);
        await Assert.That(Convert.ToHexString(parsed.DigestValue)).IsEqualTo("01");
        await Assert.That(parsed.IsRelationshipEntry).IsFalse();
    }

    /// <summary>WPF writes empty manifests for custom-only signing but rejects them when parsed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EmptyManifestCanBeWrittenButCannotBeRead()
    {
        var manifest = SignatureManifest.Serialize(new(), []);
        await Assert.That(manifest.HasChildNodes).IsFalse();
        await Assert.That(() => SignatureManifest.Parse(manifest)).Throws<XmlException>();
    }

    /// <summary>Relationship URIs returned by the packaging helper can be bound directly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task HelperRelationshipUriCanBeSerialized()
    {
        var source = new Uri("/payload.xml", UriKind.Relative);
        var relationshipUri = PackUriHelper.GetRelationshipPartUri(source);
        var reference = SignatureManifest.CreateReferenceUri(relationshipUri, "application/vnd.openxmlformats-package.relationships+xml");
        await Assert.That(reference).IsEqualTo("/_rels/payload.xml.rels?ContentType=application/vnd.openxmlformats-package.relationships+xml");
    }

    /// <summary>Invalid package part names are rejected without normalization or repair.</summary>
    /// <param name="partName">The malformed package part name.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments("data.xml")]
    [Arguments("/a/../data.xml")]
    [Arguments("/a/./data.xml")]
    public async Task InvalidPartNamesThrow(string partName)
    {
        var document = Load($"<Reference URI='{partName}?ContentType=application/xml'><DigestMethod Algorithm='urn:digest'/><DigestValue>AQ==</DigestValue></Reference>");
        await Assert.That(() => SignatureManifest.Parse(document.DocumentElement!)).Throws<XmlException>();
    }

    /// <summary>Relationship selectors retain their source, kind and selection criteria.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RelationshipSelectorsRoundTrip()
    {
        var entry = new SignatureManifest.Entry(
            new Uri("/_rels/.rels", UriKind.Relative),
            "application/vnd.openxmlformats-package.relationships+xml",
            "urn:digest",
            [1],
            [SignatureManifest.RelationshipTransform, SignatureManifest.Canonicalization],
            [new(new Uri("/", UriKind.Relative), PackageRelationshipSelectorType.Id, "r1"), new(new Uri("/", UriKind.Relative), PackageRelationshipSelectorType.Type, "urn:test")]);
        var xml = SignatureManifest.Serialize(new(), [entry]);
        var parsed = SignatureManifest.Parse(xml)[0];
        await Assert.That(parsed.IsRelationshipEntry).IsTrue();
        await Assert.That(parsed.RelationshipSelectors.Count).IsEqualTo(SelectorCount);
        await Assert.That(parsed.RelationshipSelectors[0].SourceUri.OriginalString).IsEqualTo("/");
        await Assert.That(parsed.RelationshipSelectors[1].SelectionCriteria).IsEqualTo("urn:test");
        await Assert.That(xml.OuterXml.Contains("RelationshipsGroupReference", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Invalid reference structures are rejected rather than silently omitted.</summary>
    /// <param name="reference">The malformed reference fragment.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments("<Reference URI='/a.xml'><DigestMethod Algorithm='urn:digest'/><DigestValue>AQ==</DigestValue></Reference>")]
    [Arguments("<Reference URI='/a.xml?ContentType=application/xml'><DigestMethod Algorithm='urn:digest'/><DigestMethod Algorithm='urn:other'/><DigestValue>AQ==</DigestValue></Reference>")]
    [Arguments("<Reference URI='/a.xml?ContentType=application/xml'><DigestMethod Algorithm='urn:digest'/><DigestValue>bad!</DigestValue></Reference>")]
    [Arguments("<Reference URI='/a.xml?ContentType=application/xml'><Transforms/><DigestMethod Algorithm='urn:digest'/><DigestValue>AQ==</DigestValue></Reference>")]
    public async Task MalformedReferenceThrows(string reference)
    {
        var document = Load(reference);
        await Assert.That(() => SignatureManifest.Parse(document.DocumentElement!)).Throws<XmlException>();
    }

    /// <summary>Exclusive canonicalization is outside WPF's supported OPC transform set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task UnsupportedTransformThrows()
    {
        var document = Load("<Reference URI='/a.xml?ContentType=application/xml'>" +
            $"<Transforms><Transform Algorithm='http://www.w3.org/2001/10/xml-exc-c14n#'/></Transforms>{ReferenceDigestSuffix}");
        await Assert.That(() => SignatureManifest.Parse(document.DocumentElement!)).Throws<InvalidOperationException>();
    }

    /// <summary>WPF requires canonicalization transforms to use the empty-element XML form.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExplicitCanonicalizationEndTagThrows()
    {
        var document = Load("<Reference URI='/a.xml?ContentType=application/xml'><Transforms>" +
            $"<Transform Algorithm='{SignatureManifest.Canonicalization}'></Transform></Transforms>{ReferenceDigestSuffix}");
        await Assert.That(() => SignatureManifest.Parse(document.DocumentElement!)).Throws<XmlException>();
    }

    /// <summary>The relationship transform cannot terminate the chain or occur twice.</summary>
    /// <param name="duplicate">Whether to repeat the relationship transform.</param>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidRelationshipTransformChainThrows(bool duplicate)
    {
        const string transform = $"<Transform Algorithm='{SignatureManifest.RelationshipTransform}'><RelationshipReference xmlns='{SignatureManifest.OpcNamespace}' SourceId='r1'/></Transform>";
        var document = Load("<Reference URI='/_rels/.rels?ContentType=application/vnd.openxmlformats-package.relationships+xml'>" +
            "<Transforms>" + transform + (duplicate ? transform : string.Empty) + "</Transforms>" +
            ReferenceDigestSuffix);
        await Assert.That(() => SignatureManifest.Parse(document.DocumentElement!)).Throws<XmlException>();
    }

    /// <summary>Loads an isolated manifest XML document.</summary>
    /// <param name="reference">The reference.</param>
    /// <returns>The validated result.</returns>
    private static XmlDocument Load(string reference)
    {
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml($"<Manifest xmlns='{SignatureManifest.Namespace}'>{reference}</Manifest>");
        return document;
    }
}
