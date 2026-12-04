// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Security/RightsManagement/CryptoProvider.cs.

using System.Runtime.Versioning;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Encrypts and decrypts through the enabling bits coders of the bound licenses of one use license.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class MsDrmCryptoProvider : IRightsManagementCryptoProvider
{
    /// <summary>The bound licenses, one for each right that bound.</summary>
    private readonly List<DrmSafeHandle> _boundLicenses;

    /// <summary>The rights, in the order of <see cref="_boundLicenses"/>.</summary>
    private readonly List<DrmRightInfo> _rights;

    /// <summary>The user the licenses were bound for.</summary>
    private readonly ContentUser _owner;

    /// <summary>The grants that were computed from the rights, or <see langword="null"/> before the first use.</summary>
    private List<ContentGrant>? _grants;

    /// <summary>The block size, or zero before the first query.</summary>
    private int _blockSize;

    /// <summary>The decryptor, or <see langword="null"/> when none exists.</summary>
    private DrmSafeHandle? _decryptor;

    /// <summary>Records whether the decryptor search ran.</summary>
    private bool _decryptorSearched;

    /// <summary>The encryptor, or <see langword="null"/> when none exists.</summary>
    private DrmSafeHandle? _encryptor;

    /// <summary>Records whether the encryptor search ran.</summary>
    private bool _encryptorSearched;

    /// <summary>The bound license of the owner or view rights data right, or <see langword="null"/> when none exists.</summary>
    private DrmSafeHandle? _ownerViewLicense;

    /// <summary>Records whether the owner or view rights data search ran.</summary>
    private bool _ownerViewSearched;

    /// <summary>Initializes a new instance of the <see cref="MsDrmCryptoProvider"/> class that takes over the bound licenses.</summary>
    /// <param name="boundLicenses">The bound licenses. The provider disposes them.</param>
    /// <param name="rights">The rights that bound, in the same order.</param>
    /// <param name="owner">The user the licenses were bound for.</param>
    internal MsDrmCryptoProvider(List<DrmSafeHandle> boundLicenses, List<DrmRightInfo> rights, ContentUser owner)
    {
        _boundLicenses = boundLicenses;
        _rights = rights;
        _owner = owner;
    }

    /// <summary>Gets a value that indicates whether an encryptor exists for a bound right.</summary>
    public bool CanEncrypt => GetEncryptor() is not null;

    /// <summary>Gets a value that indicates whether a decryptor exists for a bound right.</summary>
    public bool CanDecrypt => GetDecryptor() is not null;

    /// <summary>Gets the block size of the cipher.</summary>
    public int BlockSize => _blockSize != 0 ? _blockSize : (_blockSize = QueryBlockSize());

    /// <summary>Gets a value that indicates whether a bound right is owner or view rights data.</summary>
    public bool HasOwnerOrViewRightsData => GetOwnerViewLicense() is not null;

    /// <summary>Gets the rights that bound, with their validity.</summary>
    public IReadOnlyList<ContentGrant> BoundGrants => _grants ??= BuildGrants();

    /// <summary>Encrypts clear text.</summary>
    /// <param name="clearText">The clear text.</param>
    /// <returns>The cipher text, of the same length.</returns>
    public byte[] Encrypt(byte[] clearText)
    {
        var output = new byte[clearText.Length];
        var outputLength = (uint)output.Length;
        int hr;
        fixed (byte* input = clearText)
        fixed (byte* result = output)
        {
            hr = NativeMethods.DRMEncrypt(GetEncryptor()!.Value, 0, (uint)clearText.Length, input, ref outputLength, result);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return output;
    }

    /// <summary>Decrypts cipher text.</summary>
    /// <param name="cryptoText">The cipher text.</param>
    /// <returns>The clear text, of the same length.</returns>
    public byte[] Decrypt(byte[] cryptoText)
    {
        var output = new byte[cryptoText.Length];
        var outputLength = (uint)output.Length;
        int hr;
        fixed (byte* input = cryptoText)
        fixed (byte* result = output)
        {
            hr = NativeMethods.DRMDecrypt(GetDecryptor()!.Value, 0, (uint)cryptoText.Length, input, ref outputLength, result);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return output;
    }

    /// <summary>Decrypts a publish license with the owner or view rights data binding.</summary>
    /// <param name="serializedPublishLicense">The signed publish license.</param>
    /// <returns>The content of the license.</returns>
    /// <exception cref="RightsManagementException">No bound right is owner or view rights data.</exception>
    public IssuanceLicenseData DecryptPublishLicense(string serializedPublishLicense)
    {
        var bound = GetOwnerViewLicense() ?? throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
        using var license = new DrmIssuanceLicense(new() { ContentId = Guid.NewGuid() }, serializedPublishLicense, bound);
        return license.ReadData();
    }

    /// <summary>Closes the coders and the bound licenses.</summary>
    public void Dispose()
    {
        _decryptor?.Dispose();
        _encryptor?.Dispose();
        for (var i = 0; i < _boundLicenses.Count; i++)
        {
            _boundLicenses[i].Dispose();
        }

        _boundLicenses.Clear();
    }

    /// <summary>Finds the decryptor of the first right that offers one.</summary>
    /// <returns>The handle, or <see langword="null"/> when no right offers it.</returns>
    private DrmSafeHandle? GetDecryptor()
    {
        if (_decryptorSearched)
        {
            return _decryptor;
        }

        _decryptorSearched = true;
        for (var i = 0; i < _boundLicenses.Count; i++)
        {
            if (NativeMethods.DRMCreateEnablingBitsDecryptor(_boundLicenses[i].Value, _rights[i].RightName!, 0, null, out var value) == 0)
            {
                _decryptor = DrmSafeHandle.Wrap(DrmHandleKind.General, value);
                break;
            }
        }

        return _decryptor;
    }

    /// <summary>Finds the encryptor of the first right that offers one.</summary>
    /// <returns>The handle, or <see langword="null"/> when no right offers it.</returns>
    private DrmSafeHandle? GetEncryptor()
    {
        if (_encryptorSearched)
        {
            return _encryptor;
        }

        _encryptorSearched = true;
        for (var i = 0; i < _boundLicenses.Count; i++)
        {
            if (NativeMethods.DRMCreateEnablingBitsEncryptor(_boundLicenses[i].Value, _rights[i].RightName!, 0, null, out var value) == 0)
            {
                _encryptor = DrmSafeHandle.Wrap(DrmHandleKind.General, value);
                break;
            }
        }

        return _encryptor;
    }

    /// <summary>Finds the bound license of the first owner or view rights data right.</summary>
    /// <returns>The handle, or <see langword="null"/> when no right offers it.</returns>
    private DrmSafeHandle? GetOwnerViewLicense()
    {
        if (_ownerViewSearched)
        {
            return _ownerViewLicense;
        }

        _ownerViewSearched = true;
        for (var i = 0; i < _boundLicenses.Count; i++)
        {
            var right = DrmRightNames.GetRightFromString(_rights[i].RightName!);
            if (right is ContentRight.Owner or ContentRight.ViewRightsData)
            {
                _ownerViewLicense = _boundLicenses[i];
                break;
            }
        }

        return _ownerViewLicense;
    }

    /// <summary>Queries the block size of the decryptor.</summary>
    /// <returns>The block size in bytes.</returns>
    private int QueryBlockSize()
    {
        var decryptor = GetDecryptor() ?? throw new RightsManagementException(RightsManagementFailureCode.RightNotGranted);
        uint size = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetInfo(decryptor.Value, DrmConstants.QueryBlockSize, out _, ref size, null));
        var buffer = new byte[sizeof(int)];
        if (size != buffer.Length)
        {
            throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);
        }

        int hr;
        fixed (byte* data = buffer)
        {
            hr = NativeMethods.DRMGetInfo(decryptor.Value, DrmConstants.QueryBlockSize, out _, ref size, data);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return BitConverter.ToInt32(buffer, 0);
    }

    /// <summary>Builds the grants of the rights that <see cref="ContentRight"/> defines.</summary>
    /// <returns>The grants.</returns>
    private List<ContentGrant> BuildGrants()
    {
        var grants = new List<ContentGrant>(_rights.Count);
        for (var i = 0; i < _rights.Count; i++)
        {
            var right = DrmRightNames.GetRightFromString(_rights[i].RightName!);
            if (right is not null)
            {
                grants.Add(new(_owner, right.Value, _rights[i].ValidFrom, _rights[i].ValidUntil));
            }
        }

        return grants;
    }
}
