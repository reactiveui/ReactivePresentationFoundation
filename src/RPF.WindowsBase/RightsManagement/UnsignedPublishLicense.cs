// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a publish license that has not been signed, which specifies the rights granted to users of protected content.</summary>
public class UnsignedPublishLicense
{
    /// <summary>The initial capacity of the localized name and description dictionary.</summary>
    private const int LocalizedNameDescriptionCapacity = 10;

    /// <summary>The initial capacity of the application specific data dictionary.</summary>
    private const int ApplicationDataCapacity = 5;

    /// <summary>The application specific data, created on first use.</summary>
    private Dictionary<string, string> _applicationSpecificData;

    /// <summary>Initializes a new instance of the <see cref="UnsignedPublishLicense"/> class that is empty and has a new content identifier.</summary>
    public UnsignedPublishLicense()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="UnsignedPublishLicense"/> class from an XrML publish license template.</summary>
    /// <param name="publishLicenseTemplate">The XrML publish license template.</param>
    /// <exception cref="ArgumentNullException"><paramref name="publishLicenseTemplate"/> is <see langword="null"/>.</exception>
    /// <exception cref="RightsManagementException">The template is not valid.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public UnsignedPublishLicense(string publishLicenseTemplate)
        : this()
    {
        ArgumentNullException.ThrowIfNull(publishLicenseTemplate);

        Apply(RightsManagementPlatform.GetClient("UnsignedPublishLicense(string)").ReadTemplate(publishLicenseTemplate));
    }

    /// <summary>Initializes a new instance of the <see cref="UnsignedPublishLicense"/> class from the content of a decrypted license.</summary>
    /// <param name="data">The content of the license.</param>
    internal UnsignedPublishLicense(IssuanceLicenseData data)
        : this()
    {
        Apply(data);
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

    /// <summary>Gets or sets the number of days that a bound right stays valid; zero means not defined.</summary>
    internal int RightValidityIntervalDays { get; set; }

    /// <summary>Gets the application specific data of the license.</summary>
    internal IDictionary<string, string> ApplicationSpecificDataDictionary => _applicationSpecificData ??= [with(capacity: ApplicationDataCapacity)];

    /// <summary>Gets or sets the revocation point of the license.</summary>
    internal RevocationPoint RevocationPoint { get; set; }

    /// <summary>Signs the publish license and produces the author use license.</summary>
    /// <param name="secureEnvironment">The secure environment that signs the license.</param>
    /// <param name="authorUseLicense">When this method returns, the use license that the author can use.</param>
    /// <returns>The signed publish license.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="secureEnvironment"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="secureEnvironment"/> has been disposed.</exception>
    /// <exception cref="RightsManagementException">The user has no client licensor certificate, or the service failed.</exception>
    public PublishLicense Sign(SecureEnvironment secureEnvironment, out UseLicense authorUseLicense)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);

        // WPF checks the environment only when no owner is set; RPF rejects a disposed environment in both cases.
        secureEnvironment.CheckDisposed();

        var data = ToData(Owner ?? secureEnvironment.User);
        return secureEnvironment.GetSession("UnsignedPublishLicense.Sign").SignIssuanceLicense(data, out authorUseLicense);
    }

    /// <summary>Returns the XrML publish license template for this instance.</summary>
    /// <returns>The XrML template.</returns>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public override string ToString() =>
        RightsManagementPlatform.GetClient("UnsignedPublishLicense.ToString").WriteTemplate(ToData(Owner));

    /// <summary>Takes over the content of a license that the service parsed.</summary>
    /// <param name="data">The content.</param>
    private void Apply(IssuanceLicenseData data)
    {
        ReferralInfoName = data.ReferralInfoName;
        ReferralInfoUri = data.ReferralInfoUri;
        Owner = data.Owner;
        RightValidityIntervalDays = data.RightValidityIntervalDays;
        for (var i = 0; i < data.Grants.Count; i++)
        {
            Grants.Add(data.Grants[i]);
        }

        foreach (var entry in data.LocalizedNames)
        {
            LocalizedNameDescriptionDictionary.Add(entry.Key, entry.Value);
        }

        foreach (var entry in data.ApplicationData)
        {
            ApplicationSpecificDataDictionary.Add(entry.Key, entry.Value);
        }

        RevocationPoint = data.RevocationPoint;
    }

    /// <summary>Copies the license to the form that the service takes.</summary>
    /// <param name="owner">The owner to record.</param>
    /// <returns>The content of the license.</returns>
    private IssuanceLicenseData ToData(ContentUser owner)
    {
        var data = new IssuanceLicenseData
        {
            Owner = owner,
            ReferralInfoName = ReferralInfoName,
            ReferralInfoUri = ReferralInfoUri,
            ContentId = ContentId,
            RightValidityIntervalDays = RightValidityIntervalDays,
            RevocationPoint = RevocationPoint,
        };
        foreach (var grant in Grants)
        {
            data.Grants.Add(grant);
        }

        foreach (var entry in LocalizedNameDescriptionDictionary)
        {
            data.LocalizedNames.Add(entry.Key, entry.Value);
        }

        foreach (var entry in ApplicationSpecificDataDictionary)
        {
            data.ApplicationData.Add(entry.Key, entry.Value);
        }

        return data;
    }
}
