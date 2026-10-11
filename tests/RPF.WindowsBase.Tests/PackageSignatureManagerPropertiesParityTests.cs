// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks certificate, time format and signature origin behavior against WPF.</summary>
public sealed class PackageSignatureManagerPropertiesParityTests
{
    /// <summary>The disposable RSA signing key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>Checks certificate verification against an independently built chain.</summary>
    /// <returns>The assertion operation.</returns>
    [Test]
    public async Task VerifyCertificateReturnsCombinedChainStatus()
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        using var chain = new X509Chain();
        _ = chain.Build(certificate);
        var expected = X509ChainStatusFlags.NoError;
        foreach (var status in chain.ChainStatus)
        {
            expected |= status.Status;
        }

        await Assert.That(PackageDigitalSignatureManager.VerifyCertificate(certificate)).IsEqualTo(expected);
        await Assert.That(static () => PackageDigitalSignatureManager.VerifyCertificate(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks all supported OPC signing time formats and failed assignments.</summary>
    /// <param name="format">The supported format.</param>
    /// <returns>The assertion operation.</returns>
    [Test]
    [Arguments("YYYY")]
    [Arguments("YYYY-MM")]
    [Arguments("YYYY-MM-DD")]
    [Arguments("YYYY-MM-DDThh:mmTZD")]
    [Arguments("YYYY-MM-DDThh:mm:ssTZD")]
    [Arguments("YYYY-MM-DDThh:mm:ss.sTZD")]
    public async Task TimeFormatRetainsValidValueAfterInvalidAssignments(string format)
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package) { TimeFormat = format };
        await Assert.That(manager.TimeFormat).IsEqualTo(format);
        await Assert.That(() => manager.TimeFormat = "invalid").Throws<FormatException>();
        await Assert.That(manager.TimeFormat).IsEqualTo(format);
        await Assert.That(() => manager.TimeFormat = null!).Throws<ArgumentNullException>();
        await Assert.That(manager.TimeFormat).IsEqualTo(format);
    }

    /// <summary>Checks origin and signature media type throughout the signing lifecycle.</summary>
    /// <returns>The assertion operation.</returns>
    [Test]
    public async Task SignatureOriginAndTypeReflectSigningAndRemoval()
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var payload = new Uri("/payload.txt", UriKind.Relative);
        _ = package.CreatePart(payload, "text/plain");
        var manager = new PackageDigitalSignatureManager(package);
        var origin = new Uri("/package/services/digital-signature/origin.psdsor", UriKind.Relative);
        await Assert.That(manager.SignatureOrigin).IsEqualTo(origin);
        await Assert.That(package.PartExists(origin)).IsFalse();
        var signature = manager.Sign([payload], certificate);
        await Assert.That(manager.SignatureOrigin).IsEqualTo(origin);
        await Assert.That(package.PartExists(origin)).IsTrue();
        await Assert.That(signature.SignatureType).IsEqualTo("application/vnd.openxmlformats-package.digital-signature-xmlsignature+xml");
        await Assert.That(signature.SignaturePart.ContentType).IsEqualTo(signature.SignatureType);
        manager.RemoveSignature(signature.SignaturePart.Uri);
        await Assert.That(manager.SignatureOrigin).IsEqualTo(origin);
        await Assert.That(package.PartExists(origin)).IsFalse();
    }

    /// <summary>Creates a disposable self-signed certificate.</summary>
    /// <param name="rsa">The signing key.</param>
    /// <returns>The signing certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=Signature Properties Oracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
    }
}
