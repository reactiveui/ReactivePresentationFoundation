// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;
using MS.Internal.Security.RightsManagement;

namespace RPF.RightsManagement.Benchmarks;

/// <summary>A cipher that adds a key to every byte, with the cost profile of a block cipher call.</summary>
internal sealed class XorCryptoProvider : IRightsManagementCryptoProvider
{
    /// <summary>The block size of the cipher.</summary>
    private const int Block = 16;

    /// <summary>The key added to each byte.</summary>
    private const byte Key = 0x5A;

    /// <summary>The rights that the provider reports as bound.</summary>
    private readonly List<ContentGrant> _grants = [new(ContentUser.OwnerUser, ContentRight.Owner)];

    /// <inheritdoc/>
    public bool CanEncrypt => true;

    /// <inheritdoc/>
    public bool CanDecrypt => true;

    /// <inheritdoc/>
    public int BlockSize => Block;

    /// <inheritdoc/>
    public bool HasOwnerOrViewRightsData => true;

    /// <inheritdoc/>
    public IReadOnlyList<ContentGrant> BoundGrants => _grants;

    /// <inheritdoc/>
    public byte[] Encrypt(byte[] clearText) => Apply(clearText, Key);

    /// <inheritdoc/>
    public byte[] Decrypt(byte[] cryptoText) => Apply(cryptoText, unchecked((byte)-Key));

    /// <inheritdoc/>
    public IssuanceLicenseData DecryptPublishLicense(string serializedPublishLicense) => new() { ReferralInfoName = serializedPublishLicense };

    /// <inheritdoc/>
    public void Dispose()
    {
    }

    /// <summary>Adds a key to each byte.</summary>
    /// <param name="input">The input.</param>
    /// <param name="key">The key.</param>
    /// <returns>The transformed bytes.</returns>
    private static byte[] Apply(byte[] input, byte key)
    {
        var output = new byte[input.Length];
        for (var index = 0; index < input.Length; index++)
        {
            output[index] = unchecked((byte)(input[index] + key));
        }

        return output;
    }
}
