// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The client of a system without a rights management service. Nothing reaches its members because the platform class reports the missing service first.</summary>
internal sealed class UnavailableRightsManagementClient : IRightsManagementClient
{
    /// <summary>Gets a value that indicates whether the service can be used, which it cannot.</summary>
    public bool IsAvailable => false;

    /// <summary>Gets the only instance.</summary>
    internal static UnavailableRightsManagementClient Instance { get; } = new();

    /// <summary>Reports that no session can be created.</summary>
    /// <param name="user">The user.</param>
    /// <param name="activationMode">The activation mode.</param>
    /// <returns>Nothing; it always throws.</returns>
    public IRightsManagementSession CreateSession(ContentUser user, UserActivationMode activationMode) => throw RightsManagementPlatform.Unsupported(nameof(CreateSession));

    /// <summary>Reports that no session for the default user can be created.</summary>
    /// <param name="authentication">The authentication type.</param>
    /// <returns>Nothing; it always throws.</returns>
    public IRightsManagementSession CreateDefaultSession(AuthenticationType authentication) => throw RightsManagementPlatform.Unsupported(nameof(CreateDefaultSession));

    /// <summary>Reports that the content identifier of a license chain cannot be read.</summary>
    /// <param name="licenseChain">The license.</param>
    /// <param name="contentId">Receives nothing.</param>
    /// <param name="contentIdType">Receives nothing as well.</param>
    public void GetContentIdFromLicense(string licenseChain, out string? contentId, out string? contentIdType) => throw RightsManagementPlatform.Unsupported(nameof(GetContentIdFromLicense));

    /// <summary>Reports that no certificate can be read.</summary>
    /// <param name="certificateChain">The certificate chain.</param>
    /// <returns>Nothing; it always throws.</returns>
    public ContentUser ExtractUserFromCertificateChain(string certificateChain) => throw RightsManagementPlatform.Unsupported(nameof(ExtractUserFromCertificateChain));

    /// <summary>Reports that the application data of a use license cannot be read.</summary>
    /// <param name="useLicenseChain">The license.</param>
    /// <returns>Nothing; it always throws.</returns>
    public Dictionary<string, string> ExtractApplicationSpecificData(string useLicenseChain) => throw RightsManagementPlatform.Unsupported(nameof(ExtractApplicationSpecificData));

    /// <summary>Reports that the content identifier of a publish license cannot be read.</summary>
    /// <param name="publishLicense">The license.</param>
    /// <returns>Nothing; it always throws.</returns>
    public string? GetContentIdFromPublishLicense(string publishLicense) => throw RightsManagementPlatform.Unsupported(nameof(GetContentIdFromPublishLicense));

    /// <summary>Reports that the acquisition address of a publish license cannot be read.</summary>
    /// <param name="publishLicense">The license.</param>
    /// <returns>Nothing; it always throws.</returns>
    public Uri? GetUseLicenseAcquisitionUri(string publishLicense) => throw RightsManagementPlatform.Unsupported(nameof(GetUseLicenseAcquisitionUri));

    /// <summary>Reports that the referral information of a publish license cannot be read.</summary>
    /// <param name="publishLicense">The license.</param>
    /// <param name="name">Receives no name.</param>
    /// <param name="uri">Receives no address.</param>
    public void GetReferralInfo(string publishLicense, out string? name, out Uri? uri) => throw RightsManagementPlatform.Unsupported(nameof(GetReferralInfo));

    /// <summary>Reports that no template can be read.</summary>
    /// <param name="template">The template.</param>
    /// <returns>Nothing; it always throws.</returns>
    public IssuanceLicenseData ReadTemplate(string template) => throw RightsManagementPlatform.Unsupported(nameof(ReadTemplate));

    /// <summary>Reports that no template can be written.</summary>
    /// <param name="data">The license content.</param>
    /// <returns>Nothing; it always throws.</returns>
    public string WriteTemplate(IssuanceLicenseData data) => throw RightsManagementPlatform.Unsupported(nameof(WriteTemplate));
}
