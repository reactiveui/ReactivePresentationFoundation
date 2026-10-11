// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/IssuanceLicense.cs.

using System.Runtime.Versioning;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>An issuance license handle of the AD RMS client together with the user and right handles that were created for it.</summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe partial class DrmIssuanceLicense : IDisposable
{
    /// <summary>The initial capacity of the list of user and right handles.</summary>
    private const int InitialHandleCapacity = 50;

    /// <summary>The user and right handles that must stay open as long as the license.</summary>
    private readonly List<DrmSafeHandle> _publishingHandles = [with(capacity: InitialHandleCapacity)];

    /// <summary>The issuance license handle, or <see langword="null"/> after disposal.</summary>
    private DrmSafeHandle? _handle;

    /// <summary>Initializes a new instance of the <see cref="DrmIssuanceLicense"/> class.</summary>
    /// <param name="data">The content of the license.</param>
    /// <param name="template">An XrML template to start from, or <see langword="null"/>.</param>
    /// <param name="boundLicense">The bound license that decrypts the template, or <see langword="null"/>.</param>
    internal DrmIssuanceLicense(IssuanceLicenseData data, string? template, DrmSafeHandle? boundLicense)
    {
        var owner = data.Owner is null ? 0 : GetHandleFromUser(data.Owner);
        var referralUri = data.ReferralInfoUri?.ToString();
        var hr = NativeMethods.DRMCreateIssuanceLicense(null, null, data.ReferralInfoName, referralUri, owner, template, DrmSafeHandle.ValueOf(boundLicense), out var handle);
        DrmErrors.ThrowOnErrorCode(hr);
        _handle = DrmSafeHandle.Wrap(DrmHandleKind.Publishing, handle) ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
        try
        {
            Populate(data);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <summary>Gets the issuance license handle.</summary>
    internal DrmSafeHandle Handle => _handle ?? throw new ObjectDisposedException(nameof(DrmIssuanceLicense));

    /// <summary>Returns the XrML template of the license.</summary>
    /// <returns>The template.</returns>
    public override string ToString()
    {
        uint length = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetIssuanceLicenseTemplate(Handle.Value, ref length, null));
        var buffer = new char[length];
        fixed (char* data = buffer)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetIssuanceLicenseTemplate(Handle.Value, ref length, data));
        }

        return DrmText.FromBuffer(buffer);
    }

    /// <summary>Closes the handles of the license.</summary>
    public void Dispose()
    {
        try
        {
            for (var i = 0; i < _publishingHandles.Count; i++)
            {
                _publishingHandles[i].Dispose();
            }
        }
        finally
        {
            _publishingHandles.Clear();
            _handle?.Dispose();
            _handle = null;
        }
    }

    /// <summary>Adds the grants, names, application data, interval, content identifier and revocation point of the data to the license.</summary>
    /// <param name="data">The content of the license.</param>
    private void Populate(IssuanceLicenseData data)
    {
        if (data.RightValidityIntervalDays > 0)
        {
            _ = NativeMethods.DRMSetIntervalTime(Handle.Value, (uint)data.RightValidityIntervalDays);
        }

        for (var i = 0; i < data.Grants.Count; i++)
        {
            AddGrant(data.Grants[i]);
        }

        foreach (var entry in data.LocalizedNames)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMSetNameAndDescription(Handle.Value, false, checked((uint)entry.Key), entry.Value.Name, entry.Value.Description));
        }

        foreach (var entry in data.ApplicationData)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMSetApplicationSpecificData(Handle.Value, false, entry.Key, entry.Value));
        }

        if (data.ContentId != Guid.Empty)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMSetMetaData(Handle.Value, data.ContentId.ToString("B"), DrmConstants.ContentIdType, null, null, null, null));
        }

        if (data.RevocationPoint is not null)
        {
            SetRevocationPoint(data.RevocationPoint);
        }
    }

    /// <summary>Grants one right to one user.</summary>
    /// <param name="grant">The grant.</param>
    private void AddGrant(ContentGrant grant)
    {
        var right = CreateRight(grant);
        var user = GetHandleFromUser(grant.User);
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMAddRightWithUser(Handle.Value, right, user));
    }

    /// <summary>Creates the right of a grant.</summary>
    /// <param name="grant">The grant.</param>
    /// <returns>The right handle value, which the license keeps open.</returns>
    private uint CreateRight(ContentGrant grant)
    {
        uint right;
        int hr;
        if (grant.ValidFrom != DateTime.MinValue || grant.ValidUntil != DateTime.MaxValue)
        {
            var from = DrmSystemTime.FromDateTime(grant.ValidFrom);
            var until = DrmSystemTime.FromDateTime(grant.ValidUntil);
            hr = NativeMethods.DRMCreateRight(DrmRightNames.GetStringFromRight(grant.Right), &from, &until, 0, IntPtr.Zero, IntPtr.Zero, out right);
        }
        else
        {
            hr = NativeMethods.DRMCreateRight(DrmRightNames.GetStringFromRight(grant.Right), null, null, 0, IntPtr.Zero, IntPtr.Zero, out right);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return Keep(DrmHandleKind.Publishing, right);
    }

    /// <summary>Creates the user handle of a content user.</summary>
    /// <param name="user">The user.</param>
    /// <returns>The user handle value, which the license keeps open.</returns>
    private uint GetHandleFromUser(ContentUser user)
    {
        var typeName = user.AuthenticationType == AuthenticationType.WindowsPassport
            ? DrmConstants.UnspecifiedAuthenticationType
            : user.AuthenticationType.ToString();
        var isPersona = user.Equals(ContentUser.AnyoneUser) || user.Equals(ContentUser.OwnerUser);
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMCreateUser(user.Name, isPersona ? user.Name : null, typeName, out var handle));
        return Keep(DrmHandleKind.Publishing, handle);
    }

    /// <summary>Registers a handle that must stay open as long as the license.</summary>
    /// <param name="kind">The kind of handle.</param>
    /// <param name="value">The handle value.</param>
    /// <returns>The same handle value.</returns>
    private uint Keep(DrmHandleKind kind, uint value)
    {
        var wrapped = DrmSafeHandle.Wrap(kind, value) ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
        _publishingHandles.Add(wrapped);
        return value;
    }

    /// <summary>Sets the revocation point of the license.</summary>
    /// <param name="revocationPoint">The revocation point.</param>
    private void SetRevocationPoint(RevocationPoint revocationPoint)
    {
        var frequency = revocationPoint.Frequency;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMSetRevocationPoint(
            Handle.Value,
            false,
            revocationPoint.Id,
            revocationPoint.IdType,
            revocationPoint.Url?.AbsoluteUri,
            &frequency,
            revocationPoint.Name,
            revocationPoint.PublicKey));
    }
}
