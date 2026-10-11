// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks signature behavior at relationship and XML stream boundaries against native WPF.</summary>
public sealed class SignatureStreamEdgeParityTests
{
    /// <summary>The XML media type used by the signed part.</summary>
    private const string XmlContentType = "application/xml";

    /// <summary>The disposable signing key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>An absent relationship part is covered by an empty selection.</summary>
    /// <returns>The assertion operation.</returns>
    [Test]
    public async Task EmptySelectionWithAbsentRelationshipPartVerifies()
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri("/payload.xml", UriKind.Relative);
        _ = package.CreatePart(uri, XmlContentType);
        var manager = new PackageDigitalSignatureManager(package);
        var selector = new PackageRelationshipSelector(uri, PackageRelationshipSelectorType.Type, "urn:test:absent");
        var signature = manager.Sign([], certificate, [selector]);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        package.Close();
        await using var persistedStream = new MemoryStream(stream.ToArray());
        using var persistedPackage = Package.Open(persistedStream, FileMode.Open, FileAccess.Read);
        var persistedManager = new PackageDigitalSignatureManager(persistedPackage);
        await Assert.That(persistedManager.Signatures[0].Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>Canonicalization includes processing instructions and optionally comments outside the root.</summary>
    /// <param name="comments">Whether the transform includes comments.</param>
    /// <param name="instruction">Whether tampering changes a processing instruction.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CanonicalizationCoversEntireXmlStream(bool comments, bool instruction)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri("/payload.xml", UriKind.Relative);
        var part = package.CreatePart(uri, XmlContentType);
        Write(part, "<?before original?><!--before original--><root>payload</root><!--after original--><?after original?>");
        var manager = new PackageDigitalSignatureManager(package);
        manager.TransformMapping[XmlContentType] = comments
            ? "http://www.w3.org/TR/2001/REC-xml-c14n-20010315#WithComments"
            : "http://www.w3.org/TR/2001/REC-xml-c14n-20010315";
        var signature = manager.Sign([uri], certificate);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        Write(part, instruction
            ? "<?before changed?><!--before original--><root>payload</root><!--after original--><?after changed?>"
            : "<?before original?><!--before changed--><root>payload</root><!--after changed--><?after original?>");
        await Assert.That(signature.Verify(certificate)).IsEqualTo(comments || instruction ? VerifyResult.InvalidSignature : VerifyResult.Success);
    }

    /// <summary>Creates a disposable signing certificate.</summary>
    /// <param name="rsa">The signing key.</param>
    /// <returns>The signing certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=SignatureStreamEdgeOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));
    }

    /// <summary>Replaces a signed part's XML stream.</summary>
    /// <param name="part">The part to update.</param>
    /// <param name="xml">The full XML document.</param>
    private static void Write(PackagePart part, string xml)
    {
        using var stream = part.GetStream(FileMode.Create, FileAccess.Write);
        stream.Write(Encoding.UTF8.GetBytes(xml));
    }
}
