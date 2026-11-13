// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Windows.Xps.Packaging;

namespace RPF.Printing.Tests;

/// <summary>Tests signing XPS documents and reading their signatures.</summary>
public sealed class XpsDigitalSignatureTests
{
    /// <summary>The namespace of fixed page markup.</summary>
    private const string XpsNamespace = "http://schemas.microsoft.com/xps/2005/06";

    /// <summary>The markup compatibility namespace.</summary>
    private const string CompatibilityNamespace = "http://schemas.openxmlformats.org/markup-compatibility/2006";

    /// <summary>The size of the test signing key in bits.</summary>
    private const int KeySize = 2048;

    /// <summary>The number of days the test certificate is valid.</summary>
    private const int ValidDays = 30;

    /// <summary>Verifies a signature over the document content is created, verified, listed and read back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SignatureCoversTheDocumentAndVerifies()
    {
        using var key = RSA.Create(KeySize);
        using var certificate = CreateCertificate(key);
        var id = Guid.NewGuid();
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            using var document = new XpsDocument(package);
            WriteDocument(document, XpsNamespace);
            var signature = document.SignDigitally(certificate, true, XpsDigSigPartAlteringRestrictions.None, id);

            await Assert.That(signature.Id).IsEqualTo(id);
            await Assert.That(signature.IsCertificateAvailable).IsTrue();
            await Assert.That(signature.Verify()).IsEqualTo(VerifyResult.Success);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(signature.SignedDocumentSequence).IsNotNull();
            await Assert.That(signature.SignatureValue.Length).IsGreaterThan(0);
            await Assert.That(signature.SignatureType).IsNotEmpty();
            await Assert.That(signature.DocumentPropertiesRestricted).IsFalse();
            await Assert.That(signature.SignatureOriginRestricted).IsFalse();
            await Assert.That(document.Signatures.Count).IsEqualTo(1);
            await Assert.That(static () => XpsDigitalSignatureTestsAccess.SignWithoutCertificate()).Throws<ArgumentNullException>();
        }

        using var readPackage = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        using var read = new XpsDocument(readPackage);
        var signatures = read.Signatures;
        var readSignature = signatures[0];

        await Assert.That(signatures.Count).IsEqualTo(1);
        await Assert.That(readSignature.Id).IsEqualTo(id);
        await Assert.That(readSignature.Verify()).IsEqualTo(VerifyResult.Success);
        await Assert.That(readSignature.SignerCertificate.Subject).IsEqualTo(certificate.Subject);
        await Assert.That(readSignature.SigningTime.Year).IsGreaterThanOrEqualTo(TimeProvider.System.GetUtcNow().Year - 1);
        read.RemoveSignature(readSignature);
        await Assert.That(read.Signatures.Count).IsEqualTo(0);
        await Assert.That(() => read.RemoveSignature(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the restrictions decide whether the signature covers the core properties and the signature origin.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RestrictionsExtendWhatIsSigned()
    {
        using var key = RSA.Create(KeySize);
        using var certificate = CreateCertificate(key);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        document.CoreDocumentProperties.Title = "Signed";
        WriteDocument(document, XpsNamespace);
        var signature = document.SignDigitally(certificate, false, XpsDigSigPartAlteringRestrictions.CoreMetadata | XpsDigSigPartAlteringRestrictions.SignatureOrigin);

        await Assert.That(signature.Id).IsNull();
        await Assert.That(signature.IsCertificateAvailable).IsFalse();
        await Assert.That(signature.DocumentPropertiesRestricted).IsTrue();
        await Assert.That(signature.SignatureOriginRestricted).IsTrue();
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>Verifies a document that uses markup compatibility is only signed when the policy check is skipped.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SigningPolicyRejectsMarkupCompatibility()
    {
        using var key = RSA.Create(KeySize);
        using var certificate = CreateCertificate(key);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        WriteDocument(document, CompatibilityNamespace);

        await Assert.That(() => document.SignDigitally(certificate, true, XpsDigSigPartAlteringRestrictions.None)).Throws<InvalidOperationException>();
        await Assert.That(document.SignDigitally(certificate, true, XpsDigSigPartAlteringRestrictions.None, Guid.NewGuid(), false)).IsNotNull();
    }

    /// <summary>Creates a self-signed certificate for a key.</summary>
    /// <param name="key">The signing key.</param>
    /// <returns>The certificate with its private key.</returns>
    private static X509Certificate2 CreateCertificate(RSA key)
    {
        var request = new CertificateRequest("CN=RPF XPS test signer", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(ValidDays));
    }

    /// <summary>Writes a one-page document whose page root element is in a given namespace.</summary>
    /// <param name="document">The document to write to.</param>
    /// <param name="pageNamespace">The namespace of the page root element.</param>
    private static void WriteDocument(XpsDocument document, string pageNamespace)
    {
        var sequence = document.AddFixedDocumentSequence();
        var fixedDocument = sequence.AddFixedDocument();
        var page = fixedDocument.AddFixedPage();
        page.XmlWriter.WriteStartElement("FixedPage", pageNamespace);
        page.XmlWriter.WriteEndElement();
        page.Commit();
        fixedDocument.Commit();
        sequence.Commit();
    }

    /// <summary>Holds the signing call that is expected to fail before it touches a package.</summary>
    private static class XpsDigitalSignatureTestsAccess
    {
        /// <summary>Signs an empty in-memory document without a certificate.</summary>
        internal static void SignWithoutCertificate()
        {
            using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            using var document = new XpsDocument(package);
            _ = document.SignDigitally(null!, true, XpsDigSigPartAlteringRestrictions.None);
        }
    }
}
