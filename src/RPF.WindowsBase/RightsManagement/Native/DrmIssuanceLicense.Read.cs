// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/IssuanceLicense.cs.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Reads the content of an issuance license.</summary>
internal sealed unsafe partial class DrmIssuanceLicense
{
    /// <summary>Reads the referral information, owner, interval, grants, names, application data and revocation point of the license.</summary>
    /// <returns>The content of the license. The content identifier is not read; the caller sets it.</returns>
    internal IssuanceLicenseData ReadData()
    {
        var data = new IssuanceLicenseData();
        ReadReferralInfo(data);
        uint days = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetIntervalTime(Handle.Value, ref days));
        data.RightValidityIntervalDays = checked((int)days);
        ReadGrants(data);
        ReadNames(data);
        ReadApplicationData(data);
        data.RevocationPoint = ReadRevocationPoint();
        return data;
    }

    /// <summary>Reads the user of a user handle.</summary>
    /// <param name="user">The user handle value.</param>
    /// <returns>The content user.</returns>
    private static ContentUser GetUserFromHandle(uint user)
    {
        uint nameLength = 0;
        uint idLength = 0;
        uint idTypeLength = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetUserInfo(user, ref nameLength, null, ref idLength, null, ref idTypeLength, null));
        var name = DrmText.Allocate(nameLength);
        var id = DrmText.Allocate(idLength);
        var idType = DrmText.Allocate(idTypeLength);
        fixed (char* namePointer = name)
        fixed (char* idPointer = id)
        fixed (char* idTypePointer = idType)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetUserInfo(user, ref nameLength, namePointer, ref idLength, idPointer, ref idTypeLength, idTypePointer));
        }

        return CreateUser(DrmText.FromBufferOrNull(name), DrmText.FromBufferOrNull(id)?.ToUpperInvariant(), DrmText.FromBufferOrNull(idType));
    }

    /// <summary>Creates the content user that a user record describes.</summary>
    /// <param name="name">The user name.</param>
    /// <param name="id">The identifier in upper case.</param>
    /// <param name="idType">The identifier type.</param>
    /// <returns>The content user.</returns>
    /// <exception cref="RightsManagementException">The record is not a Windows, Passport, internal persona or unspecified user.</exception>
    private static ContentUser CreateUser(string? name, string? id, string? idType)
    {
        if (string.Equals(idType, nameof(AuthenticationType.Windows), StringComparison.OrdinalIgnoreCase))
        {
            return new(name!, AuthenticationType.Windows);
        }

        if (string.Equals(idType, nameof(AuthenticationType.Passport), StringComparison.OrdinalIgnoreCase))
        {
            return new(name!, AuthenticationType.Passport);
        }

        if (string.Equals(idType, nameof(AuthenticationType.Internal), StringComparison.OrdinalIgnoreCase))
        {
            if (id is not null && ContentUser.CompareToAnyone(id))
            {
                return ContentUser.AnyoneUser;
            }

            if (id is not null && ContentUser.CompareToOwner(id))
            {
                return ContentUser.OwnerUser;
            }
        }
        else if (string.Equals(idType, DrmConstants.UnspecifiedAuthenticationType, StringComparison.OrdinalIgnoreCase))
        {
            return new(name!, AuthenticationType.WindowsPassport);
        }

        throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);
    }

    /// <summary>Reads the right of a right handle.</summary>
    /// <param name="right">The right handle value.</param>
    /// <param name="validFrom">Receives the start of the validity.</param>
    /// <param name="validUntil">Receives the end of the validity.</param>
    /// <returns>The right, or <see langword="null"/> for a name that <see cref="ContentRight"/> does not define.</returns>
    private static ContentRight? GetRightFromHandle(uint right, out DateTime validFrom, out DateTime validUntil)
    {
        uint nameLength = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetRightInfo(right, ref nameLength, null, null, null));
        var name = new char[nameLength];
        var from = default(DrmSystemTime);
        var until = default(DrmSystemTime);
        fixed (char* namePointer = name)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetRightInfo(right, ref nameLength, namePointer, &from, &until));
        }

        validFrom = from.GetDateTime(DateTime.MinValue);
        validUntil = until.GetDateTime(DateTime.MaxValue);
        return DrmRightNames.GetRightFromString(DrmText.FromBuffer(name));
    }

    /// <summary>Reads the referral information and the owner.</summary>
    /// <param name="data">The content that receives the values.</param>
    private void ReadReferralInfo(IssuanceLicenseData data)
    {
        uint nameLength = 0;
        uint uriLength = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetIssuanceLicenseInfo(
            Handle.Value,
            null,
            null,
            (uint)DistributionPointInfo.ReferralInfo,
            ref nameLength,
            null,
            ref uriLength,
            null,
            out var firstOwner,
            out _));
        DrmSafeHandle.Wrap(DrmHandleKind.Publishing, firstOwner)?.Dispose();
        var name = DrmText.Allocate(nameLength);
        var uri = DrmText.Allocate(uriLength);
        var from = default(DrmSystemTime);
        var until = default(DrmSystemTime);
        uint owner;
        fixed (char* namePointer = name)
        fixed (char* uriPointer = uri)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetIssuanceLicenseInfo(
                Handle.Value,
                &from,
                &until,
                (uint)DistributionPointInfo.ReferralInfo,
                ref nameLength,
                namePointer,
                ref uriLength,
                uriPointer,
                out owner,
                out _));
        }

        data.ReferralInfoName = DrmText.FromBufferOrNull(name);
        var uriText = DrmText.FromBufferOrNull(uri);
        data.ReferralInfoUri = uriText is null ? null : new Uri(uriText);
        if (owner != 0)
        {
            _ = Keep(DrmHandleKind.Publishing, owner);
            data.Owner = GetUserFromHandle(owner);
        }
    }

    /// <summary>Reads the users and their rights.</summary>
    /// <param name="data">The content that receives the grants.</param>
    private void ReadGrants(IssuanceLicenseData data)
    {
        for (uint userIndex = 0; userIndex < uint.MaxValue; userIndex++)
        {
            var hr = NativeMethods.DRMGetUsers(Handle.Value, userIndex, out var userValue);
            if (hr == (int)RightsManagementFailureCode.NoMoreData)
            {
                return;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            _ = Keep(DrmHandleKind.Publishing, userValue);
            var user = GetUserFromHandle(userValue);
            ReadUserRights(data, userValue, user);
        }
    }

    /// <summary>Reads the rights of one user.</summary>
    /// <param name="data">The content that receives the grants.</param>
    /// <param name="userValue">The user handle value.</param>
    /// <param name="user">The user.</param>
    private void ReadUserRights(IssuanceLicenseData data, uint userValue, ContentUser user)
    {
        for (uint rightIndex = 0; rightIndex < uint.MaxValue; rightIndex++)
        {
            var hr = NativeMethods.DRMGetUserRights(Handle.Value, userValue, rightIndex, out var rightValue);
            if (hr == (int)RightsManagementFailureCode.NoMoreData)
            {
                return;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            _ = Keep(DrmHandleKind.Publishing, rightValue);
            var right = GetRightFromHandle(rightValue, out var validFrom, out var validUntil);
            if (right is not null)
            {
                data.Grants.Add(new(user, right.Value, validFrom, validUntil));
            }
        }
    }

    /// <summary>Reads the localized names and descriptions.</summary>
    /// <param name="data">The content that receives the pairs.</param>
    private void ReadNames(IssuanceLicenseData data)
    {
        for (uint index = 0; index < uint.MaxValue; index++)
        {
            uint nameLength = 0;
            uint descriptionLength = 0;
            var hr = NativeMethods.DRMGetNameAndDescription(Handle.Value, index, out var localeId, ref nameLength, null, ref descriptionLength, null);
            if (hr == (int)RightsManagementFailureCode.NoMoreData)
            {
                return;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            var name = DrmText.Allocate(nameLength);
            var description = DrmText.Allocate(descriptionLength);
            fixed (char* namePointer = name)
            fixed (char* descriptionPointer = description)
            {
                DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetNameAndDescription(Handle.Value, index, out localeId, ref nameLength, namePointer, ref descriptionLength, descriptionPointer));
            }

            data.LocalizedNames.Add(checked((int)localeId), new(DrmText.FromBufferOrNull(name)!, DrmText.FromBufferOrNull(description)!));
        }
    }

    /// <summary>Reads the application specific data.</summary>
    /// <param name="data">The content that receives the pairs.</param>
    private void ReadApplicationData(IssuanceLicenseData data)
    {
        for (uint index = 0; index < uint.MaxValue; index++)
        {
            uint nameLength = 0;
            uint valueLength = 0;
            var hr = NativeMethods.DRMGetApplicationSpecificData(Handle.Value, index, ref nameLength, null, ref valueLength, null);
            if (hr == (int)RightsManagementFailureCode.NoMoreData)
            {
                return;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            var name = DrmText.Allocate(nameLength);
            var value = DrmText.Allocate(valueLength);
            fixed (char* namePointer = name)
            fixed (char* valuePointer = value)
            {
                DrmErrors.ThrowOnErrorCode(NativeMethods.DRMGetApplicationSpecificData(Handle.Value, index, ref nameLength, namePointer, ref valueLength, valuePointer));
            }

            data.ApplicationData.Add(DrmText.FromBufferOrNull(name)!, DrmText.FromBufferOrNull(value)!);
        }
    }

    /// <summary>Reads the revocation point.</summary>
    /// <returns>The revocation point, or <see langword="null"/> when the license has none.</returns>
    private RevocationPoint? ReadRevocationPoint()
    {
        uint idLength = 0;
        uint idTypeLength = 0;
        uint urlLength = 0;
        uint nameLength = 0;
        uint keyLength = 0;
        var frequency = default(DrmSystemTime);
        var hr = NativeMethods.DRMGetRevocationPoint(Handle.Value, ref idLength, null, ref idTypeLength, null, ref urlLength, null, &frequency, ref nameLength, null, ref keyLength, null);
        if (hr == (int)RightsManagementFailureCode.RevocationInfoNotSet)
        {
            return null;
        }

        DrmErrors.ThrowOnErrorCode(hr);
        var id = DrmText.Allocate(idLength);
        var idType = DrmText.Allocate(idTypeLength);
        var url = DrmText.Allocate(urlLength);
        var name = DrmText.Allocate(nameLength);
        var key = DrmText.Allocate(keyLength);
        fixed (char* idPointer = id)
        fixed (char* idTypePointer = idType)
        fixed (char* urlPointer = url)
        fixed (char* namePointer = name)
        fixed (char* keyPointer = key)
        {
            hr = NativeMethods.DRMGetRevocationPoint(
                Handle.Value,
                ref idLength,
                idPointer,
                ref idTypeLength,
                idTypePointer,
                ref urlLength,
                urlPointer,
                &frequency,
                ref nameLength,
                namePointer,
                ref keyLength,
                keyPointer);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        var urlText = DrmText.FromBufferOrNull(url);
        return new()
        {
            Id = DrmText.FromBufferOrNull(id),
            IdType = DrmText.FromBufferOrNull(idType),
            Url = urlText is null ? null : new Uri(urlText),
            Name = DrmText.FromBufferOrNull(name),
            PublicKey = DrmText.FromBufferOrNull(key),
            Frequency = frequency,
        };
    }
}
