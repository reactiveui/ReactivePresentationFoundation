// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;

namespace System.IO.Packaging;

/// <summary>Explicit cryptographic primitives for the supported OPC XML signature algorithms.</summary>
/// <remarks>Callers supply canonical bytes; this helper does not process XML or resolve references.</remarks>
internal static class SignatureAlgorithms
{
    /// <summary>The XML algorithm URI for Sha1.</summary>
    internal const string Sha1 = "http://www.w3.org/2000/09/xmldsig#sha1";

    /// <summary>The XML algorithm URI for Sha256.</summary>
    internal const string Sha256 = "http://www.w3.org/2001/04/xmlenc#sha256";

    /// <summary>The XML algorithm URI for Sha384.</summary>
    internal const string Sha384 = "http://www.w3.org/2001/04/xmldsig-more#sha384";

    /// <summary>The XML algorithm URI for Sha512.</summary>
    internal const string Sha512 = "http://www.w3.org/2001/04/xmlenc#sha512";

    /// <summary>The XML algorithm URI for RsaSha1.</summary>
    internal const string RsaSha1 = "http://www.w3.org/2000/09/xmldsig#rsa-sha1";

    /// <summary>The XML algorithm URI for RsaSha256.</summary>
    internal const string RsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";

    /// <summary>The XML algorithm URI for RsaSha384.</summary>
    internal const string RsaSha384 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha384";

    /// <summary>The XML algorithm URI for RsaSha512.</summary>
    internal const string RsaSha512 = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha512";

    /// <summary>The XML algorithm URI for DsaSha1.</summary>
    internal const string DsaSha1 = "http://www.w3.org/2000/09/xmldsig#dsa-sha1";

    /// <summary>The XML algorithm URI for EcdsaSha1.</summary>
    internal const string EcdsaSha1 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha1";

    /// <summary>The XML algorithm URI for EcdsaSha256.</summary>
    internal const string EcdsaSha256 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha256";

    /// <summary>The XML algorithm URI for EcdsaSha384.</summary>
    internal const string EcdsaSha384 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha384";

    /// <summary>The XML algorithm URI for EcdsaSha512.</summary>
    internal const string EcdsaSha512 = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha512";

    /// <summary>The size in bytes of the subgroup order of an XML DSA key.</summary>
    private const int DsaSubgroupByteLength = 20;

    /// <summary>The size in bytes of an XML DSA signature.</summary>
    private const int DsaSignatureByteLength = 40;

    /// <summary>Maps a supported XML digest URI to its native algorithm.</summary>
    /// <param name="uri">The XML algorithm URI.</param>
    /// <returns>The native digest algorithm.</returns>
    internal static HashAlgorithmName GetDigestAlgorithm(string uri) => uri switch
    {
        Sha1 => HashAlgorithmName.SHA1,
        Sha256 => HashAlgorithmName.SHA256,
        Sha384 => HashAlgorithmName.SHA384,
        Sha512 => HashAlgorithmName.SHA512,
        _ => throw new CryptographicException("Unsupported XML digest algorithm."),
    };

    /// <summary>Hashes bytes using an explicitly supported XML digest algorithm.</summary>
    /// <param name="uri">The XML algorithm URI.</param>
    /// <param name="data">The bytes to hash.</param>
    /// <returns>The digest bytes.</returns>
    internal static byte[] ComputeDigest(string uri, ReadOnlySpan<byte> data) => uri switch
    {
        Sha1 => ComputeLegacySha1(data),
        Sha256 => SHA256.HashData(data),
        Sha384 => SHA384.HashData(data),
        Sha512 => SHA512.HashData(data),
        _ => ComputeRegisteredDigest(uri, data),
    };

    /// <summary>Compares a computed digest with the supplied digest in constant time.</summary>
    /// <param name="uri">The XML algorithm URI.</param>
    /// <param name="data">The bytes to hash.</param>
    /// <param name="expected">The expected digest.</param>
    /// <returns>Whether the digest matches.</returns>
    internal static bool VerifyDigest(string uri, ReadOnlySpan<byte> data, ReadOnlySpan<byte> expected)
    {
        if (uri is Sha1 or Sha256 or Sha384 or Sha512)
        {
            return CryptographicOperations.FixedTimeEquals(ComputeDigest(uri, data), expected);
        }

        using var algorithm = CreateRegisteredDigest(uri);
        return algorithm is not null && CryptographicOperations.FixedTimeEquals(algorithm.ComputeHash(data.ToArray()), expected);
    }

    /// <summary>Selects a supported XML signature method for the key and digest.</summary>
    /// <param name="key">The signing key.</param>
    /// <param name="digestUri">The digest algorithm URI.</param>
    /// <returns>The XML signature method URI.</returns>
    internal static string GetSignatureMethod(AsymmetricAlgorithm key, string digestUri) => (key, digestUri) switch
    {
        (RSA, Sha1) => RsaSha1,
        (RSA, Sha256) => RsaSha256,
        (RSA, Sha384) => RsaSha384,
        (RSA, Sha512) => RsaSha512,
        (DSA, Sha1) => DsaSha1,
        (ECDsa, Sha1) => EcdsaSha1,
        (ECDsa, Sha256) => EcdsaSha256,
        (ECDsa, Sha384) => EcdsaSha384,
        (ECDsa, Sha512) => EcdsaSha512,
        _ => throw new CryptographicException("Unsupported XML signature key or digest algorithm."),
    };

    /// <summary>Signs canonical SignedInfo bytes.</summary>
    /// <param name="signatureMethod">The XML signature method URI.</param>
    /// <param name="key">The signing key.</param>
    /// <param name="canonicalSignedInfo">The canonical SignedInfo bytes.</param>
    /// <returns>The XMLDSIG signature bytes.</returns>
    internal static byte[] Sign(string signatureMethod, AsymmetricAlgorithm key, ReadOnlySpan<byte> canonicalSignedInfo)
    {
        var digestUri = GetSignatureDigest(signatureMethod);
        if (digestUri is null)
        {
            if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
            {
                throw SignatureXmlSupport.UnsupportedAlgorithm(signatureMethod);
            }

            return SignRegistered(signatureMethod, key, canonicalSignedInfo);
        }

        if (signatureMethod == DsaSha1 && key is DSA dsa)
        {
            EnsureXmlDsaKey(dsa);
            return dsa.SignData(canonicalSignedInfo.ToArray(), HashAlgorithmName.SHA1, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }

        if (IsEcdsa(signatureMethod) && key is ECDsa ecdsa)
        {
            return ecdsa.SignData(canonicalSignedInfo, GetDigestAlgorithm(digestUri), DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }

        if (signatureMethod != DsaSha1 && !IsEcdsa(signatureMethod) && key is RSA rsa)
        {
            return rsa.SignData(canonicalSignedInfo, GetDigestAlgorithm(digestUri), RSASignaturePadding.Pkcs1);
        }

        throw new CryptographicException("The key does not match the XML signature algorithm.");
    }

    /// <summary>Verifies a signature over canonical SignedInfo bytes.</summary>
    /// <param name="signatureMethod">The XML signature method URI.</param>
    /// <param name="key">The verification key.</param>
    /// <param name="canonicalSignedInfo">The canonical SignedInfo bytes.</param>
    /// <param name="signature">The XMLDSIG signature bytes.</param>
    /// <returns>Whether the signature is valid for the supplied key and bytes.</returns>
    internal static bool Verify(string signatureMethod, AsymmetricAlgorithm key, ReadOnlySpan<byte> canonicalSignedInfo, ReadOnlySpan<byte> signature)
    {
        var digestUri = GetSignatureDigest(signatureMethod);
        if (digestUri is null)
        {
            if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled)
            {
                throw SignatureXmlSupport.UnsupportedAlgorithm(signatureMethod);
            }

            return VerifyRegistered(signatureMethod, key, canonicalSignedInfo, signature);
        }

        try
        {
            if (signatureMethod == DsaSha1 && key is DSA dsa)
            {
                EnsureXmlDsaKey(dsa);
                return signature.Length == DsaSignatureByteLength && dsa.VerifyData(canonicalSignedInfo, signature, HashAlgorithmName.SHA1, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            }

            return IsEcdsa(signatureMethod)
                ? key is ECDsa ecdsa && ecdsa.VerifyData(canonicalSignedInfo, signature, GetDigestAlgorithm(digestUri), DSASignatureFormat.IeeeP1363FixedFieldConcatenation)
                : signatureMethod != DsaSha1 && key is RSA rsa && rsa.VerifyData(canonicalSignedInfo, signature, GetDigestAlgorithm(digestUri), RSASignaturePadding.Pkcs1);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    /// <summary>Checks whether a signature method URI names an ECDSA algorithm.</summary>
    /// <param name="signatureMethod">The XML signature method URI.</param>
    /// <returns>Whether the method is ECDSA.</returns>
    private static bool IsEcdsa(string signatureMethod) => signatureMethod is EcdsaSha1 or EcdsaSha256 or EcdsaSha384 or EcdsaSha512;

    /// <summary>Creates an application-registered algorithm; this is the only place that discovers algorithms by name.</summary>
    /// <param name="name">The registered algorithm name.</param>
    /// <returns>The algorithm object, or null when nothing is registered for the name.</returns>
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "WPF supports application CryptoConfig registrations of XML digest and signature algorithms. Applications must preserve constructors of custom registered algorithm types.")]
    private static object? CreateRegistered(string name)
    {
        if (!RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled || !System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            throw SignatureXmlSupport.UnsupportedAlgorithm(name);
        }

        return CryptoConfig.CreateFromName(name);
    }

    /// <summary>Computes a digest using an application-registered WPF-compatible algorithm.</summary>
    /// <param name="uri">The registered algorithm name.</param>
    /// <param name="data">The bytes to hash.</param>
    /// <returns>The digest bytes.</returns>
    private static byte[] ComputeRegisteredDigest(string uri, ReadOnlySpan<byte> data)
    {
        using var algorithm = CreateRegisteredDigest(uri) ?? throw new CryptographicException("Unsupported XML digest algorithm.");
        return algorithm.ComputeHash(data.ToArray());
    }

    /// <summary>Creates an application-registered digest and disposes registrations of the wrong kind.</summary>
    /// <param name="uri">The registered algorithm name.</param>
    /// <returns>The digest algorithm, or null when the registration is absent or is not a hash.</returns>
    private static HashAlgorithm? CreateRegisteredDigest(string uri)
    {
        var registered = CreateRegistered(uri);
        if (registered is HashAlgorithm algorithm)
        {
            return algorithm;
        }

        (registered as IDisposable)?.Dispose();
        return null;
    }

    /// <summary>Creates an application-registered signature description.</summary>
    /// <param name="signatureMethod">The registered algorithm name.</param>
    /// <returns>The signature description.</returns>
    [RequiresUnreferencedCode("Application-registered signature descriptions are created by name.")]
    private static SignatureDescription CreateRegisteredSignature(string signatureMethod)
    {
        var registered = CreateRegistered(signatureMethod);
        if (registered is SignatureDescription description)
        {
            return description;
        }

        (registered as IDisposable)?.Dispose();
        throw new CryptographicException("Unsupported XML signature algorithm.");
    }

    /// <summary>Signs with an application-registered signature description.</summary>
    /// <param name="signatureMethod">The registered algorithm name.</param>
    /// <param name="key">The signing key.</param>
    /// <param name="data">The canonical SignedInfo bytes.</param>
    /// <returns>The signature bytes.</returns>
    [RequiresUnreferencedCode("Application-registered signature descriptions are created by name.")]
    private static byte[] SignRegistered(string signatureMethod, AsymmetricAlgorithm key, ReadOnlySpan<byte> data)
    {
        var description = CreateRegisteredSignature(signatureMethod);
        using var digest = description.CreateDigest() ?? throw new CryptographicException("The signature algorithm has no digest.");
        _ = digest.ComputeHash(data.ToArray());
        return description.CreateFormatter(key).CreateSignature(digest);
    }

    /// <summary>Verifies with an application-registered signature description.</summary>
    /// <param name="signatureMethod">The registered algorithm name.</param>
    /// <param name="key">The verification key.</param>
    /// <param name="data">The canonical SignedInfo bytes.</param>
    /// <param name="signature">The signature bytes.</param>
    /// <returns>Whether the signature is valid.</returns>
    [RequiresUnreferencedCode("Application-registered signature descriptions are created by name.")]
    private static bool VerifyRegistered(string signatureMethod, AsymmetricAlgorithm key, ReadOnlySpan<byte> data, ReadOnlySpan<byte> signature)
    {
        var description = CreateRegisteredSignature(signatureMethod);
        using var digest = description.CreateDigest() ?? throw new CryptographicException("The signature algorithm has no digest.");
        _ = digest.ComputeHash(data.ToArray());
        try
        {
            return description.CreateDeformatter(key).VerifySignature(digest, signature.ToArray());
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    /// <summary>Computes a legacy XMLDSIG SHA-1 digest for WPF package interoperability.</summary>
    /// <param name="data">The bytes to hash.</param>
    /// <returns>The legacy digest bytes.</returns>
    [SuppressMessage(
        "Security",
        "CA5350:Do Not Use Weak Cryptographic Algorithms",
        Justification = "WPF 10.0.13 accepts SHA-1 XMLDSIG package digests; legacy interoperability requires this exact algorithm.")]
    private static byte[] ComputeLegacySha1(ReadOnlySpan<byte> data) => SHA1.HashData(data);

    /// <summary>Finds the digest URI for a supported signature method.</summary>
    /// <param name="signatureMethod">The XML signature method URI.</param>
    /// <returns>The XML digest algorithm URI, or null when the method has no built-in implementation.</returns>
    private static string? GetSignatureDigest(string signatureMethod) => signatureMethod switch
    {
        RsaSha1 or DsaSha1 or EcdsaSha1 => Sha1,
        RsaSha256 or EcdsaSha256 => Sha256,
        RsaSha384 or EcdsaSha384 => Sha384,
        RsaSha512 or EcdsaSha512 => Sha512,
        _ => null,
    };

    /// <summary>Requires the 160-bit subgroup mandated by XMLDSIG DSA-SHA1.</summary>
    /// <param name="key">The DSA key to validate.</param>
    private static void EnsureXmlDsaKey(DSA key)
    {
        if (key.ExportParameters(false).Q is { Length: DsaSubgroupByteLength })
        {
            return;
        }

        throw new CryptographicException("XML DSA-SHA1 requires a 160-bit subgroup.");
    }
}
