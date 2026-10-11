// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using SafeSign.Signing;

namespace RPF.Signing;

/// <summary>Provides an ephemeral key for credential-free signature format checks.</summary>
internal sealed class FixtureSigningProvider : ISigningProvider, IDisposable
{
    /// <summary>The local fixture RSA key.</summary>
    private readonly RSA _key = RSA.Create(2048);

    /// <summary>The short-lived fixture certificate.</summary>
    private readonly X509Certificate2 _certificate;

    /// <summary>Initializes a new instance of the <see cref="FixtureSigningProvider"/> class.</summary>
    internal FixtureSigningProvider()
    {
        var request = new CertificateRequest("CN=RPF signing runtime fixture", _key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        _certificate = request.CreateSelfSigned(now.AddMinutes(-1), now.AddDays(1));
    }

    /// <inheritdoc/>
    public string Name => "fixture";

    /// <inheritdoc/>
    public ValueTask<SigningCertificate> GetCertificateAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new SigningCertificate(_certificate, []));
    }

    /// <inheritdoc/>
    public ValueTask<byte[]> SignDigestAsync(SignDigestRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(_key.SignHash(request.Digest.Span, request.HashAlgorithm, RSASignaturePadding.Pkcs1));
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _certificate.Dispose();
        _key.Dispose();
    }
}
