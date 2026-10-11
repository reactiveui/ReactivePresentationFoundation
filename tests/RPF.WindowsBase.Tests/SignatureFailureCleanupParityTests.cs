// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks failed signing and removal against native WPF 10.0.13.</summary>
public sealed class SignatureFailureCleanupParityTests
{
    /// <summary>The disposable signing key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>A late custom-reference failure restores the preexisting signature and package parts.</summary>
    /// <param name="existing">Whether the package already has a valid signature.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnresolvedCustomReferencePreservesPackage(bool existing)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri("/payload.bin", UriKind.Relative);
        _ = package.CreatePart(uri, "application/octet-stream");
        var manager = new PackageDigitalSignatureManager(package);
        var signature = existing ? manager.Sign([uri], certificate) : null;
        var before = Snapshot(package);

        await Assert.That(() => manager.Sign([uri], certificate, null, "failed", null, [new Reference("#absent")]))
            .Throws<CryptographicException>();
        await Assert.That(Snapshot(package)).IsEqualTo(before);
        await Assert.That(manager.IsSigned).IsEqualTo(existing);
        await Assert.That(manager.Signatures.Count).IsEqualTo(existing ? 1 : 0);
        if (signature is not null)
        {
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(manager.GetSignature(signature.SignaturePart.Uri)).IsSameReferenceAs(signature);
        }

        package.Close();
        await using var reopenedStream = new MemoryStream(stream.ToArray());
        using var reopenedPackage = Package.Open(reopenedStream, FileMode.Open, FileAccess.Read);
        var reopened = new PackageDigitalSignatureManager(reopenedPackage);
        await Assert.That(reopened.Signatures.Count).IsEqualTo(existing ? 1 : 0);
        if (!existing)
        {
            return;
        }

        await Assert.That(reopened.Signatures[0].Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>Removal invalidates a retained signature while allowing payload mutation and signing again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedSignatureRejectsVerificationAndPackageCanBeSignedAgain()
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri("/payload.bin", UriKind.Relative);
        var part = package.CreatePart(uri, "application/octet-stream");
        var manager = new PackageDigitalSignatureManager(package);
        var signature = manager.Sign([uri], certificate);
        var signatureUri = signature.SignaturePart.Uri;
        manager.RemoveSignature(signatureUri);
        await Assert.That(manager.IsSigned).IsFalse();
        await Assert.That(manager.Signatures.Count).IsEqualTo(0);
        await Assert.That(package.PartExists(signatureUri)).IsFalse();
        await Assert.That(() => signature.Verify(certificate)).Throws<InvalidOperationException>();
        await using (var payload = part.GetStream(FileMode.Create, FileAccess.Write))
        {
            payload.WriteByte(1);
        }

        var replacement = manager.Sign([uri], certificate);
        await Assert.That(replacement.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(manager.Signatures.Count).IsEqualTo(1);
    }

    /// <summary>Captures all package part names in stable order.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The names.</returns>
    private static string Snapshot(Package package)
    {
        var names = new List<string>();
        foreach (var part in package.GetParts())
        {
            names.Add(part.Uri.OriginalString);
        }

        names.Sort(StringComparer.Ordinal);
        return string.Join("|", names);
    }

    /// <summary>Creates a disposable signing certificate.</summary>
    /// <param name="rsa">The private key.</param>
    /// <returns>The certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=SignatureFailureCleanupOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));
    }
}
