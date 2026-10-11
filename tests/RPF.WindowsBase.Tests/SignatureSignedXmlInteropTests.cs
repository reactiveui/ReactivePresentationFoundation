// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that the managed XML signature code and SignedXml of the test host accept each other's signatures.</summary>
[NotInParallel]
public sealed class SignatureSignedXmlInteropTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The size in bits of the test signing key.</summary>
    private const int KeySize = 2048;

    /// <summary>Packages signed by SignedXml verify, also when reflection and dynamic code are off.</summary>
    /// <param name="digest">The digest algorithm URI.</param>
    /// <param name="method">The RSA signature algorithm URI.</param>
    /// <param name="reflection">Whether reflection discovery is on.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(SignatureAlgorithms.Sha256, SignatureAlgorithms.RsaSha256, true)]
    [Arguments(SignatureAlgorithms.Sha256, SignatureAlgorithms.RsaSha256, false)]
    [Arguments(SignatureAlgorithms.Sha384, SignatureAlgorithms.RsaSha384, false)]
    [Arguments(SignatureAlgorithms.Sha512, SignatureAlgorithms.RsaSha512, false)]
    [Arguments(SignatureAlgorithms.Sha1, SignatureAlgorithms.RsaSha256, false)]
    public async Task SignedXmlPackageVerifies(string digest, string method, bool reflection)
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, reflection);
        try
        {
            using var certificate = SignaturePackageTestSupport.CreateCertificate();
            var bytes = SignaturePackageTestSupport.CreateSignedXmlPackage(certificate, digest, method);
            await using var stream = new MemoryStream(bytes);
            using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
            var manager = new PackageDigitalSignatureManager(package);
            await Assert.That(manager.Signatures.Count).IsEqualTo(1);
            var signature = manager.Signatures[0];
            await Assert.That(signature.SignedParts[0]).IsEqualTo(SignaturePackageTestSupport.PayloadUri);
            await Assert.That(signature.CertificateEmbeddingOption).IsEqualTo(CertificateEmbeddingOption.InSignaturePart);
            await Assert.That(signature.Verify()).IsEqualTo(VerifyResult.Success);
            await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A package signed by SignedXml is rejected after its part or its signature is changed.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SignedXmlPackageIsRejectedAfterChanges()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateSignedXmlPackage(certificate, SignatureAlgorithms.Sha256, SignatureAlgorithms.RsaSha256);
        await Assert.That(SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static _ => { })).IsEqualTo(VerifyResult.Success);
        var edited = SignaturePackageTestSupport.VerifyEdited(bytes, certificate, static document =>
        {
            var value = SignaturePackageTestSupport.Select(document, "SignatureValue")[0];
            var data = Convert.FromBase64String(value.InnerText);
            data[^1] ^= 1;
            value.InnerText = Convert.ToBase64String(data);
        });
        await Assert.That(edited).IsNotEqualTo(VerifyResult.Success);
        await using var stream = new MemoryStream();
        stream.Write(bytes);
        stream.Position = 0;
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        await using (var output = package.GetPart(SignaturePackageTestSupport.PayloadUri).GetStream(FileMode.Create, FileAccess.Write))
        {
            output.Write("changed"u8);
        }

        await Assert.That(signature.Verify()).IsEqualTo(VerifyResult.InvalidSignature);
    }

    /// <summary>Signatures written by the managed code are accepted by SignedXml, also with the signature certificate embedded.</summary>
    /// <param name="option">Where the certificate is embedded.</param>
    /// <returns>A task representing the test.</returns>
    [Test]
    [Arguments(CertificateEmbeddingOption.InSignaturePart)]
    [Arguments(CertificateEmbeddingOption.InCertificatePart)]
    public async Task ManagedSignatureIsAcceptedBySignedXml(CertificateEmbeddingOption option)
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate, option);
        await using var stream = new MemoryStream(bytes);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        var document = SignaturePackageTestSupport.ReadSignature(package);
        var verifier = new SignedXml(document);
        verifier.LoadXml(document.DocumentElement!);
        using var key = certificate.GetRSAPublicKey()!;
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
        document = SignaturePackageTestSupport.ReadSignature(package);
        SignaturePackageTestSupport.Select(document, "Value", SignatureManifest.OpcNamespace)[0].InnerText = "1999-01-01T00:00:00.0+00:00";
        verifier = new(document);
        verifier.LoadXml(document.DocumentElement!);
        await Assert.That(verifier.CheckSignature(key)).IsFalse();
    }

    /// <summary>Signatures over custom objects, comments and extended references are accepted by SignedXml and read back by the managed code.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ManagedSignatureWithCustomObjectsIsAcceptedBySignedXml()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            await using (var writer = new StreamWriter(package.CreatePart(SignaturePackageTestSupport.PayloadUri, SignaturePackageTestSupport.PayloadContentType).GetStream()))
            {
                await writer.WriteAsync(SignaturePackageTestSupport.PayloadText);
            }

            var xml = new XmlDocument { PreserveWhitespace = true };
            xml.LoadXml("<custom xmlns:p='urn:p' xml:lang='en' Id='c1'>text <p:a/><!--comment--> &amp; more</custom>");
            var data = new DataObject { Id = "customObject", Data = xml.ChildNodes };
            var withComments = new Reference("#customObject") { DigestMethod = SignatureAlgorithms.Sha256 };
            withComments.AddTransform(new XmlDsigC14NWithCommentsTransform());
            var xpointer = new Reference("#xpointer(id('customObject'))") { DigestMethod = SignatureAlgorithms.Sha512 };
            xpointer.AddTransform(new XmlDsigC14NWithCommentsTransform());
            var nested = new Reference("#c1") { DigestMethod = SignatureAlgorithms.Sha384 };
            _ = new PackageDigitalSignatureManager(package).Sign([SignaturePackageTestSupport.PayloadUri], certificate, null, "sigId", [data], [withComments, xpointer, nested]);
        }

        stream.Position = 0;
        using var reopened = Package.Open(stream, FileMode.Open, FileAccess.Read);
        var document = SignaturePackageTestSupport.ReadSignature(reopened);
        var verifier = new SignedXml(document);
        verifier.LoadXml(document.DocumentElement!);
        using var key = certificate.GetRSAPublicKey()!;
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
        var signature = new PackageDigitalSignatureManager(reopened).Signatures[0];
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>SignedXml signatures with an ancestor namespace context verify with the managed code and reject changes to the context.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SignedXmlSignatureWithInheritedContextVerifies()
    {
        using var key = RSA.Create(KeySize);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var signed = new SignedXml { SigningKey = key };
        signed.Signature.Id = "inherited";
        signed.SignedInfo!.SignatureMethod = SignatureAlgorithms.RsaSha256;
        signed.AddObject(SignaturePackageTestSupport.CreatePackageObject((XmlElement)document.DocumentElement!.FirstChild!, (XmlElement)document.DocumentElement.LastChild!));
        signed.AddReference(new($"#{SignatureXmlCodec.PackageObjectId}") { DigestMethod = SignatureAlgorithms.Sha256, Type = $"{SignatureManifest.Namespace}Object" });
        signed.ComputeSignature();
        await using var original = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(signed.GetXml().OuterXml));
        await Assert.That(SignatureXmlCodec.Verify(SignatureXmlCodec.Parse(original), key)).IsTrue();
        var envelope = new XmlDocument { PreserveWhitespace = true };
        envelope.LoadXml(signed.GetXml().OuterXml);
        envelope.DocumentElement!.SetAttribute("xmlns:extra", "urn:extra");
        envelope.DocumentElement.SetAttribute("xml:lang", "en");
        await using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(envelope.OuterXml));
        var parsed = SignatureXmlCodec.Parse(stream);
        var checker = new SignedXml(envelope);
        checker.LoadXml(envelope.DocumentElement);
        await Assert.That(checker.CheckSignature(key)).IsFalse();
        await Assert.That(SignatureXmlCodec.Verify(parsed, key)).IsFalse();
    }
}
