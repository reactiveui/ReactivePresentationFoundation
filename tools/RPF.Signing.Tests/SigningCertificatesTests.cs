// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.Signing.Tests;

/// <summary>Exercises the release author fingerprint and validity policy.</summary>
public sealed class SigningCertificatesTests
{
    /// <summary>The RSA fixture key size in bits.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>The start of the expired fixture validity window in days.</summary>
    private const int ExpiredStartDays = -2;

    /// <summary>Accepts the configured fingerprint and rejects a different author.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidateRequiresPinnedAuthor()
    {
        using var provider = new FixtureSigningProvider();
        using var other = new FixtureSigningProvider();
        var author = await provider.GetCertificateAsync(CancellationToken.None);
        var wrongAuthor = await other.GetCertificateAsync(CancellationToken.None);
        var fingerprint = author.Certificate.GetCertHashString(HashAlgorithmName.SHA256);
        SigningCertificates.Validate(author.Certificate, fingerprint);
        await Assert.That(() => SigningCertificates.Validate(wrongAuthor.Certificate, fingerprint)).Throws<CryptographicException>();
    }

    /// <summary>Rejects a malformed fingerprint instead of accepting a truncated hash.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ValidateRejectsTruncatedFingerprint()
    {
        using var provider = new FixtureSigningProvider();
        var author = await provider.GetCertificateAsync(CancellationToken.None);
        await Assert.That(() => SigningCertificates.Validate(author.Certificate, "AA")).Throws<CryptographicException>();
    }

    /// <summary>Rejects an expired author despite a matching fingerprint.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ValidateRejectsExpiredCertificate()
    {
        using var key = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=Expired fixture", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(ExpiredStartDays), now.AddDays(-1));
        await Assert.That(() => SigningCertificates.Validate(certificate, certificate.GetCertHashString(HashAlgorithmName.SHA256))).Throws<CryptographicException>();
    }
}
