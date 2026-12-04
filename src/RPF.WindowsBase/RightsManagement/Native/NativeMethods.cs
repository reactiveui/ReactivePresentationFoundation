// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/PrivateUnsafeNativeMethods.cs.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The source-generated imports of the AD RMS client library. Handles are 32-bit values; out buffers are caller-pinned.</summary>
[SupportedOSPlatform("windows")]
internal static unsafe partial class NativeMethods
{
    /// <summary>Creates a client session for a group identity.</summary>
    /// <param name="callback">The status callback.</param>
    /// <param name="callbackVersion">The callback version.</param>
    /// <param name="groupIdProviderType">The identity provider type.</param>
    /// <param name="groupId">The identity.</param>
    /// <param name="session">Receives the session handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateClientSession(
        delegate* unmanaged[Stdcall]<uint, int, nint, nint, int> callback,
        uint callbackVersion,
        string? groupIdProviderType,
        string? groupId,
        out uint session);

    /// <summary>Closes a session handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCloseSession(uint handle);

    /// <summary>Closes a general handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCloseHandle(uint handle);

    /// <summary>Closes a query handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCloseQueryHandle(uint handle);

    /// <summary>Closes an environment handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCloseEnvironmentHandle(uint handle);

    /// <summary>Closes a publishing handle.</summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMClosePubHandle(uint handle);

    /// <summary>Loads the secure environment.</summary>
    /// <param name="securityProviderType">The provider type.</param>
    /// <param name="specification">How the provider is specified.</param>
    /// <param name="securityProvider">The provider path.</param>
    /// <param name="manifestCredentials">The application manifest.</param>
    /// <param name="machineCredentials">The machine certificate chain.</param>
    /// <param name="environment">Receives the environment handle.</param>
    /// <param name="defaultLibrary">Receives the default library handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMInitEnvironment(
        uint securityProviderType,
        uint specification,
        string? securityProvider,
        string? manifestCredentials,
        string? machineCredentials,
        out uint environment,
        out uint defaultLibrary);

    /// <summary>Tests whether the machine or the user is activated.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="flags">The activation flags.</param>
    /// <param name="server">The activation server, or null.</param>
    /// <returns>Zero when activated.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMIsActivated(uint session, uint flags, DrmActivationServerInfo* server);

    /// <summary>Starts an activation, which completes through the callback.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="flags">The activation flags.</param>
    /// <param name="languageId">The language identifier.</param>
    /// <param name="server">The activation server, or null.</param>
    /// <param name="context">The context that the callback receives.</param>
    /// <param name="parentWindow">The parent window handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMActivate(uint session, uint flags, uint languageId, DrmActivationServerInfo* server, nint context, nint parentWindow);

    /// <summary>Creates a license storage session for an issuance license.</summary>
    /// <param name="environment">The environment handle.</param>
    /// <param name="defaultLibrary">The default library handle.</param>
    /// <param name="clientSession">The client session handle.</param>
    /// <param name="flags">The flags, zero.</param>
    /// <param name="issuanceLicense">The signed publish license.</param>
    /// <param name="storageSession">Receives the storage session handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateLicenseStorageSession(
        uint environment,
        uint defaultLibrary,
        uint clientSession,
        uint flags,
        string? issuanceLicense,
        out uint storageSession);

    /// <summary>Starts a license acquisition, which completes through the callback.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="flags">The acquisition flags.</param>
    /// <param name="groupIdentityCredential">The group identity certificate chain.</param>
    /// <param name="requestedRights">Reserved, null.</param>
    /// <param name="customData">Reserved, null.</param>
    /// <param name="url">The service URL, or null for the URL in the license.</param>
    /// <param name="context">The context that the callback receives.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMAcquireLicense(
        uint session,
        uint flags,
        string? groupIdentityCredential,
        string? requestedRights,
        string? customData,
        string? url,
        nint context);

    /// <summary>Returns one license of a session.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="flags">The license kind.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="shared">Receives whether the license is shared.</param>
    /// <param name="length">The buffer length in characters, updated to the required length.</param>
    /// <param name="data">The buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMEnumerateLicense(
        uint session,
        uint flags,
        uint index,
        [MarshalAs(UnmanagedType.Bool)] ref bool shared,
        ref uint length,
        char* data);

    /// <summary>Returns the URL of a service.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="serviceType">The service kind.</param>
    /// <param name="serviceLocation">Where to look.</param>
    /// <param name="issuanceLicense">The issuance license, or null.</param>
    /// <param name="length">The buffer length in characters, updated to the required length.</param>
    /// <param name="url">The buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetServiceLocation(
        uint session,
        uint serviceType,
        uint serviceLocation,
        string? issuanceLicense,
        ref uint length,
        char* url);

    /// <summary>Returns one certificate of a chain.</summary>
    /// <param name="chain">The certificate chain.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="length">The buffer length in characters, updated to the required length.</param>
    /// <param name="certificate">The buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMDeconstructCertificateChain(string chain, uint index, ref uint length, char* certificate);

    /// <summary>Parses an unbound license into a query tree.</summary>
    /// <param name="certificate">The license.</param>
    /// <param name="queryRoot">Receives the query handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMParseUnboundLicense(string certificate, out uint queryRoot);

    /// <summary>Returns a sub-object of a bound license query.</summary>
    /// <param name="queryRoot">The query handle.</param>
    /// <param name="subObjectType">The sub-object type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="subQuery">Receives the sub-object handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetBoundLicenseObject(uint queryRoot, string subObjectType, uint index, out uint subQuery);

    /// <summary>Returns a sub-object of an unbound license query.</summary>
    /// <param name="queryRoot">The query handle.</param>
    /// <param name="subObjectType">The sub-object type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="subQuery">Receives the sub-object handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetUnboundLicenseObject(uint queryRoot, string subObjectType, uint index, out uint subQuery);

    /// <summary>Returns an attribute of an unbound license query.</summary>
    /// <param name="queryRoot">The query handle.</param>
    /// <param name="attributeType">The attribute type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="encodingType">Receives the encoding.</param>
    /// <param name="size">The buffer size in bytes, updated to the required size.</param>
    /// <param name="buffer">The buffer, or null to query the size.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetUnboundLicenseAttribute(
        uint queryRoot,
        string attributeType,
        uint index,
        out uint encodingType,
        ref uint size,
        byte* buffer);

    /// <summary>Returns an attribute of a bound license query.</summary>
    /// <param name="queryRoot">The query handle.</param>
    /// <param name="attributeType">The attribute type.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="encodingType">Receives the encoding.</param>
    /// <param name="size">The buffer size in bytes, updated to the required size.</param>
    /// <param name="buffer">The buffer, or null to query the size.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetBoundLicenseAttribute(
        uint queryRoot,
        string attributeType,
        uint index,
        out uint encodingType,
        ref uint size,
        byte* buffer);

    /// <summary>Creates an issuance license.</summary>
    /// <param name="timeFrom">The start of validity, or null.</param>
    /// <param name="timeUntil">The end of validity, or null.</param>
    /// <param name="referralInfoName">The referral name.</param>
    /// <param name="referralInfoUrl">The referral URL.</param>
    /// <param name="owner">The owner handle, or zero.</param>
    /// <param name="issuanceLicense">An XrML template to start from, or null.</param>
    /// <param name="boundLicense">A bound license that decrypts the template, or zero.</param>
    /// <param name="issuanceLicenseHandle">Receives the issuance license handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateIssuanceLicense(
        DrmSystemTime* timeFrom,
        DrmSystemTime* timeUntil,
        string? referralInfoName,
        string? referralInfoUrl,
        uint owner,
        string? issuanceLicense,
        uint boundLicense,
        out uint issuanceLicenseHandle);

    /// <summary>Creates a user.</summary>
    /// <param name="userName">The display name.</param>
    /// <param name="userId">The identifier, or null.</param>
    /// <param name="userIdType">The identifier type.</param>
    /// <param name="user">Receives the user handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateUser(string? userName, string? userId, string? userIdType, out uint user);

    /// <summary>Returns a user of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="user">Receives the user handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetUsers(uint issuanceLicense, uint index, out uint user);

    /// <summary>Returns a right of a user.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="user">The user handle.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="right">Receives the right handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetUserRights(uint issuanceLicense, uint user, uint index, out uint right);

    /// <summary>Returns the name, identifier and identifier type of a user.</summary>
    /// <param name="user">The user handle.</param>
    /// <param name="nameLength">The name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="idLength">The identifier length in characters, updated to the required length.</param>
    /// <param name="id">The identifier buffer, or null.</param>
    /// <param name="idTypeLength">The identifier type length in characters, updated to the required length.</param>
    /// <param name="idType">The identifier type buffer, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetUserInfo(uint user, ref uint nameLength, char* name, ref uint idLength, char* id, ref uint idTypeLength, char* idType);

    /// <summary>Returns the name and validity of a right.</summary>
    /// <param name="right">The right handle.</param>
    /// <param name="nameLength">The name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="timeFrom">Receives the start of validity, or null.</param>
    /// <param name="timeUntil">Receives the end of validity, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetRightInfo(uint right, ref uint nameLength, char* name, DrmSystemTime* timeFrom, DrmSystemTime* timeUntil);

    /// <summary>Creates a right.</summary>
    /// <param name="rightName">The right name.</param>
    /// <param name="timeFrom">The start of validity, or null.</param>
    /// <param name="timeUntil">The end of validity, or null.</param>
    /// <param name="extendedInfoCount">The number of extended information pairs, zero.</param>
    /// <param name="extendedInfoNames">The extended information names, null.</param>
    /// <param name="extendedInfoValues">The extended information values, null.</param>
    /// <param name="right">Receives the right handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateRight(
        string rightName,
        DrmSystemTime* timeFrom,
        DrmSystemTime* timeUntil,
        uint extendedInfoCount,
        nint extendedInfoNames,
        nint extendedInfoValues,
        out uint right);

    /// <summary>Returns the XrML template of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="length">The buffer length in characters, updated to the required length.</param>
    /// <param name="template">The buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetIssuanceLicenseTemplate(uint issuanceLicense, ref uint length, char* template);

    /// <summary>Grants a right to a user.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="right">The right handle.</param>
    /// <param name="user">The user handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMAddRightWithUser(uint issuanceLicense, uint right, uint user);

    /// <summary>Sets the content metadata of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="contentId">The content identifier.</param>
    /// <param name="contentIdType">The content identifier type.</param>
    /// <param name="skuId">The stock keeping unit identifier, null.</param>
    /// <param name="skuIdType">The stock keeping unit type, null.</param>
    /// <param name="contentType">The content type, null.</param>
    /// <param name="contentName">The content name, null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMSetMetaData(
        uint issuanceLicense,
        string? contentId,
        string? contentIdType,
        string? skuId,
        string? skuIdType,
        string? contentType,
        string? contentName);

    /// <summary>Returns the general information of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="timeFrom">Receives the start of validity, or null.</param>
    /// <param name="timeUntil">Receives the end of validity, or null.</param>
    /// <param name="flags">The distribution point kind.</param>
    /// <param name="nameLength">The distribution point name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="uriLength">The distribution point URI length in characters, updated to the required length.</param>
    /// <param name="uri">The URI buffer, or null.</param>
    /// <param name="owner">Receives the owner handle.</param>
    /// <param name="official">Receives whether the license is official.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetIssuanceLicenseInfo(
        uint issuanceLicense,
        DrmSystemTime* timeFrom,
        DrmSystemTime* timeUntil,
        uint flags,
        ref uint nameLength,
        char* name,
        ref uint uriLength,
        char* uri,
        out uint owner,
        [MarshalAs(UnmanagedType.Bool)] out bool official);

    /// <summary>Returns the path of the security provider.</summary>
    /// <param name="flags">Unused, zero.</param>
    /// <param name="typeLength">The type length in characters, updated to the required length.</param>
    /// <param name="type">The type buffer, or null.</param>
    /// <param name="pathLength">The path length in characters, updated to the required length.</param>
    /// <param name="path">The path buffer, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetSecurityProvider(uint flags, ref uint typeLength, char* type, ref uint pathLength, char* path);

    /// <summary>Deletes a license from the session store.</summary>
    /// <param name="session">The session handle.</param>
    /// <param name="licenseId">The license identifier.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMDeleteLicense(uint session, string licenseId);

    /// <summary>Adds or removes a localized name and description.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="delete">Whether to delete the entry.</param>
    /// <param name="localeId">The locale identifier.</param>
    /// <param name="name">The name.</param>
    /// <param name="description">The description.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMSetNameAndDescription(
        uint issuanceLicense,
        [MarshalAs(UnmanagedType.Bool)] bool delete,
        uint localeId,
        string? name,
        string? description);

    /// <summary>Returns a localized name and description.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="localeId">Receives the locale identifier.</param>
    /// <param name="nameLength">The name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="descriptionLength">The description length in characters, updated to the required length.</param>
    /// <param name="description">The description buffer, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetNameAndDescription(
        uint issuanceLicense,
        uint index,
        out uint localeId,
        ref uint nameLength,
        char* name,
        ref uint descriptionLength,
        char* description);

    /// <summary>Starts the signing of an issuance license, which completes through the callback.</summary>
    /// <param name="environment">The environment handle.</param>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="flags">The signing flags.</param>
    /// <param name="symmetricKey">The content key, or null to generate one.</param>
    /// <param name="symmetricKeyByteCount">The length of the content key.</param>
    /// <param name="symmetricKeyType">The key type.</param>
    /// <param name="clientLicensorCertificate">The client licensor certificate.</param>
    /// <param name="callback">The status callback.</param>
    /// <param name="url">The publishing URL, null when offline.</param>
    /// <param name="context">The context that the callback receives.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetSignedIssuanceLicense(
        uint environment,
        uint issuanceLicense,
        uint flags,
        byte* symmetricKey,
        uint symmetricKeyByteCount,
        string? symmetricKeyType,
        string? clientLicensorCertificate,
        delegate* unmanaged[Stdcall]<uint, int, nint, nint, int> callback,
        string? url,
        nint context);

    /// <summary>Returns the owner license of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="length">The buffer length in characters, updated to the required length.</param>
    /// <param name="ownerLicense">The buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetOwnerLicense(uint issuanceLicense, ref uint length, char* ownerLicense);

    /// <summary>Binds a use license to a right.</summary>
    /// <param name="environment">The environment handle.</param>
    /// <param name="parameters">The binding parameters.</param>
    /// <param name="licenseChain">The use license chain.</param>
    /// <param name="boundLicense">Receives the bound license handle.</param>
    /// <param name="errorLog">Receives the error log handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateBoundLicense(
        uint environment,
        DrmBoundLicenseParams* parameters,
        string licenseChain,
        out uint boundLicense,
        out uint errorLog);

    /// <summary>Creates a decryptor for a bound license.</summary>
    /// <param name="boundLicense">The bound license handle.</param>
    /// <param name="right">The right name.</param>
    /// <param name="auxLibrary">Zero.</param>
    /// <param name="auxPlugin">Null.</param>
    /// <param name="decryptor">Receives the decryptor handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateEnablingBitsDecryptor(uint boundLicense, string right, uint auxLibrary, string? auxPlugin, out uint decryptor);

    /// <summary>Creates an encryptor for a bound license.</summary>
    /// <param name="boundLicense">The bound license handle.</param>
    /// <param name="right">The right name.</param>
    /// <param name="auxLibrary">Zero.</param>
    /// <param name="auxPlugin">Null.</param>
    /// <param name="encryptor">Receives the encryptor handle.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMCreateEnablingBitsEncryptor(uint boundLicense, string right, uint auxLibrary, string? auxPlugin, out uint encryptor);

    /// <summary>Decrypts a block range.</summary>
    /// <param name="decryptor">The decryptor handle.</param>
    /// <param name="position">The position of the first byte in the stream.</param>
    /// <param name="inputByteCount">The length of the input.</param>
    /// <param name="input">The input.</param>
    /// <param name="outputByteCount">The output length, updated to the required length.</param>
    /// <param name="output">The output buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMDecrypt(uint decryptor, uint position, uint inputByteCount, byte* input, ref uint outputByteCount, byte* output);

    /// <summary>Encrypts a block range.</summary>
    /// <param name="encryptor">The encryptor handle.</param>
    /// <param name="position">The position of the first byte in the stream.</param>
    /// <param name="inputByteCount">The length of the input.</param>
    /// <param name="input">The input.</param>
    /// <param name="outputByteCount">The output length, updated to the required length.</param>
    /// <param name="output">The output buffer, or null to query the length.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMEncrypt(uint encryptor, uint position, uint inputByteCount, byte* input, ref uint outputByteCount, byte* output);

    /// <summary>Returns an attribute of a coder.</summary>
    /// <param name="handle">The coder handle.</param>
    /// <param name="attributeType">The attribute type.</param>
    /// <param name="encodingType">Receives the encoding.</param>
    /// <param name="size">The buffer size in bytes, updated to the required size.</param>
    /// <param name="buffer">The buffer, or null to query the size.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetInfo(uint handle, string attributeType, out uint encodingType, ref uint size, byte* buffer);

    /// <summary>Returns an application specific name and value pair.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="index">The zero-based index.</param>
    /// <param name="nameLength">The name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="valueLength">The value length in characters, updated to the required length.</param>
    /// <param name="value">The value buffer, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetApplicationSpecificData(
        uint issuanceLicense,
        uint index,
        ref uint nameLength,
        char* name,
        ref uint valueLength,
        char* value);

    /// <summary>Adds or removes an application specific name and value pair.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="delete">Whether to delete the entry.</param>
    /// <param name="name">The name.</param>
    /// <param name="value">The value.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMSetApplicationSpecificData(uint issuanceLicense, [MarshalAs(UnmanagedType.Bool)] bool delete, string? name, string? value);

    /// <summary>Returns the validity interval of the rights in days.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="days">Receives the days.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetIntervalTime(uint issuanceLicense, ref uint days);

    /// <summary>Sets the validity interval of the rights in days.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="days">The days.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMSetIntervalTime(uint issuanceLicense, uint days);

    /// <summary>Returns the revocation point of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="idLength">The identifier length in characters, updated to the required length.</param>
    /// <param name="id">The identifier buffer, or null.</param>
    /// <param name="idTypeLength">The identifier type length in characters, updated to the required length.</param>
    /// <param name="idType">The identifier type buffer, or null.</param>
    /// <param name="urlLength">The URL length in characters, updated to the required length.</param>
    /// <param name="url">The URL buffer, or null.</param>
    /// <param name="frequency">Receives the refresh frequency.</param>
    /// <param name="nameLength">The name length in characters, updated to the required length.</param>
    /// <param name="name">The name buffer, or null.</param>
    /// <param name="publicKeyLength">The public key length in characters, updated to the required length.</param>
    /// <param name="publicKey">The public key buffer, or null.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMGetRevocationPoint(
        uint issuanceLicense,
        ref uint idLength,
        char* id,
        ref uint idTypeLength,
        char* idType,
        ref uint urlLength,
        char* url,
        DrmSystemTime* frequency,
        ref uint nameLength,
        char* name,
        ref uint publicKeyLength,
        char* publicKey);

    /// <summary>Sets or removes the revocation point of an issuance license.</summary>
    /// <param name="issuanceLicense">The issuance license handle.</param>
    /// <param name="delete">Whether to delete the revocation point.</param>
    /// <param name="id">The identifier.</param>
    /// <param name="idType">The identifier type.</param>
    /// <param name="url">The URL.</param>
    /// <param name="frequency">The refresh frequency.</param>
    /// <param name="name">The name.</param>
    /// <param name="publicKey">The public key.</param>
    /// <returns>The result code.</returns>
    [LibraryImport(DrmConstants.LibraryName, StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    internal static partial int DRMSetRevocationPoint(
        uint issuanceLicense,
        [MarshalAs(UnmanagedType.Bool)] bool delete,
        string? id,
        string? idType,
        string? url,
        DrmSystemTime* frequency,
        string? name,
        string? publicKey);
}
