// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using MS.Internal.Security.RightsManagement;

namespace System.Security.RightsManagement;

#nullable disable
/// <summary>Represents a use license, which lets an application exercise the rights in protected content.</summary>
public class UseLicense
{
    /// <summary>The serialized XrML use license.</summary>
    private readonly string _serializedUseLicense;

    /// <summary>The content identifier of the protected content.</summary>
    private readonly Guid _contentId;

    /// <summary>The owner recorded in the license certificate chain.</summary>
    private readonly ContentUser _owner;

    /// <summary>The application-specific data pairs carried by the license.</summary>
    private readonly IDictionary<string, string> _applicationData;

    /// <summary>Initializes a new instance of the <see cref="UseLicense"/> class from its serialized form.</summary>
    /// <param name="useLicense">The serialized use license.</param>
    /// <exception cref="ArgumentNullException"><paramref name="useLicense"/> is <see langword="null"/>.</exception>
    /// <exception cref="RightsManagementException">The license is not a valid use license.</exception>
    /// <exception cref="PlatformNotSupportedException">The Windows Rights Management client is not available.</exception>
    public UseLicense(string useLicense)
    {
        ArgumentNullException.ThrowIfNull(useLicense);

        var client = RightsManagementPlatform.GetClient("UseLicense(string)");
        _serializedUseLicense = useLicense;
        client.GetContentIdFromLicense(useLicense, out var contentId, out _);
        _contentId = new(contentId ?? throw new RightsManagementException(RightsManagementFailureCode.InvalidLicense));
        _owner = client.ExtractUserFromCertificateChain(useLicense);
        _applicationData = new ReadOnlyDictionary<string, string>(client.ExtractApplicationSpecificData(useLicense));
    }

    /// <summary>Initializes a new instance of the <see cref="UseLicense"/> class from fields that were already parsed.</summary>
    /// <param name="serializedUseLicense">The serialized use license.</param>
    /// <param name="contentId">The content identifier of the protected content.</param>
    /// <param name="owner">The owner recorded in the license certificate chain.</param>
    /// <param name="applicationData">The application-specific data pairs carried by the license.</param>
    internal UseLicense(string serializedUseLicense, Guid contentId, ContentUser owner, IDictionary<string, string> applicationData)
    {
        _serializedUseLicense = serializedUseLicense;
        _contentId = contentId;
        _owner = owner;
        _applicationData = new ReadOnlyDictionary<string, string>(applicationData);
    }

    /// <summary>Gets the owner of the content recorded in the license.</summary>
    public ContentUser Owner => _owner;

    /// <summary>Gets the content identifier that matches this license to its content and publish licenses.</summary>
    public Guid ContentId => _contentId;

    /// <summary>Gets the application-specific data pairs.</summary>
    /// <remarks>
    /// The pair "Allow_Server_Editing" / "True" lets a server reuse the content key. The pair "NOLICCACHE" / "1" asks
    /// applications not to embed the use license into the document.
    /// </remarks>
    public IDictionary<string, string> ApplicationData => _applicationData;

    /// <summary>Binds the use license to the secure environment so that its rights can be exercised.</summary>
    /// <param name="secureEnvironment">The secure environment of the user that binds the license.</param>
    /// <returns>A crypto provider that exposes the bound grants.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="secureEnvironment"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException"><paramref name="secureEnvironment"/> has been disposed.</exception>
    /// <exception cref="RightsManagementException">No identity of the machine could bind a right.</exception>
    public CryptoProvider Bind(SecureEnvironment secureEnvironment)
    {
        ArgumentNullException.ThrowIfNull(secureEnvironment);
        secureEnvironment.CheckDisposed();

        return new(secureEnvironment.GetSession("UseLicense.Bind").BindUseLicense(_serializedUseLicense));
    }

    /// <summary>Determines whether the specified object is a use license with the same serialized form.</summary>
    /// <param name="x">The object to compare.</param>
    /// <returns><see langword="true"/> when the object has the same type and serialized form; otherwise <see langword="false"/>.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF UseLicense.Equals(object) parameter is named x, and the WPF API wins.")]
    [SuppressMessage("Style", "SST1318", Justification = "The canonical WPF UseLicense.Equals(object) parameter is named x, and the WPF API wins.")]
    public override bool Equals(object x)
    {
        if (x is not UseLicense other || x.GetType() != GetType())
        {
            return false;
        }

        return string.Equals(_serializedUseLicense, other._serializedUseLicense, StringComparison.Ordinal);
    }

    /// <summary>Gets a hash code that is consistent with <see cref="Equals(object)"/>.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => _serializedUseLicense.GetHashCode();

    /// <summary>Returns the serialized XrML string that was used to create this use license.</summary>
    /// <returns>The serialized use license.</returns>
    public override string ToString() => _serializedUseLicense;
}
