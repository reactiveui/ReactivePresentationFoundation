// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsStructures.cs.

using System.Runtime.InteropServices;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The <c>DRMBOUNDLICENSEPARAMS</c> structure that <c>DRMCreateBoundLicense</c> reads. The text members are addresses of UTF-16 strings that the caller keeps pinned.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct DrmBoundLicenseParams
{
    /// <summary>Gets or sets the structure version.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the enabling principal handle.</summary>
    internal uint EnablingPrincipal { get; set; }

    /// <summary>Gets or sets the secure store handle.</summary>
    internal uint SecureStore { get; set; }

    /// <summary>Gets or sets the address of the right to bind.</summary>
    internal nint RightsRequested { get; set; }

    /// <summary>Gets or sets the address of the rights group to bind.</summary>
    internal nint RightsGroup { get; set; }

    /// <summary>Gets or sets the version of the content identifier.</summary>
    internal uint ContentIdVersion { get; set; }

    /// <summary>Gets or sets the address of the type of the content identifier.</summary>
    internal nint ContentIdType { get; set; }

    /// <summary>Gets or sets the address of the content identifier.</summary>
    internal nint ContentId { get; set; }

    /// <summary>Gets or sets the number of authenticators, reserved and zero.</summary>
    internal uint AuthenticatorCount { get; set; }

    /// <summary>Gets or sets the authenticator handles, reserved and null.</summary>
    internal nint Authenticators { get; set; }

    /// <summary>Gets or sets the address of the credentials of the default enabling principal.</summary>
    internal nint DefaultEnablingPrincipalCredentials { get; set; }

    /// <summary>Gets or sets the binding flags.</summary>
    internal uint Flags { get; set; }
}
