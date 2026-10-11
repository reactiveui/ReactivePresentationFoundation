// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/RevocationPoint.cs.

using System.Security.RightsManagement;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The content of an issuance license that crosses between the public license types and the rights management service.</summary>
internal sealed class IssuanceLicenseData
{
    /// <summary>Gets or sets the owner of the license, or <see langword="null"/> for none.</summary>
    internal ContentUser? Owner { get; set; }

    /// <summary>Gets or sets the referral name.</summary>
    internal string? ReferralInfoName { get; set; }

    /// <summary>Gets or sets the referral URI.</summary>
    internal Uri? ReferralInfoUri { get; set; }

    /// <summary>Gets or sets the content identifier.</summary>
    internal Guid ContentId { get; set; }

    /// <summary>Gets or sets the number of days that a bound right stays valid; zero means not defined.</summary>
    internal int RightValidityIntervalDays { get; set; }

    /// <summary>Gets or sets the revocation point, or <see langword="null"/> for none.</summary>
    internal RevocationPoint? RevocationPoint { get; set; }

    /// <summary>Gets the grants of the license.</summary>
    internal List<ContentGrant> Grants { get; } = [];

    /// <summary>Gets the localized name and description pairs by locale identifier.</summary>
    internal Dictionary<int, LocalizedNameDescriptionPair> LocalizedNames { get; } = [];

    /// <summary>Gets the application specific name and value pairs.</summary>
    internal Dictionary<string, string> ApplicationData { get; } = [];
}
