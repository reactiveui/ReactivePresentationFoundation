// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace RPF.Signing;

/// <summary>Enforces the existing SHA256 author identity and certificate lifetime policy.</summary>
internal static class SigningCertificates
{
    /// <summary>The number of hexadecimal characters in a SHA256 fingerprint.</summary>
    private const int FingerprintLength = 64;

    /// <summary>Checks the author before a key is used or a signature accepted.</summary>
    /// <param name="certificate">The author certificate.</param>
    /// <param name="fingerprint">The configured SHA256 fingerprint.</param>
    internal static void Validate(X509Certificate2 certificate, string fingerprint)
    {
        var normalized = new StringBuilder(FingerprintLength);
        foreach (var character in fingerprint)
        {
            if (!char.IsWhiteSpace(character) && character != ':')
            {
                _ = normalized.Append(character);
            }
        }

        if (normalized.Length != FingerprintLength
            || !CryptographicOperations.FixedTimeEquals(certificate.GetCertHash(HashAlgorithmName.SHA256), Convert.FromHexString(normalized.ToString())))
        {
            throw new CryptographicException("Author certificate fingerprint mismatch.");
        }

        ValidateLifetime(certificate);
    }

    /// <summary>Rejects certificates outside their validity interval.</summary>
    /// <param name="certificate">The author or issuer certificate.</param>
    internal static void ValidateLifetime(X509Certificate2 certificate)
    {
        var now = TimeProvider.System.GetUtcNow();
        if (now >= certificate.NotBefore.ToUniversalTime() && now <= certificate.NotAfter.ToUniversalTime())
        {
            return;
        }

        throw new CryptographicException("Signing certificate is outside its validity interval.");
    }
}
