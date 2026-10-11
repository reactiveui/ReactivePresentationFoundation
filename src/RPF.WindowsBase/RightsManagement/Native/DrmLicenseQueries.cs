// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

using System.Runtime.Versioning;
using System.Security.RightsManagement;
using System.Text;

namespace MS.Internal.Security.RightsManagement;

/// <summary>Reads the properties of licenses and certificates through the unbound license query functions of the AD RMS client.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe class DrmLicenseQueries
{
    /// <summary>The size in bytes of the terminating character of a UTF-16 attribute.</summary>
    private const int TerminatorSize = sizeof(char);

    /// <summary>Returns one certificate of a chain.</summary>
    /// <param name="certificateChain">The chain.</param>
    /// <param name="index">The zero-based index of the certificate.</param>
    /// <returns>The certificate.</returns>
    internal static string GetChainElement(string certificateChain, int index)
    {
        uint length = 0;
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMDeconstructCertificateChain(certificateChain, (uint)index, ref length, null));
        var buffer = new char[length];
        fixed (char* data = buffer)
        {
            DrmErrors.ThrowOnErrorCode(NativeMethods.DRMDeconstructCertificateChain(certificateChain, (uint)index, ref length, data));
        }

        return DrmText.FromBuffer(buffer);
    }

    /// <summary>Parses an unbound license into a query handle.</summary>
    /// <param name="certificate">The license or certificate.</param>
    /// <returns>The query handle, which the caller disposes.</returns>
    internal static DrmSafeHandle Parse(string certificate)
    {
        DrmErrors.ThrowOnErrorCode(NativeMethods.DRMParseUnboundLicense(certificate, out var query));
        return DrmSafeHandle.Wrap(DrmHandleKind.Query, query) ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
    }

    /// <summary>Gets a sub-object of a query and reports a missing one through the result code.</summary>
    /// <param name="parent">The parent query handle.</param>
    /// <param name="objectType">The sub-object type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="child">Receives the sub-object handle, or <see langword="null"/> on failure.</param>
    /// <returns>The result code.</returns>
    internal static int TryGetObject(DrmSafeHandle parent, string objectType, uint index, out DrmSafeHandle? child)
    {
        var hr = NativeMethods.DRMGetUnboundLicenseObject(parent.Value, objectType, index, out var value);
        child = hr >= 0 ? DrmSafeHandle.Wrap(DrmHandleKind.Query, value) : null;
        return hr;
    }

    /// <summary>Gets a sub-object of a query and throws when it is missing.</summary>
    /// <param name="parent">The parent query handle.</param>
    /// <param name="objectType">The sub-object type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The sub-object handle, which the caller disposes.</returns>
    internal static DrmSafeHandle GetObject(DrmSafeHandle parent, string objectType, uint index)
    {
        DrmErrors.ThrowOnErrorCode(TryGetObject(parent, objectType, index, out var child));
        return child ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidHandle);
    }

    /// <summary>Reads a string attribute of an unbound license.</summary>
    /// <param name="query">The query handle.</param>
    /// <param name="attributeType">The attribute type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <returns>The value, or <see langword="null"/> when the attribute is missing or empty.</returns>
    internal static string? GetStringAttribute(DrmSafeHandle query, string attributeType, uint index)
    {
        uint size = 0;
        var hr = NativeMethods.DRMGetUnboundLicenseAttribute(query.Value, attributeType, index, out _, ref size, null);
        if (hr == (int)RightsManagementFailureCode.QueryReportsNoResults)
        {
            return null;
        }

        DrmErrors.ThrowOnErrorCode(hr);
        if (size < TerminatorSize)
        {
            return null;
        }

        var buffer = new byte[checked((int)size)];
        fixed (byte* data = buffer)
        {
            hr = NativeMethods.DRMGetUnboundLicenseAttribute(query.Value, attributeType, index, out _, ref size, data);
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return Encoding.Unicode.GetString(buffer, 0, buffer.Length - TerminatorSize);
    }

    /// <summary>Reads a time attribute of an unbound license.</summary>
    /// <param name="query">The query handle.</param>
    /// <param name="attributeType">The attribute type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="defaultValue">The value for a missing time.</param>
    /// <returns>The time, or <paramref name="defaultValue"/>.</returns>
    internal static DateTime GetDateTimeAttribute(DrmSafeHandle query, string attributeType, uint index, DateTime defaultValue)
    {
        var size = (uint)DrmSystemTime.Size;
        var buffer = new byte[DrmSystemTime.Size];
        uint encoding;
        int hr;
        fixed (byte* data = buffer)
        {
            hr = NativeMethods.DRMGetUnboundLicenseAttribute(query.Value, attributeType, index, out encoding, ref size, data);
        }

        if (encoding != (uint)LicenseAttributeEncoding.Time)
        {
            throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense);
        }

        if (DrmErrors.IsEndOfData(hr))
        {
            return defaultValue;
        }

        DrmErrors.ThrowOnErrorCode(hr);
        return DrmSystemTime.FromBytes(buffer).GetDateTime(defaultValue);
    }

    /// <summary>Reads the user that a certificate was issued to.</summary>
    /// <param name="certificate">The certificate.</param>
    /// <returns>The Windows or Passport user.</returns>
    internal static ContentUser ExtractUser(string certificate)
    {
        using var root = Parse(certificate);
        using var principal = GetObject(root, DrmConstants.QueryIssuedPrincipal, 0);
        var name = GetStringAttribute(principal, DrmConstants.QueryName, 0);
        var authenticationType = GetStringAttribute(principal, DrmConstants.QueryIdType, 0);
        return string.Equals(nameof(AuthenticationType.Windows), authenticationType, StringComparison.OrdinalIgnoreCase)
            ? new(name!, AuthenticationType.Windows)
            : new(name!, AuthenticationType.Passport);
    }

    /// <summary>Reads the user that the first certificate of a chain was issued to.</summary>
    /// <param name="certificateChain">The chain.</param>
    /// <returns>The user.</returns>
    internal static ContentUser ExtractUserFromChain(string certificateChain) => ExtractUser(GetChainElement(certificateChain, 0));

    /// <summary>Reads the time at which the first certificate of a chain was issued.</summary>
    /// <param name="certificateChain">The chain.</param>
    /// <param name="defaultValue">The value for a missing time.</param>
    /// <returns>The issue time.</returns>
    internal static DateTime ExtractIssuedTimeFromChain(string certificateChain, DateTime defaultValue)
    {
        using var root = Parse(GetChainElement(certificateChain, 0));
        return GetDateTimeAttribute(root, DrmConstants.QueryIssuedTime, 0, defaultValue);
    }

    /// <summary>Reads the identifier of the first certificate of a chain.</summary>
    /// <param name="certificateChain">The chain.</param>
    /// <returns>The identifier, or <see langword="null"/>.</returns>
    internal static string? ExtractCertificateIdFromChain(string certificateChain)
    {
        using var root = Parse(GetChainElement(certificateChain, 0));
        return GetStringAttribute(root, DrmConstants.QueryIdValue, 0);
    }

    /// <summary>Reads the application specific data of the first license of a chain.</summary>
    /// <param name="useLicenseChain">The use license chain.</param>
    /// <returns>The name and value pairs.</returns>
    internal static Dictionary<string, string> ExtractApplicationData(string useLicenseChain)
    {
        var data = new Dictionary<string, string>(StringComparer.Ordinal);
        using var root = Parse(GetChainElement(useLicenseChain, 0));
        for (uint index = 0; index < uint.MaxValue; index++)
        {
            var name = GetStringAttribute(root, DrmConstants.QueryAppDataName, index);
            if (name is null)
            {
                break;
            }

            data.Add(name, GetStringAttribute(root, DrmConstants.QueryAppDataValue, index)!);
        }

        return data;
    }

    /// <summary>Reads the content identifier of the first license of a chain.</summary>
    /// <param name="useLicenseChain">The use license chain.</param>
    /// <param name="contentId">Receives the identifier.</param>
    /// <param name="contentIdType">Receives the identifier type.</param>
    internal static void GetContentId(string useLicenseChain, out string? contentId, out string? contentIdType)
    {
        using var root = Parse(GetChainElement(useLicenseChain, 0));
        using var work = GetObject(root, DrmConstants.QueryWork, 0);
        contentIdType = GetStringAttribute(work, DrmConstants.QueryIdType, 0);
        contentId = GetStringAttribute(work, DrmConstants.QueryIdValue, 0);
    }

    /// <summary>Reads the content identifier of a publish license.</summary>
    /// <param name="publishLicense">The license.</param>
    /// <returns>The identifier, or <see langword="null"/>.</returns>
    internal static string? GetPublishLicenseContentId(string publishLicense)
    {
        using var root = Parse(publishLicense);
        using var work = GetObject(root, DrmConstants.QueryWork, 0);
        return GetStringAttribute(work, DrmConstants.QueryIdValue, 0);
    }

    /// <summary>Reads the name and address of the distribution point of a type.</summary>
    /// <param name="publishLicense">The license.</param>
    /// <param name="distributionPointType">The type of distribution point.</param>
    /// <param name="name">Receives the name, or <see langword="null"/>.</param>
    /// <param name="address">Receives the address, or <see langword="null"/>.</param>
    internal static void GetDistributionPoint(string publishLicense, string distributionPointType, out string? name, out string? address)
    {
        name = null;
        address = null;
        using var root = Parse(publishLicense);
        for (uint index = 0; index < uint.MaxValue; index++)
        {
            var hr = TryGetObject(root, DrmConstants.QueryDistributionPoint, index, out var point);
            if (hr == (int)RightsManagementFailureCode.QueryReportsNoResults)
            {
                return;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            using (point)
            {
                if (!string.Equals(GetStringAttribute(point!, DrmConstants.QueryObjectType, 0), distributionPointType, StringComparison.Ordinal))
                {
                    continue;
                }

                name = GetStringAttribute(point!, DrmConstants.QueryName, 0);
                address = GetStringAttribute(point!, DrmConstants.QueryAddressValue, 0);
                return;
            }
        }
    }

    /// <summary>Reads the rights of the first rights group of the work of a use license.</summary>
    /// <param name="useLicenseChain">The use license chain.</param>
    /// <param name="rightsGroupName">Receives the name of the rights group.</param>
    /// <returns>The rights with their validity.</returns>
    internal static List<DrmRightInfo> GetRights(string useLicenseChain, out string? rightsGroupName)
    {
        var rights = new List<DrmRightInfo>();
        using var root = Parse(GetChainElement(useLicenseChain, 0));
        using var work = GetObject(root, DrmConstants.QueryWork, 0);
        using var group = GetObject(work, DrmConstants.QueryRightsGroup, 0);
        rightsGroupName = GetStringAttribute(group, DrmConstants.QueryName, 0);
        for (uint index = 0; index < uint.MaxValue; index++)
        {
            var hr = TryGetObject(group, DrmConstants.QueryRight, index, out var right);
            if (DrmErrors.IsEndOfData(hr))
            {
                break;
            }

            DrmErrors.ThrowOnErrorCode(hr);
            using (right)
            {
                rights.Add(ReadRight(right!));
            }
        }

        return rights;
    }

    /// <summary>Reads one right with its time range.</summary>
    /// <param name="right">The right query handle.</param>
    /// <returns>The right.</returns>
    private static DrmRightInfo ReadRight(DrmSafeHandle right)
    {
        var name = GetStringAttribute(right, DrmConstants.QueryName, 0);
        var from = DateTime.MinValue;
        var until = DateTime.MaxValue;
        var hr = TryGetObject(right, DrmConstants.QueryConditionList, 0, out var conditions);
        if (hr < 0)
        {
            return new(name, from, until);
        }

        using (conditions)
        {
            hr = TryGetObject(conditions!, DrmConstants.QueryRangeTimeCondition, 0, out var range);
            if (DrmErrors.IsEndOfData(hr))
            {
                return new(name, from, until);
            }

            DrmErrors.ThrowOnErrorCode(hr);
            using (range)
            {
                from = GetDateTimeAttribute(range!, DrmConstants.QueryFromTime, 0, DateTime.MinValue);
                until = GetDateTimeAttribute(range!, DrmConstants.QueryUntilTime, 0, DateTime.MaxValue);
            }
        }

        return new(name, from, until);
    }
}
