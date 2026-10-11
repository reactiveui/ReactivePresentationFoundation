// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Public boundary behavior verified against the WPF 10.0.13 native oracle.</summary>
public sealed class SignatureValidationBoundaryParityTests
{
    /// <summary>The disposable RSA signing key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>The signed payload part path.</summary>
    private const string PayloadPath = "/payload.txt";

    /// <summary>The original payload media type.</summary>
    private const string PayloadContentType = "text/plain";

    /// <summary>The unchanged signed payload bytes.</summary>
    private const string PayloadText = "payload";

    /// <summary>Verifies validation failures preserve their public argument names.</summary>
    /// <param name="scenario">The invalid signing request.</param>
    /// <param name="parameter">The parameter rejected by WPF.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments("missing", "parts")]
    [Arguments("identifier", "signatureId")]
    [Arguments("reservedObject", "signatureObjects")]
    public async Task InvalidSigningRequestReportsParameter(string scenario, string parameter)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var manager = new PackageDigitalSignatureManager(package);
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml("<payload/>");
        var signatureObject = new DataObject { Id = "idPackageObject", Data = document.ChildNodes };
        var exception = await Assert.That(() => scenario switch
        {
            "missing" => manager.Sign([new Uri("/absent", UriKind.Relative)], certificate),
            "identifier" => manager.Sign([uri], certificate, [], "1 invalid"),
            _ => manager.Sign([uri], certificate, [], "sig", [signatureObject], []),
        }).Throws<ArgumentException>();
        await Assert.That(exception!.ParamName).IsEqualTo(parameter);
        await Assert.That(manager.IsSigned).IsFalse();
    }

    /// <summary>Manifest verification distinguishes missing parts from changed content types.</summary>
    /// <param name="delete">Whether the signed payload is deleted instead of recreated.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ManifestDetectsMissingPartAndChangedContentType(bool delete)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        Write(package.CreatePart(uri, PayloadContentType), PayloadText);
        var manager = new PackageDigitalSignatureManager(package);
        var signature = manager.Sign([uri], certificate);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        package.DeletePart(uri);
        if (!delete)
        {
            Write(package.CreatePart(uri, "application/octet-stream"), PayloadText);
        }

        var expected = delete ? VerifyResult.ReferenceNotFound : VerifyResult.InvalidSignature;
        await Assert.That(signature.Verify(certificate)).IsEqualTo(expected);
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(expected);
    }

    /// <summary>Malformed persisted signature data is rejected by both metadata and verification.</summary>
    /// <param name="scenario">The malformed XML mutation.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments("time")]
    [Arguments("xml")]
    [Arguments("duplicateObject")]
    public async Task MalformedSignatureRejectsMetadataAndVerification(string scenario)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        Write(package.CreatePart(uri, PayloadContentType), PayloadText);
        var signature = new PackageDigitalSignatureManager(package).Sign([uri], certificate);
        var document = new XmlDocument { XmlResolver = null };
        await using (var input = signature.SignaturePart.GetStream())
        {
            document.Load(input);
        }

        var namespaces = new XmlNamespaceManager(document.NameTable);
        namespaces.AddNamespace("p", "http://schemas.openxmlformats.org/package/2006/digital-signature");
        namespaces.AddNamespace("d", SignedXml.XmlDsigNamespaceUrl);
        if (scenario == "time")
        {
            document.SelectSingleNode("//p:SignatureTime/p:Value", namespaces)!.InnerText = "invalid";
        }
        else if (scenario == "duplicateObject")
        {
            var signatureObject = document.SelectSingleNode("//d:Object", namespaces)!;
            _ = document.DocumentElement!.AppendChild(signatureObject.CloneNode(true));
        }

        if (scenario == "xml")
        {
            Write(signature.SignaturePart, "<broken");
        }
        else
        {
            await using var output = signature.SignaturePart.GetStream(FileMode.Create, FileAccess.Write);
            document.Save(output);
        }

        var fresh = new PackageDigitalSignatureManager(package).Signatures[0];
        await Assert.That(() => fresh.SigningTime).Throws<XmlException>();
        await Assert.That(() => fresh.Verify(certificate)).Throws<XmlException>();
    }

    /// <summary>A persisted read-only package rejects manager and signature mutations.</summary>
    /// <returns>The assertion operation.</returns>
    [Test]
    public async Task ReadOnlyPackageRejectsSigningRemovalAndSignatureReplacement()
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        var uri = new Uri(PayloadPath, UriKind.Relative);
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            Write(package.CreatePart(uri, PayloadContentType), PayloadText);
            _ = new PackageDigitalSignatureManager(package).Sign([uri], certificate);
        }

        await using var input = new MemoryStream(stream.ToArray());
        using var readOnly = Package.Open(input, FileMode.Open, FileAccess.Read);
        var manager = new PackageDigitalSignatureManager(readOnly);
        var signature = manager.Signatures[0];
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(() => manager.Sign([uri], certificate)).Throws<InvalidOperationException>();
        await Assert.That(() => manager.RemoveAllSignatures()).Throws<InvalidOperationException>();
        var replacement = signature.Signature;
        await Assert.That(() => signature.Signature = replacement).Throws<IOException>();
        await Assert.That(manager.Signatures.Count).IsEqualTo(1);
    }

    /// <summary>Creates a disposable signing certificate.</summary>
    /// <param name="rsa">The disposable signing key.</param>
    /// <returns>The signing certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa) =>
        new CertificateRequest("CN=SignatureValidationBoundaryOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
            .CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));

    /// <summary>Replaces the bytes of a package part.</summary>
    /// <param name="part">The destination part.</param>
    /// <param name="text">The replacement content.</param>
    private static void Write(PackagePart part, string text)
    {
        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        stream.Write(Encoding.UTF8.GetBytes(text));
    }
}
