// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks countersignature references against the native WPF oracle.</summary>
public sealed class PackageCountersignTests
{
    /// <summary>The test key size.</summary>
    private const int KeySize = 2048;

    /// <summary>The initial signature count.</summary>
    private const int OriginalSignatureCount = 2;

    /// <summary>The count after countersigning.</summary>
    private const int TotalSignatureCount = 3;

    /// <summary>The payload part name.</summary>
    private const string PayloadPath = "/payload.txt";

    /// <summary>The payload content type.</summary>
    private const string PayloadContentType = "text/plain";

    /// <summary>Signs every existing signature, or an explicitly selected signature.</summary>
    /// <param name="selectOne">Whether only the first signature is selected.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CountersignReferencesExistingSignatures(bool selectOne)
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var manager = new PackageDigitalSignatureManager(package);
        var first = manager.Sign([uri], certificate);
        var second = manager.Sign([uri], certificate);
        var counter = selectOne ? manager.Countersign(certificate, [first.SignaturePart.Uri]) : manager.Countersign(certificate);
        await Assert.That(manager.Signatures.Count).IsEqualTo(TotalSignatureCount);
        await Assert.That(counter.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(counter.SignedParts.Count).IsEqualTo(selectOne ? 1 : OriginalSignatureCount);
        await Assert.That(counter.SignedParts.Contains(first.SignaturePart.Uri)).IsTrue();
        await Assert.That(counter.SignedParts.Contains(second.SignaturePart.Uri)).IsEqualTo(!selectOne);
        manager.RemoveSignature(second.SignaturePart.Uri);
        await Assert.That(counter.Verify(certificate)).IsEqualTo(selectOne ? VerifyResult.Success : VerifyResult.ReferenceNotFound);
        manager.RemoveSignature(first.SignaturePart.Uri);
        await Assert.That(counter.Verify(certificate)).IsEqualTo(VerifyResult.ReferenceNotFound);
    }

    /// <summary>Changing a signed signature part invalidates its countersignature.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CountersignDetectsSignaturePartTampering()
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var manager = new PackageDigitalSignatureManager(package);
        var first = manager.Sign([uri], certificate);
        var counter = manager.Countersign(certificate);
        var xml = new System.Xml.XmlDocument { PreserveWhitespace = true };
        await using (var input = first.SignaturePart.GetStream(FileMode.Open, FileAccess.Read))
        {
            xml.Load(input);
        }

        xml.DocumentElement!.SetAttribute("tampered", "true");
        await using (var output = first.SignaturePart.GetStream(FileMode.Create, FileAccess.Write))
        {
            xml.Save(output);
        }

        await Assert.That(counter.Verify(certificate)).IsEqualTo(VerifyResult.InvalidSignature);
    }

    /// <summary>Unsigned packages reject countersigning before opening a certificate dialog.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnsignedPackageRejectsCountersigning()
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(() => manager.Countersign()).Throws<InvalidOperationException>();
        await Assert.That(() => manager.Countersign(certificate)).Throws<InvalidOperationException>();
        await Assert.That(() => manager.Countersign(certificate, [])).Throws<InvalidOperationException>();
        await Assert.That(() => manager.Countersign(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.Countersign(certificate, null!)).Throws<ArgumentNullException>();
        await Assert.That(manager.IsSigned).IsFalse();
    }

    /// <summary>Invalid reference selections leave the signature collection unchanged.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CountersignRejectsNonSignatureParts()
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var manager = new PackageDigitalSignatureManager(package);
        _ = manager.Sign([uri], certificate);
        await Assert.That(() => manager.Countersign(certificate, [uri])).Throws<ArgumentException>();
        await Assert.That(() => manager.Countersign(certificate, [new Uri("/absent", UriKind.Relative)])).Throws<InvalidOperationException>();
        await Assert.That(() => manager.Countersign(certificate, [null!])).Throws<ArgumentException>();
        await Assert.That(() => manager.Countersign(certificate, [new Uri("https://example.invalid/signature")])).Throws<ArgumentException>();
        await Assert.That(manager.Signatures.Count).IsEqualTo(1);
    }

    /// <summary>Creates a disposable certificate for the supplied test key.</summary>
    /// <param name="rsa">The test private key.</param>
    /// <returns>The self-signed test certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=Disposable countersign test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
    }
}
