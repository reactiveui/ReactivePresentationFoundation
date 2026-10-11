// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The encryption and decryption of content with bound rights.</summary>
internal interface IRightsManagementCryptoProvider : IDisposable
{
    /// <summary>Gets a value that indicates whether an encryptor exists for a bound right.</summary>
    bool CanEncrypt { get; }

    /// <summary>Gets a value that indicates whether a decryptor exists for a bound right.</summary>
    bool CanDecrypt { get; }

    /// <summary>Gets the block size of the cipher.</summary>
    int BlockSize { get; }

    /// <summary>Gets a value that indicates whether a bound right is owner or view rights data.</summary>
    bool HasOwnerOrViewRightsData { get; }

    /// <summary>Gets the rights that bound, with their validity.</summary>
    IReadOnlyList<ContentGrant> BoundGrants { get; }

    /// <summary>Encrypts clear text.</summary>
    /// <param name="clearText">The clear text.</param>
    /// <returns>The cipher text, of the same length.</returns>
    byte[] Encrypt(byte[] clearText);

    /// <summary>Decrypts cipher text.</summary>
    /// <param name="cryptoText">The cipher text.</param>
    /// <returns>The clear text, of the same length.</returns>
    byte[] Decrypt(byte[] cryptoText);

    /// <summary>Decrypts a publish license with the owner or view rights data binding.</summary>
    /// <param name="serializedPublishLicense">The signed publish license.</param>
    /// <returns>The content of the license.</returns>
    IssuanceLicenseData DecryptPublishLicense(string serializedPublishLicense);
}
