// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;

namespace System.Windows.Xps.Packaging;

#nullable disable annotations

/// <summary>Represents the xps digital signature.</summary>
[SuppressMessage("Design", "SST2016", Justification = "WPF declares these members as DateTime.")]
public class XpsDigitalSignature
{
    /// <summary>Initializes a new instance of the <see cref="XpsDigitalSignature"/> class.</summary>
    /// <param name="packageSignature">The package signature.</param>
    /// <param name="package">The package.</param>
    public XpsDigitalSignature(PackageDigitalSignature packageSignature, XpsDocument package)
    {
    }

    /// <summary>Gets a value indicating whether document properties restricted applies.</summary>
    public bool DocumentPropertiesRestricted { get; }

    /// <summary>Gets the id.</summary>
    public Guid? Id { get; }

    /// <summary>Gets a value indicating whether is certificate available applies.</summary>
    public bool IsCertificateAvailable { get; }

    /// <summary>Gets a value indicating whether signature origin restricted applies.</summary>
    public bool SignatureOriginRestricted { get; }

    /// <summary>Gets the signature type.</summary>
    public string SignatureType { get; }

    /// <summary>Gets the signature value.</summary>
    public byte[] SignatureValue { get; }

    /// <summary>Gets the signed document sequence.</summary>
    public IXpsFixedDocumentSequenceReader SignedDocumentSequence { get; }

    /// <summary>Gets the signer certificate.</summary>
    public X509Certificate SignerCertificate { get; }

    /// <summary>Gets the signing time.</summary>
    public DateTime SigningTime { get; }

    /// <summary>Performs the verify certificate operation.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The x509 chain status flags.</returns>
    public static X509ChainStatusFlags VerifyCertificate(X509Certificate certificate) =>
        throw new NotSupportedException("XpsDigitalSignature.VerifyCertificate(X509Certificate) is not implemented by RPF yet.");

    /// <summary>Performs the verify operation.</summary>
    /// <returns>The verify result.</returns>
    public VerifyResult Verify() => throw new NotSupportedException("XpsDigitalSignature.Verify() is not implemented by RPF yet.");

    /// <summary>Performs the verify operation.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The verify result.</returns>
    public VerifyResult Verify(X509Certificate certificate) => throw new NotSupportedException("XpsDigitalSignature.Verify(X509Certificate) is not implemented by RPF yet.");

    /// <summary>Performs the verify certificate operation.</summary>
    /// <returns>The x509 chain status flags.</returns>
    public X509ChainStatusFlags VerifyCertificate() => throw new NotSupportedException("XpsDigitalSignature.VerifyCertificate() is not implemented by RPF yet.");
}
