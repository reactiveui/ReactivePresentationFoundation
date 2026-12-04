// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The distribution point kinds of <c>DRMGetIssuanceLicenseInfo</c>.</summary>
internal enum DistributionPointInfo
{
    /// <summary>The license acquisition point.</summary>
    LicenseAcquisition = 0,

    /// <summary>The publishing point.</summary>
    Publishing = 1,

    /// <summary>The referral information.</summary>
    ReferralInfo = 2,
}
