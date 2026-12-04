// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The flags of <c>DRMGetSignedIssuanceLicense</c>.</summary>
[Flags]
internal enum SignIssuanceLicenseFlags : uint
{
    /// <summary>No flag is set.</summary>
    None = 0,

    /// <summary>Sign online.</summary>
    Online = 0x01,

    /// <summary>Sign offline.</summary>
    Offline = 0x02,

    /// <summary>Cancel the previous request.</summary>
    Cancel = 0x04,

    /// <summary>Sign a server issuance license.</summary>
    ServerIssuanceLicense = 0x08,

    /// <summary>Generate the content key.</summary>
    AutoGenerateKey = 0x10,

    /// <summary>Do not persist the owner license.</summary>
    OwnerLicenseNoPersist = 0x20,
}
