// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The license kinds that <c>DRMEnumerateLicense</c> returns.</summary>
[Flags]
internal enum EnumerateLicenseFlags : uint
{
    /// <summary>No flag is set.</summary>
    None = 0,

    /// <summary>Machine certificates.</summary>
    Machine = 0x0001,

    /// <summary>Group identity certificates.</summary>
    GroupIdentity = 0x0002,

    /// <summary>Group identity names.</summary>
    GroupIdentityName = 0x0004,

    /// <summary>Group identity license identifiers.</summary>
    GroupIdentityLid = 0x0008,

    /// <summary>The group identity certificates of the session user.</summary>
    SpecifiedGroupIdentity = 0x0010,

    /// <summary>End-use licenses.</summary>
    Eul = 0x0020,

    /// <summary>End-use license identifiers.</summary>
    EulLid = 0x0040,

    /// <summary>Client licensor certificates.</summary>
    ClientLicensor = 0x0080,

    /// <summary>Client licensor certificate identifiers.</summary>
    ClientLicensorLid = 0x0100,

    /// <summary>The client licensor certificates of the session user.</summary>
    SpecifiedClientLicensor = 0x0200,

    /// <summary>Revocation lists.</summary>
    RevocationList = 0x0400,

    /// <summary>Revocation list identifiers.</summary>
    RevocationListLid = 0x0800,

    /// <summary>Expired licenses.</summary>
    Expired = 0x1000,
}
