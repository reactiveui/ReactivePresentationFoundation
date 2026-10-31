// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a successful Rights Management initialization that provides encryption, decryption and the bound grants.</summary>
public class CryptoProvider : IDisposable
{
    /// <summary>The grants that passed the binding checks, or <see langword="null"/> after disposal.</summary>
    private ReadOnlyCollection<ContentGrant> _boundGrants;

    /// <summary>Records whether the provider has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="CryptoProvider"/> class from the grants that passed binding.</summary>
    /// <param name="boundGrants">The grants that passed the binding checks.</param>
    internal CryptoProvider(IEnumerable<ContentGrant> boundGrants)
    {
        ArgumentNullException.ThrowIfNull(boundGrants);

        _boundGrants = new(new List<ContentGrant>(boundGrants));
    }

    /// <summary>Finalizes an instance of the <see cref="CryptoProvider"/> class by releasing its resources.</summary>
    ~CryptoProvider()
    {
        Dispose(false);
    }

    /// <summary>Gets the block size of the cipher in use.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Querying the block size needs the Windows Rights Management service, which RPF does not implement.</exception>
    public int BlockSize
    {
        get
        {
            CheckDisposed();
            throw RightsManagementPlatform.Unsupported("CryptoProvider.BlockSize");
        }
    }

    /// <summary>Gets a value that indicates whether encryption and decryption calls can use buffers that span several blocks.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Querying the block size needs the Windows Rights Management service, which RPF does not implement.</exception>
    public bool CanMergeBlocks
    {
        get
        {
            CheckDisposed();
            throw RightsManagementPlatform.Unsupported("CryptoProvider.CanMergeBlocks");
        }
    }

    /// <summary>Gets the rights that were granted to the user and passed the verification checks.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    public ReadOnlyCollection<ContentGrant> BoundGrants
    {
        get
        {
            CheckDisposed();
            return _boundGrants;
        }
    }

    /// <summary>Gets a value that indicates whether the user can encrypt, which requires an Edit or Owner right.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Checking encryption rights needs the Windows Rights Management service, which RPF does not implement.</exception>
    public bool CanEncrypt
    {
        get
        {
            CheckDisposed();
            throw RightsManagementPlatform.Unsupported("CryptoProvider.CanEncrypt");
        }
    }

    /// <summary>Gets a value that indicates whether the user can decrypt, which requires a bound right.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Checking decryption rights needs the Windows Rights Management service, which RPF does not implement.</exception>
    public bool CanDecrypt
    {
        get
        {
            CheckDisposed();
            throw RightsManagementPlatform.Unsupported("CryptoProvider.CanDecrypt");
        }
    }

    /// <summary>Releases the crypto provider and the bound licenses it holds.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Encrypts clear text with the bound encryption rights.</summary>
    /// <param name="clearText">The clear text to encrypt. Its length must be a multiple of <see cref="BlockSize"/> when blocks can merge.</param>
    /// <returns>The encrypted content.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="clearText"/> is <see langword="null"/>.</exception>
    /// <exception cref="PlatformNotSupportedException">Encryption needs the Windows Rights Management service, which RPF does not implement.</exception>
    public byte[] Encrypt(byte[] clearText)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(clearText);

        throw RightsManagementPlatform.Unsupported("CryptoProvider.Encrypt");
    }

    /// <summary>Decrypts cipher text with the bound decryption rights.</summary>
    /// <param name="cryptoText">The cipher text to decrypt. Its length must be a multiple of <see cref="BlockSize"/> when blocks can merge.</param>
    /// <returns>The decrypted content.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="cryptoText"/> is <see langword="null"/>.</exception>
    /// <exception cref="PlatformNotSupportedException">Decryption needs the Windows Rights Management service, which RPF does not implement.</exception>
    public byte[] Decrypt(byte[] cryptoText)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(cryptoText);

        throw RightsManagementPlatform.Unsupported("CryptoProvider.Decrypt");
    }

    /// <summary>Decrypts a publish license with the owner or view-rights-data grant.</summary>
    /// <param name="serializedPublishLicense">The serialized signed publish license.</param>
    /// <returns>The unsigned publish license.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="RightsManagementException">The provider has no owner or view-rights-data grant.</exception>
    /// <exception cref="PlatformNotSupportedException">Decryption needs the Windows Rights Management service, which RPF does not implement.</exception>
    internal UnsignedPublishLicense DecryptPublishLicense(string serializedPublishLicense)
    {
        // WPF has no check here and throws NullReferenceException after disposal; RPF throws ObjectDisposedException like the other members.
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(serializedPublishLicense);

        if (!HasOwnerOrViewRightsData())
        {
            throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
        }

        throw RightsManagementPlatform.Unsupported("PublishLicense.DecryptUnsignedPublishLicense");
    }

    /// <summary>Releases the resources held by the crypto provider.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from the finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
        // WPF closes native handles here; RPF holds only managed grant data, which is released on explicit disposal.
        if (disposing)
        {
            _boundGrants = null;
        }

        _disposed = true;
    }

    /// <summary>Reports whether a grant carries the owner or view-rights-data right.</summary>
    /// <param name="grant">The grant to check.</param>
    /// <returns><see langword="true"/> when the grant has the owner or view-rights-data right; otherwise <see langword="false"/>.</returns>
    private static bool IsOwnerOrViewRightsData(ContentGrant grant) => grant.Right is ContentRight.Owner or ContentRight.ViewRightsData;

    /// <summary>Reports whether a bound grant carries the owner or view-rights-data right.</summary>
    /// <returns><see langword="true"/> when such a grant exists; otherwise <see langword="false"/>.</returns>
    private bool HasOwnerOrViewRightsData()
    {
        int index = 0;
        while (index < _boundGrants.Count && !IsOwnerOrViewRightsData(_boundGrants[index]))
        {
            index++;
        }

        return index < _boundGrants.Count;
    }

    /// <summary>Throws when the provider has been disposed.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    private void CheckDisposed()
    {
        if (!_disposed)
        {
            return;
        }

        throw new ObjectDisposedException(null, RightsManagementMessages.CryptoProviderDisposed);
    }
}
