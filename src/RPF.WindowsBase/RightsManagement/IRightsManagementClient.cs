// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The rights management service that the public types use. Windows implements it through the AD RMS client, tests through a fake.</summary>
internal interface IRightsManagementClient
{
    /// <summary>Gets a value that indicates whether the service can be used on this system.</summary>
    bool IsAvailable { get; }

    /// <summary>Creates a session for a user.</summary>
    /// <param name="user">The Windows or Passport user.</param>
    /// <param name="activationMode">Whether the certificates of the session are removed when it is disposed.</param>
    /// <returns>The session.</returns>
    IRightsManagementSession CreateSession(ContentUser user, UserActivationMode activationMode);

    /// <summary>Creates a session for the default user, which carries the machine activation.</summary>
    /// <param name="authentication">The authentication type of the default user.</param>
    /// <returns>The session.</returns>
    IRightsManagementSession CreateDefaultSession(AuthenticationType authentication);

    /// <summary>Reads the content identifier of a license chain.</summary>
    /// <param name="licenseChain">The use license chain.</param>
    /// <param name="contentId">Receives the content identifier, or <see langword="null"/>.</param>
    /// <param name="contentIdType">Receives the content identifier type, or <see langword="null"/>.</param>
    void GetContentIdFromLicense(string licenseChain, out string? contentId, out string? contentIdType);

    /// <summary>Reads the user that a certificate chain was issued to.</summary>
    /// <param name="certificateChain">The certificate chain.</param>
    /// <returns>The user.</returns>
    ContentUser ExtractUserFromCertificateChain(string certificateChain);

    /// <summary>Reads the application specific data of a use license chain.</summary>
    /// <param name="useLicenseChain">The use license chain.</param>
    /// <returns>The name and value pairs.</returns>
    Dictionary<string, string> ExtractApplicationSpecificData(string useLicenseChain);

    /// <summary>Reads the content identifier of a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <returns>The content identifier, or <see langword="null"/>.</returns>
    string? GetContentIdFromPublishLicense(string publishLicense);

    /// <summary>Reads the URL that a use license is acquired from.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <returns>The URL, or <see langword="null"/>.</returns>
    Uri? GetUseLicenseAcquisitionUri(string publishLicense);

    /// <summary>Reads the referral information of a publish license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <param name="name">Receives the referral name, or <see langword="null"/>.</param>
    /// <param name="uri">Receives the referral URI, or <see langword="null"/>.</param>
    void GetReferralInfo(string publishLicense, out string? name, out Uri? uri);

    /// <summary>Parses an XrML publish license template.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The content of the template.</returns>
    IssuanceLicenseData ReadTemplate(string template);

    /// <summary>Writes the XrML publish license template for a license.</summary>
    /// <param name="data">The content of the license.</param>
    /// <returns>The template.</returns>
    string WriteTemplate(IssuanceLicenseData data);
}
