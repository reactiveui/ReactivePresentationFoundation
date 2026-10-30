// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents publish license information before it is signed.</summary>
public class UnsignedPublishLicense
{
    /// <summary>The initial capacity of the localized name and description dictionary.</summary>
    private const int LocalizedNameDescriptionCapacity = 10;

    /// <summary>Initializes a new instance of the <see cref="UnsignedPublishLicense"/> class that is empty and has a new content identifier.</summary>
    public UnsignedPublishLicense()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UnsignedPublishLicense"/> class from an XrML publish license template.</summary>
    /// <param name="publishLicenseTemplate">The XrML publish license template.</param>
    /// <exception cref="ArgumentNullException"><paramref name="publishLicenseTemplate"/> is <see langword="null"/>.</exception>
    /// <exception cref="PlatformNotSupportedException">
    /// Parsing the XrML template needs the Windows Rights Management service, which RPF does not implement.
    /// </exception>
    public UnsignedPublishLicense(string publishLicenseTemplate)
        : this()
    {
        ArgumentNullException.ThrowIfNull(publishLicenseTemplate);

        throw RightsManagementPlatform.Unsupported("UnsignedPublishLicense(string)");
    }

    /// <summary>Gets or sets the user that owns the publish license.</summary>
    /// <remarks>When no owner is set, <see cref="Sign"/> uses the user of the secure environment.</remarks>
    public ContentUser Owner { get; set; }

    /// <summary>Gets or sets the referral name that lets consumers contact the publisher.</summary>
    public string ReferralInfoName { get; set; }

    /// <summary>Gets or sets the referral URI that lets consumers contact the publisher.</summary>
    public Uri ReferralInfoUri { get; set; }

    /// <summary>Gets or sets the content identifier that matches this license to its content and use licenses.</summary>
    public Guid ContentId { get; set; } = Guid.NewGuid();

    /// <summary>Gets the collection that assigns rights to users.</summary>
    public ICollection<ContentGrant> Grants { get; } = new Collection<ContentGrant>();

    /// <summary>Gets the localized name and description pairs, keyed by locale identifier.</summary>
    public IDictionary<int, LocalizedNameDescriptionPair> LocalizedNameDescriptionDictionary
    {
        get => field ??= new Dictionary<int, LocalizedNameDescriptionPair>(LocalizedNameDescriptionCapacity);
    }

    /// <summary>Signs the publish license and produces the author use license.</summary>
    /// <param name="secureEnvironment">The secure environment that signs the license.</param>
    /// <param name="authorUseLicense">When this method returns, the use license that the author can use.</param>
    /// <returns>The signed publish license.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="secureEnvironment"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">
    /// The owner is not set and <paramref name="secureEnvironment"/> has been disposed.
    /// </exception>
    /// <exception cref="PlatformNotSupportedException">Signing needs the Windows Rights Management service, which RPF does not implement.</exception>
    public PublishLicense Sign(SecureEnvironment secureEnvironment, out UseLicense authorUseLicense)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // WPF reads the environment user only when no owner is set, so a disposed environment fails here only in that case.
        _ = Owner ?? secureEnvironment.User;

        throw RightsManagementPlatform.Unsupported("UnsignedPublishLicense.Sign");
    }

    /// <summary>Returns the XrML publish license template for this instance.</summary>
    /// <returns>The XrML template.</returns>
    /// <exception cref="PlatformNotSupportedException">Serializing the XrML template needs the Windows Rights Management service, which RPF does not implement.</exception>
    public override string ToString() => throw RightsManagementPlatform.Unsupported("UnsignedPublishLicense.ToString");
}
