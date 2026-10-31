// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a signed publish license that lists the rights, users and metadata for protected content.</summary>
public class PublishLicense
{
    /// <summary>The serialized XrML publish license.</summary>
    private readonly string _serializedPublishLicense;

    /// <summary>The referral name supplied by the publisher.</summary>
    private readonly string _referralInfoName;

    /// <summary>The referral URI supplied by the publisher.</summary>
    private readonly Uri _referralInfoUri;

    /// <summary>The content identifier of the protected content.</summary>
    private readonly Guid _contentId;

    /// <summary>The URI from which a use license is acquired.</summary>
    private readonly Uri _useLicenseAcquisitionUri;

    /// <summary>Initializes a new instance of the <see cref="PublishLicense"/> class from its serialized form.</summary>
    /// <param name="signedPublishLicense">The serialized signed publish license.</param>
    /// <exception cref="ArgumentNullException"><paramref name="signedPublishLicense"/> is <see langword="null"/>.</exception>
    /// <exception cref="PlatformNotSupportedException">
    /// Parsing the XrML license needs the Windows Rights Management service, which RPF does not implement.
    /// </exception>
    public PublishLicense(string signedPublishLicense)
    {
        ArgumentNullException.ThrowIfNull(signedPublishLicense);

        throw RightsManagementPlatform.Unsupported("PublishLicense(string)");
    }

    /// <summary>Initializes a new instance of the <see cref="PublishLicense"/> class from fields that were already parsed.</summary>
    /// <param name="serializedPublishLicense">The serialized signed publish license.</param>
    /// <param name="contentId">The content identifier of the protected content.</param>
    /// <param name="referralInfoName">The referral name supplied by the publisher.</param>
    /// <param name="referralInfoUri">The referral URI supplied by the publisher.</param>
    /// <param name="useLicenseAcquisitionUri">The URI from which a use license is acquired.</param>
    internal PublishLicense(string serializedPublishLicense, Guid contentId, string referralInfoName, Uri referralInfoUri, Uri useLicenseAcquisitionUri)
    {
        _serializedPublishLicense = serializedPublishLicense;
        _contentId = contentId;
        _referralInfoName = referralInfoName;
        _referralInfoUri = referralInfoUri;
        _useLicenseAcquisitionUri = useLicenseAcquisitionUri;
    }

    /// <summary>Gets the referral name supplied by the publisher to the consumer.</summary>
    public string ReferralInfoName => _referralInfoName;

    /// <summary>Gets the referral URI supplied by the publisher, commonly a mailto: URI for the content author.</summary>
    public Uri ReferralInfoUri => _referralInfoUri;

    /// <summary>Gets the content identifier that matches this license to its content and use licenses.</summary>
    public Guid ContentId => _contentId;

    /// <summary>Gets the URI that <see cref="AcquireUseLicense(SecureEnvironment)"/> uses to request a use license.</summary>
    public Uri UseLicenseAcquisitionUrl => _useLicenseAcquisitionUri;

    /// <summary>Decrypts the unsigned publish license that the publisher encrypted into this license.</summary>
    /// <param name="cryptoProvider">The crypto provider from a bound use license with owner or view-rights-data rights.</param>
    /// <returns>The unsigned publish license.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="cryptoProvider"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="cryptoProvider"/> has been disposed.</exception>
    /// <exception cref="RightsManagementException"><paramref name="cryptoProvider"/> has no owner or view-rights-data grant.</exception>
    /// <exception cref="PlatformNotSupportedException">Decryption needs the Windows Rights Management service, which RPF does not implement.</exception>
    public UnsignedPublishLicense DecryptUnsignedPublishLicense(CryptoProvider cryptoProvider)
    {
        ArgumentNullException.ThrowIfNull(cryptoProvider);

        return cryptoProvider.DecryptPublishLicense(_serializedPublishLicense);
    }

    /// <summary>Acquires a use license for this publish license.</summary>
    /// <param name="secureEnvironment">The secure environment of the user that requests the use license.</param>
    /// <returns>The use license.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="secureEnvironment"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="secureEnvironment"/> has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Acquiring a use license needs the Windows Rights Management service, which RPF does not implement.</exception>
    public UseLicense AcquireUseLicense(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);
        secureEnvironment.CheckDisposed();

        throw RightsManagementPlatform.Unsupported("PublishLicense.AcquireUseLicense");
    }

    /// <summary>Acquires a use license without displaying the Windows network authentication dialog.</summary>
    /// <param name="secureEnvironment">The secure environment of the user that requests the use license.</param>
    /// <returns>The use license.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="secureEnvironment"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="secureEnvironment"/> has been disposed.</exception>
    /// <exception cref="PlatformNotSupportedException">Acquiring a use license needs the Windows Rights Management service, which RPF does not implement.</exception>
    public UseLicense AcquireUseLicenseNoUI(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);
        secureEnvironment.CheckDisposed();

        throw RightsManagementPlatform.Unsupported("PublishLicense.AcquireUseLicenseNoUI");
    }

    /// <summary>Returns the serialized XrML string that was used to create this publish license.</summary>
    /// <returns>The serialized publish license.</returns>
    public override string ToString() => _serializedPublishLicense;
}
