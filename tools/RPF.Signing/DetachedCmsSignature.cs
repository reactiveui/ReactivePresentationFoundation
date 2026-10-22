// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;
using System.Security.Cryptography.X509Certificates;
using SafeSign.Signing;
using SafeSign.Signing.Cms;

namespace RPF.Signing;

/// <summary>Preserves the detached VSCE CMS author-signature format using SafeSign.</summary>
internal static class DetachedCmsSignature
{
    /// <summary>Signs a content manifest without embedding its bytes in the signature.</summary>
    /// <param name="content">The exact VSCE manifest bytes.</param>
    /// <param name="provider">The digest signing provider.</param>
    /// <param name="certificate">The author certificate and chain.</param>
    /// <returns>The DER-encoded detached CMS signature.</returns>
    internal static async Task<byte[]> SignAsync(byte[] content, ISigningProvider provider, SigningCertificate certificate)
    {
        var session = new SigningSession(provider, certificate, HashAlgorithmName.SHA256, null, null, null, TimeProvider.System);
        var signedContent = new CmsSignedContent(
            "1.2.840.113549.1.7.1",
            ReadOnlyMemory<byte>.Empty,
            content,
            [CmsAttributes.SigningTime(TimeProvider.System.GetUtcNow())],
            CmsTimestampPlacement.None);
        return await CmsSignedDataBuilder.CreateAsync(session, signedContent, CancellationToken.None);
    }

    /// <summary>Checks the detached signature against the pinned author and exact manifest.</summary>
    /// <param name="content">The original manifest.</param>
    /// <param name="signature">The encoded signature.</param>
    /// <param name="expected">The certificate already checked against the configured fingerprint.</param>
    internal static void Verify(byte[] content, byte[] signature, X509Certificate2 expected)
    {
        var cms = new SignedCms(new ContentInfo(content), detached: true);
        cms.Decode(signature);
        if (!cms.Detached || cms.SignerInfos.Count != 1)
        {
            throw new CryptographicException("Expected one detached CMS author signature.");
        }

        var signer = cms.SignerInfos[0];
        if (signer.Certificate is not { } author
            || !CryptographicOperations.FixedTimeEquals(author.RawDataMemory.Span, expected.RawDataMemory.Span)
            || signer.DigestAlgorithm.Value != "2.16.840.1.101.3.4.2.1")
        {
            throw new CryptographicException("CMS author or digest algorithm does not match the release policy.");
        }

        signer.CheckSignature(new(expected), verifySignatureOnly: true);
    }
}
