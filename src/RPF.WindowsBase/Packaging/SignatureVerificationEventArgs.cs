// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.IO.Packaging;

/// <summary>Identifies a signature that failed verification.</summary>
public class SignatureVerificationEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="SignatureVerificationEventArgs"/> class.</summary>
    /// <param name="signature">The signature being verified.</param>
    /// <param name="result">The verification result.</param>
    internal SignatureVerificationEventArgs(PackageDigitalSignature signature, VerifyResult result)
    {
        ArgumentNullException.ThrowIfNull(signature);
        if (result is < VerifyResult.Success or > VerifyResult.NotSigned)
        {
            throw new ArgumentOutOfRangeException(nameof(result));
        }

        Signature = signature;
        VerifyResult = result;
    }

    /// <summary>Gets the signature being verified.</summary>
    public PackageDigitalSignature Signature { get; }

    /// <summary>Gets the verification failure.</summary>
    public VerifyResult VerifyResult { get; }
}
