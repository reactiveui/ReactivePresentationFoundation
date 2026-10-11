// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/ClientSession.cs.

using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The rights management service of Windows, which is the AD RMS client library <c>msdrm.dll</c>.</summary>
[SupportedOSPlatform("windows")]
internal sealed class MsDrmClient : IRightsManagementClient
{
    /// <summary>Gets a value that indicates whether the service can be used. It is available because the library loaded.</summary>
    public bool IsAvailable => true;

    /// <summary>Creates a session for a user.</summary>
    /// <param name="user">The Windows or Passport user.</param>
    /// <param name="activationMode">Whether the certificates of the session are removed when it is disposed.</param>
    /// <returns>The session.</returns>
    public IRightsManagementSession CreateSession(ContentUser user, UserActivationMode activationMode) => new MsDrmSession(user, activationMode);

    /// <summary>Creates a session for the default user, which carries the machine activation.</summary>
    /// <param name="authentication">The authentication type of the default user.</param>
    /// <returns>The session.</returns>
    public IRightsManagementSession CreateDefaultSession(AuthenticationType authentication) =>
        new MsDrmSession(new(DrmConstants.DefaultUserName, authentication), UserActivationMode.Permanent);

    /// <summary>Reads the content identifier of a license chain.</summary>
    /// <param name="licenseChain">The use license chain.</param>
    /// <param name="contentId">Receives the content identifier, or <see langword="null"/>.</param>
    /// <param name="contentIdType">Receives the content identifier type, or <see langword="null"/>.</param>
    public void GetContentIdFromLicense(string licenseChain, out string? contentId, out string? contentIdType) =>
        DrmLicenseQueries.GetContentId(licenseChain, out contentId, out contentIdType);

    /// <summary>Reads the user that a certificate chain was issued to.</summary>
    /// <param name="certificateChain">The certificate chain.</param>
    /// <returns>The user.</returns>
    public ContentUser ExtractUserFromCertificateChain(string certificateChain) => DrmLicenseQueries.ExtractUserFromChain(certificateChain);

    /// <summary>Reads the application specific data of a use license chain.</summary>
    /// <param name="useLicenseChain">The use license chain.</param>
    /// <returns>The name and value pairs.</returns>
    public Dictionary<string, string> ExtractApplicationSpecificData(string useLicenseChain) => DrmLicenseQueries.ExtractApplicationData(useLicenseChain);

    /// <summary>Reads the content identifier of a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <returns>The content identifier, or <see langword="null"/>.</returns>
    public string? GetContentIdFromPublishLicense(string publishLicense) => DrmLicenseQueries.GetPublishLicenseContentId(publishLicense);

    /// <summary>Reads the URL that a use license is acquired from.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <returns>The URL, or <see langword="null"/>.</returns>
    public Uri? GetUseLicenseAcquisitionUri(string publishLicense)
    {
        DrmLicenseQueries.GetDistributionPoint(publishLicense, DrmConstants.DistributionPointLicenseAcquisition, out _, out var address);
        return address is null ? null : new(address);
    }

    /// <summary>Reads the referral information of a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <param name="name">Receives the referral name, or <see langword="null"/>.</param>
    /// <param name="uri">Receives the referral URI, or <see langword="null"/>.</param>
    public void GetReferralInfo(string publishLicense, out string? name, out Uri? uri)
    {
        DrmLicenseQueries.GetDistributionPoint(publishLicense, DrmConstants.DistributionPointReferralInfo, out name, out var address);
        uri = address is null ? null : new(address);
    }

    /// <summary>Parses an XrML publish license template.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The content of the template.</returns>
    public IssuanceLicenseData ReadTemplate(string template)
    {
        using var license = new DrmIssuanceLicense(new() { ContentId = Guid.NewGuid() }, template, null);
        return license.ReadData();
    }

    /// <summary>Writes the XrML publish license template for a license.</summary>
    /// <param name="data">The content of the license.</param>
    /// <returns>The template.</returns>
    public string WriteTemplate(IssuanceLicenseData data)
    {
        using var license = new DrmIssuanceLicense(data, null, null);
        return license.ToString();
    }

    /// <summary>Creates the client when the AD RMS library can be loaded.</summary>
    /// <returns>The client, or <see langword="null"/> when <c>msdrm.dll</c> is not installed.</returns>
    internal static MsDrmClient? TryCreate()
    {
        if (!NativeLibrary.TryLoad(DrmConstants.LibraryName, typeof(MsDrmClient).Assembly, DllImportSearchPath.System32, out var library))
        {
            return null;
        }

        NativeLibrary.Free(library);
        return new();
    }
}
