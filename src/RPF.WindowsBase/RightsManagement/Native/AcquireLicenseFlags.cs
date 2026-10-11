// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The flags of <c>DRMAcquireLicense</c>.</summary>
[Flags]
internal enum AcquireLicenseFlags : uint
{
    /// <summary>No flag is set.</summary>
    None = 0,

    /// <summary>Acquire non-silently.</summary>
    NonSilent = 0x01,

    /// <summary>Do not persist the license.</summary>
    NoPersist = 0x02,

    /// <summary>Cancel the previous request.</summary>
    Cancel = 0x04,

    /// <summary>Fetch advisories.</summary>
    FetchAdvisory = 0x08,

    /// <summary>Display no authentication user interface.</summary>
    NoUI = 0x10,
}
