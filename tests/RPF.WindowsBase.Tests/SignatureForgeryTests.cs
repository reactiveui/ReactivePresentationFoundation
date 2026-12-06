// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that edited, forged and rearranged package signatures are never accepted.</summary>
public sealed class SignatureForgeryTests
{
    /// <summary>The element that holds the package manifest and signature properties.</summary>
    private const string ObjectName = "Object";

    /// <summary>The attribute that names an element for references.</summary>
    private const string IdAttribute = "Id";

    /// <summary>The element that holds a digest algorithm.</summary>
    private const string DigestMethodName = "DigestMethod";

    /// <summary>The attribute that holds an algorithm URI.</summary>
    private const string AlgorithmAttribute = "Algorithm";

    /// <summary>The element that holds a reference.</summary>
    private const string ReferenceName = "Reference";

    /// <summary>An unsigned signature is accepted by the verifier before any edit.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task UneditedSignatureVerifies()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        await Assert.That(SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static _ => { })).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>A signature made with another key is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task WrongKeyIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        using var other = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        await using var stream = new MemoryStream(bytes);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        await Assert.That(signature.Verify(other)).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>A changed part is rejected, also when the part is only appended to.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChangedPartIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        await using var stream = new MemoryStream();
        stream.Write(bytes);
        stream.Position = 0;
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        await using (var output = package.GetPart(SignaturePackageTestSupport.PayloadUri).GetStream(FileMode.Append, FileAccess.Write))
        {
            output.Write(" "u8);
        }

        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.InvalidSignature);
    }

    /// <summary>A flipped signature value, digest value, or manifest digest is rejected.</summary>
    /// <param name="target">The element whose base64 content is changed.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments("SignatureValue")]
    [Arguments("DigestValue")]
    public async Task FlippedBase64ValueIsRejected(string target)
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, document =>
        {
            foreach (var element in SignaturePackageTestSupport.Select(document, target))
            {
                var data = Convert.FromBase64String(element.InnerText);
                data[0] ^= 1;
                element.InnerText = Convert.ToBase64String(data);
            }
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>Changing the digest algorithm of the manifest or the signed information is rejected.</summary>
    /// <param name="inManifest">Whether the manifest reference, rather than the SignedInfo reference, is changed.</param>
    /// <param name="replacement">The replacement algorithm URI.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(true, SignatureAlgorithms.Sha1)]
    [Arguments(true, SignatureAlgorithms.Sha512)]
    [Arguments(true, "urn:rpf:unregistered-digest")]
    [Arguments(false, SignatureAlgorithms.Sha1)]
    [Arguments(false, SignatureAlgorithms.Sha512)]
    [Arguments(false, "urn:rpf:unregistered-digest")]
    public async Task ChangedDigestAlgorithmIsRejected(bool inManifest, string replacement)
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, document =>
        {
            var methods = SignaturePackageTestSupport.Select(document, DigestMethodName);
            var method = inManifest ? methods[^1] : methods[0];
            method.SetAttribute(AlgorithmAttribute, replacement);
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A changed signature method is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChangedSignatureMethodIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document =>
            SignaturePackageTestSupport.Select(document, "SignatureMethod")[0].SetAttribute(AlgorithmAttribute, SignatureAlgorithms.RsaSha512));
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A signed relationship selection whose transform is removed is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MissingRelationshipTransformIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            await using (var writer = new StreamWriter(package.CreatePart(SignaturePackageTestSupport.PayloadUri, SignaturePackageTestSupport.PayloadContentType).GetStream()))
            {
                await writer.WriteAsync(SignaturePackageTestSupport.PayloadText);
            }

            _ = package.CreateRelationship(SignaturePackageTestSupport.PayloadUri, TargetMode.Internal, "urn:test:payload", "rPayload");
            var selector = new PackageRelationshipSelector(new("/", UriKind.Relative), PackageRelationshipSelectorType.Id, "rPayload");
            _ = new PackageDigitalSignatureManager(package).Sign([SignaturePackageTestSupport.PayloadUri], certificate, [selector]);
        }

        var bytes = stream.ToArray();
        await Assert.That(SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static _ => { })).IsEqualTo(VerifyResult.Success);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document =>
        {
            foreach (var transforms in SignaturePackageTestSupport.Select(document, "Transforms"))
            {
                _ = transforms.ParentNode!.RemoveChild(transforms);
            }
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A transform that OPC does not allow is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task UnsupportedTransformIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document =>
        {
            var reference = SignaturePackageTestSupport.Select(document, ReferenceName)[0];
            var transforms = document.CreateElement("Transforms", SignatureManifest.Namespace);
            var transform = document.CreateElement("Transform", SignatureManifest.Namespace);
            transform.SetAttribute(AlgorithmAttribute, "http://www.w3.org/2000/09/xmldsig#enveloped-signature");
            _ = transforms.AppendChild(transform);
            _ = reference.InsertBefore(transforms, reference.FirstChild);
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A second object with the package object identifier is rejected.</summary>
    /// <param name="nested">Whether the duplicate identifier is on an element nested in another object.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DuplicatePackageObjectIdentifierIsRejected(bool nested)
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, document =>
        {
            var original = SignaturePackageTestSupport.Select(document, ObjectName)[0];
            if (nested)
            {
                var wrapper = document.CreateElement(ObjectName, SignatureManifest.Namespace);
                wrapper.SetAttribute(IdAttribute, "wrapper");
                var marker = document.CreateElement("marker", SignatureManifest.Namespace);
                marker.SetAttribute(IdAttribute, SignatureXmlCodec.PackageObjectId);
                _ = wrapper.AppendChild(marker);
                _ = original.ParentNode!.AppendChild(wrapper);
                return;
            }

            _ = original.ParentNode!.AppendChild(original.CloneNode(true));
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>Moving the signed object into a wrapper, or replacing it with a forged object, is rejected.</summary>
    /// <param name="keepOriginalId">Whether the wrapped original keeps the package object identifier.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task WrappedPackageObjectIsRejected(bool keepOriginalId)
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, document =>
        {
            var original = SignaturePackageTestSupport.Select(document, ObjectName)[0];
            var parent = original.ParentNode!;
            var forged = (XmlElement)original.CloneNode(true);
            foreach (var digest in forged.GetElementsByTagName("DigestValue", SignatureManifest.Namespace))
            {
                ((XmlElement)digest).InnerText = Convert.ToBase64String(SHA256.HashData("forged"u8));
            }

            var wrapper = document.CreateElement(ObjectName, SignatureManifest.Namespace);
            wrapper.SetAttribute(IdAttribute, "wrapper");
            _ = parent.ReplaceChild(wrapper, original);
            if (!keepOriginalId)
            {
                original.SetAttribute(IdAttribute, "original");
            }

            _ = wrapper.AppendChild(original);
            _ = parent.AppendChild(forged);
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A package reference that selects an element other than the object of the signature is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PackageReferenceMustSelectTheSignatureObject()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document =>
        {
            var original = SignaturePackageTestSupport.Select(document, ObjectName)[0];
            var wrapper = document.CreateElement(ObjectName, SignatureManifest.Namespace);
            _ = original.ParentNode!.ReplaceChild(wrapper, original);
            _ = wrapper.AppendChild(original);
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
    }

    /// <summary>A signature part that is not a signature, or declares a document type, is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NonSignatureXmlIsRejected()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document => _ = document.RemoveChild(document.DocumentElement!));
        await Assert.That(edited).IsNull();
        await using var stream = new MemoryStream();
        stream.Write(bytes);
        stream.Position = 0;
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var part = new PackageDigitalSignatureManager(package).Signatures[0].SignaturePart;
        await using (var output = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            output.Write("<!DOCTYPE Signature [<!ENTITY x 'y'>]><Signature xmlns=\"http://www.w3.org/2000/09/xmldsig#\"/>"u8);
        }

        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        await Assert.That(() => signature.Verify(certificate)).Throws<XmlException>();
    }
}
