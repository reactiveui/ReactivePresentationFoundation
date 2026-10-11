// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;

namespace RPF.WindowsBase.Tests;

/// <summary>Provides fixtures and exception capture for the System.Security.RightsManagement parity tests.</summary>
internal static class RightsManagementParityHelpers
{
    /// <summary>The SMTP address used by the Windows and Passport fixtures.</summary>
    internal const string UserAddress = "author@example.com";

    /// <summary>The application manifest used by the secure environment fixtures.</summary>
    internal const string ApplicationManifest = "<manifest/>";

    /// <summary>The serialized publish license used by the publish license fixtures.</summary>
    internal const string PublishLicenseXml = "<publishLicense/>";

    /// <summary>The serialized use license used by the use license fixtures.</summary>
    internal const string UseLicenseXml = "<useLicense/>";

    /// <summary>The referral name used by the publish license fixtures.</summary>
    internal const string ReferralName = "Author";

    /// <summary>The referral URI used by the publish license fixtures.</summary>
    internal const string ReferralUri = "mailto:author@example.com";

    /// <summary>The use license acquisition URI used by the publish license fixtures.</summary>
    internal const string AcquisitionUri = "https://licensing.example.com/acquire";

    /// <summary>Creates a Windows authenticated user.</summary>
    /// <returns>The user.</returns>
    internal static ContentUser WindowsUser() => new(UserAddress, AuthenticationType.Windows);

    /// <summary>Creates a Passport authenticated user.</summary>
    /// <returns>The user.</returns>
    internal static ContentUser PassportUser() => new(UserAddress, AuthenticationType.Passport);

    /// <summary>Creates a secure environment for a user without contacting the Rights Management service.</summary>
    /// <param name="user">The user of the environment.</param>
    /// <returns>The secure environment.</returns>
    internal static SecureEnvironment CreateEnvironment(ContentUser user) => new(ApplicationManifest, user);

    /// <summary>Creates a crypto provider that holds one grant for each supplied right, all owned by the owner persona.</summary>
    /// <param name="rights">The rights to bind.</param>
    /// <returns>The crypto provider.</returns>
    internal static CryptoProvider CreateCryptoProvider(params ContentRight[] rights)
    {
        List<ContentGrant> grants = [with(capacity: rights.Length)];
        foreach (var right in rights)
        {
            grants.Add(new(ContentUser.OwnerUser, right));
        }

        return new(grants);
    }

    /// <summary>Creates a publish license from already parsed fields.</summary>
    /// <param name="contentId">The content identifier.</param>
    /// <returns>The publish license.</returns>
    internal static PublishLicense CreatePublishLicense(Guid contentId) => new(
        PublishLicenseXml,
        contentId,
        ReferralName,
        new Uri(ReferralUri),
        new Uri(AcquisitionUri));

    /// <summary>Creates a use license from already parsed fields.</summary>
    /// <param name="contentId">The content identifier.</param>
    /// <param name="owner">The owner recorded in the license.</param>
    /// <returns>The use license.</returns>
    internal static UseLicense CreateUseLicense(Guid contentId, ContentUser owner)
    {
        Dictionary<string, string> applicationData = new() { ["NOLICCACHE"] = "1" };
        return new(UseLicenseXml, contentId, owner, applicationData);
    }

    /// <summary>Runs an action and returns the exception of the expected type that it throws.</summary>
    /// <typeparam name="TException">The expected exception type.</typeparam>
    /// <param name="action">The action that throws.</param>
    /// <returns>The thrown exception.</returns>
    /// <exception cref="InvalidOperationException">The action completed without throwing a <typeparamref name="TException"/>.</exception>
    internal static TException CaptureException<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            return exception;
        }

        throw new InvalidOperationException($"Expected {typeof(TException).Name} but the action completed.");
    }
}
