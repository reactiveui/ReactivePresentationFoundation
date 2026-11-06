// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks certificate part persistence, sharing and malformed relationships.</summary>
public class SignatureCertificateStoreTests
{
    /// <summary>The test signature content type.</summary>
    private const string SignatureContentType = "application/xml";

    /// <summary>The common test signature URI.</summary>
    private const string SignaturePath = "/signature.xml";

    /// <summary>The RSA test key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>Signatures reuse a DER certificate and retain it until the last signature is removed.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task EmbeddedCertificateIsSharedAndRemovedWithLastSignature()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=RPF certificate storage", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var first = package.CreatePart(new("/first.psdsxs", UriKind.Relative), SignatureContentType);
        var second = package.CreatePart(new("/second.psdsxs", UriKind.Relative), SignatureContentType);
        var part = SignatureCertificateStore.Embed(package, first, certificate);
        var certificateUri = part.Uri;
        var reused = SignatureCertificateStore.Embed(package, second, certificate);
        await Assert.That(reused.Uri).IsEqualTo(part.Uri);
        await Assert.That(part.Uri.OriginalString).IsEqualTo($"/package/services/digital-signature/certificate/{certificate.SerialNumber}.cer");
        await Assert.That(part.ContentType).IsEqualTo(SignatureCertificateStore.ContentType);
        using var read = SignatureCertificateStore.Read(package, first);
        await Assert.That(read!.RawData).IsEquivalentTo(certificate.RawData);
        await Assert.That(read.HasPrivateKey).IsFalse();
        SignatureCertificateStore.Remove(package, first, [first, second]);
        await Assert.That(package.PartExists(part.Uri)).IsTrue();
        package.DeletePart(first.Uri);
        SignatureCertificateStore.Remove(package, second, [second]);
        await Assert.That(package.PartExists(certificateUri)).IsFalse();
    }

    /// <summary>Missing links are skipped and an empty existing certificate is accepted.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MissingTargetIsSkippedAndEmptyCertificateReturnsNull()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var signature = package.CreatePart(new(SignaturePath, UriKind.Relative), SignatureContentType);
        await Assert.That(SignatureCertificateStore.Read(package, signature)).IsNull();
        _ = signature.CreateRelationship(new("/missing.cer", UriKind.Relative), TargetMode.Internal, SignatureCertificateStore.RelationshipType);
        var empty = package.CreatePart(new("/empty.cer", UriKind.Relative), SignatureCertificateStore.ContentType);
        _ = signature.CreateRelationship(empty.Uri, TargetMode.Internal, SignatureCertificateStore.RelationshipType);
        await Assert.That(SignatureCertificateStore.FindPart(package, signature)).IsSameReferenceAs(empty);
        await Assert.That(SignatureCertificateStore.Read(package, signature)).IsNull();
    }

    /// <summary>External certificate links are corrupt for reads and individual removal.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExternalCertificateRelationshipIsRejected()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var signature = package.CreatePart(new(SignaturePath, UriKind.Relative), SignatureContentType);
        _ = signature.CreateRelationship(new("https://example.test/certificate.cer"), TargetMode.External, SignatureCertificateStore.RelationshipType);
        await Assert.That(() => SignatureCertificateStore.Read(package, signature)).Throws<FileFormatException>();
        await Assert.That(() => SignatureCertificateStore.Remove(package, signature, [signature])).Throws<FileFormatException>();
    }

    /// <summary>Wrong certificate media types and oversized certificate streams are rejected.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task InvalidContentTypeAndOversizedCertificateAreRejected()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var signature = package.CreatePart(new(SignaturePath, UriKind.Relative), SignatureContentType);
        var certificateUri = new Uri("/certificate.cer", UriKind.Relative);
        _ = package.CreatePart(certificateUri, "application/octet-stream");
        _ = signature.CreateRelationship(certificateUri, TargetMode.Internal, SignatureCertificateStore.RelationshipType);
        await Assert.That(() => SignatureCertificateStore.Read(package, signature)).Throws<FileFormatException>();
        package.DeletePart(certificateUri);
        var part = package.CreatePart(certificateUri, SignatureCertificateStore.ContentType);
        await using (var output = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            output.Write(new byte[0x40001]);
        }

        await Assert.That(() => SignatureCertificateStore.Read(package, signature)).Throws<FileFormatException>();
    }
}
