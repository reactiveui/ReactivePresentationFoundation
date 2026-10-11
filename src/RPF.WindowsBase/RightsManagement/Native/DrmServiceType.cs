// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The service kinds of <c>DRMGetServiceLocation</c>.</summary>
[Flags]
internal enum DrmServiceType : uint
{
    /// <summary>No flag is set.</summary>
    None = 0,

    /// <summary>Activation service.</summary>
    Activation = 0x01,

    /// <summary>Certification service.</summary>
    Certification = 0x02,

    /// <summary>Publishing service.</summary>
    Publishing = 0x04,

    /// <summary>Client licensor service.</summary>
    ClientLicensor = 0x08,
}
