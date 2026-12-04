// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a successful Rights Management initialization that provides encryption, decryption and the bound grants.</summary>
public class CryptoProvider : IDisposable
{
    /// <summary>The coder of the rights management service, or <see langword="null"/> for a provider that only carries grants.</summary>
    private IRightsManagementCryptoProvider _provider;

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

    /// <summary>Initializes a new instance of the <see cref="CryptoProvider"/> class over the coder of the rights management service.</summary>
    /// <param name="provider">The coder, which the new provider owns.</param>
    internal CryptoProvider(IRightsManagementCryptoProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _provider = provider;
        _boundGrants = new(new List<ContentGrant>(provider.BoundGrants));
    }

    /// <summary>Finalizes an instance of the <see cref="CryptoProvider"/> class by releasing its resources.</summary>
    ~CryptoProvider()
    {
        Dispose(false);
    }

    /// <summary>Gets the block size of the cipher in use.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public int BlockSize
    {
        get
        {
            CheckDisposed();
            return RequireProvider("CryptoProvider.BlockSize").BlockSize;
        }
    }

    /// <summary>Gets a value that indicates whether encryption and decryption calls can use buffers that span several blocks.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public bool CanMergeBlocks
    {
        get
        {
            CheckDisposed();
            return RequireProvider("CryptoProvider.CanMergeBlocks").BlockSize > 1;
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
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public bool CanEncrypt
    {
        get
        {
            CheckDisposed();
            return RequireProvider("CryptoProvider.CanEncrypt").CanEncrypt;
        }
    }

    /// <summary>Gets a value that indicates whether the user can decrypt, which requires a bound right.</summary>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public bool CanDecrypt
    {
        get
        {
            CheckDisposed();
            return RequireProvider("CryptoProvider.CanDecrypt").CanDecrypt;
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
    /// <exception cref="RightsManagementException">The user has no right that permits encryption.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public byte[] Encrypt(byte[] clearText)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(clearText);

        var provider = RequireProvider("CryptoProvider.Encrypt");
        if (!provider.CanEncrypt)
        {
            throw new RightsManagementException(RightsManagementFailureCode.EncryptionNotPermitted);
        }

        return provider.Encrypt(clearText);
    }

    /// <summary>Decrypts cipher text with the bound decryption rights.</summary>
    /// <param name="cryptoText">The cipher text to decrypt. Its length must be a multiple of <see cref="BlockSize"/> when blocks can merge.</param>
    /// <returns>The decrypted content.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="cryptoText"/> is <see langword="null"/>.</exception>
    /// <exception cref="RightsManagementException">The user has no right that permits decryption.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    public byte[] Decrypt(byte[] cryptoText)
    {
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(cryptoText);

        var provider = RequireProvider("CryptoProvider.Decrypt");
        if (!provider.CanDecrypt)
        {
            throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
        }

        return provider.Decrypt(cryptoText);
    }

    /// <summary>Decrypts a publish license with the owner or view-rights-data grant.</summary>
    /// <param name="serializedPublishLicense">The serialized signed publish license.</param>
    /// <returns>The unsigned publish license.</returns>
    /// <exception cref="ObjectDisposedException">The provider has been disposed.</exception>
    /// <exception cref="RightsManagementException">The provider has no owner or view-rights-data grant.</exception>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    internal UnsignedPublishLicense DecryptPublishLicense(string serializedPublishLicense)
    {
        // WPF has no check here and throws NullReferenceException after disposal; RPF throws ObjectDisposedException like the other members.
        CheckDisposed();
        ArgumentNullException.ThrowIfNull(serializedPublishLicense);

        if (_provider is null)
        {
            if (!HasOwnerOrViewRightsData())
            {
                throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
            }

            throw RightsManagementPlatform.Unsupported("PublishLicense.DecryptUnsignedPublishLicense");
        }

        if (!_provider.HasOwnerOrViewRightsData)
        {
            throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
        }

        return new(_provider.DecryptPublishLicense(serializedPublishLicense));
    }

    /// <summary>Releases the resources held by the crypto provider.</summary>
    /// <param name="disposing"><see langword="true"/> when called from <see cref="Dispose()"/>; <see langword="false"/> when called from the finalizer.</param>
    protected virtual void Dispose(bool disposing)
    {
        try
        {
            if (disposing)
            {
                _provider?.Dispose();
            }
        }
        finally
        {
            _provider = null;
            _boundGrants = null;
            _disposed = true;
        }
    }

    /// <summary>Reports whether a grant carries the owner or view-rights-data right.</summary>
    /// <param name="grant">The grant to check.</param>
    /// <returns><see langword="true"/> when the grant has the owner or view-rights-data right; otherwise <see langword="false"/>.</returns>
    private static bool IsOwnerOrViewRightsData(ContentGrant grant) => grant.Right is ContentRight.Owner or ContentRight.ViewRightsData;

    /// <summary>Returns the coder of the rights management service.</summary>
    /// <param name="operation">The name of the operation, for the exception message.</param>
    /// <returns>The coder.</returns>
    /// <exception cref="PlatformNotSupportedException">The provider has no rights management service behind it.</exception>
    private IRightsManagementCryptoProvider RequireProvider(string operation) => _provider ?? throw RightsManagementPlatform.Unsupported(operation);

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
