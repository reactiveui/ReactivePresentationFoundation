// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>A session of one user with the rights management service.</summary>
internal interface IRightsManagementSession : IDisposable
{
    /// <summary>Tests whether the machine is activated.</summary>
    /// <returns><see langword="true"/> when the machine certificate is present.</returns>
    bool IsMachineActivated();

    /// <summary>Activates the machine without user interface.</summary>
    void ActivateMachine();

    /// <summary>Tests whether the user of the session is activated.</summary>
    /// <returns><see langword="true"/> when a group identity certificate of the user is present.</returns>
    bool IsUserActivated();

    /// <summary>Activates the user.</summary>
    /// <param name="authentication">The authentication type.</param>
    /// <param name="activationMode">Whether the certificate is temporary.</param>
    /// <returns>The activated user.</returns>
    ContentUser ActivateUser(AuthenticationType authentication, UserActivationMode activationMode);

    /// <summary>Acquires the client licensor certificate that offline publishing needs.</summary>
    void AcquireClientLicensorCertificate();

    /// <summary>Loads the secure environment for an application manifest.</summary>
    /// <param name="applicationManifest">The application manifest.</param>
    void BuildSecureEnvironment(string applicationManifest);

    /// <summary>Lists the certificates of a user.</summary>
    /// <param name="user">The user.</param>
    /// <param name="certificateKind">The kind of certificate: <see cref="EnumerateLicenseFlags.ClientLicensor"/> or <see cref="EnumerateLicenseFlags.GroupIdentity"/>.</param>
    /// <returns>The identifiers of the certificates that were issued to the user.</returns>
    List<string> EnumerateUsersCertificateIds(ContentUser user, EnumerateLicenseFlags certificateKind);

    /// <summary>Lists the users of all group identity certificates on the machine.</summary>
    /// <returns>The users, in the order of the certificates.</returns>
    List<ContentUser> EnumerateGroupIdentityUsers();

    /// <summary>Deletes a license from the store.</summary>
    /// <param name="licenseId">The license identifier.</param>
    void DeleteLicense(string licenseId);

    /// <summary>Signs a publish license.</summary>
    /// <param name="data">The content of the license.</param>
    /// <param name="authorUseLicense">Receives the use license of the author.</param>
    /// <returns>The signed publish license.</returns>
    PublishLicense SignIssuanceLicense(IssuanceLicenseData data, out UseLicense authorUseLicense);

    /// <summary>Acquires a use license.</summary>
    /// <param name="publishLicense">The signed publish license.</param>
    /// <param name="noUI">Whether no authentication dialog may be shown.</param>
    /// <returns>The use license.</returns>
    UseLicense AcquireUseLicense(string publishLicense, bool noUI);

    /// <summary>Binds a use license to the identities of the machine.</summary>
    /// <param name="useLicense">The serialized use license.</param>
    /// <returns>The crypto provider for the rights that bound, owned by the session.</returns>
    IRightsManagementCryptoProvider BindUseLicense(string useLicense);
}
