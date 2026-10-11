// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The status messages that the service sends to the callback.</summary>
internal enum DrmStatusMessage : uint
{
    /// <summary>Machine activation.</summary>
    ActivateMachine = 0,

    /// <summary>Group identity activation.</summary>
    ActivateGroupIdentity = 1,

    /// <summary>License acquisition.</summary>
    AcquireLicense = 2,

    /// <summary>Advisory acquisition.</summary>
    AcquireAdvisory = 3,

    /// <summary>Issuance license signing.</summary>
    SignIssuanceLicense = 4,

    /// <summary>Client licensor certificate acquisition.</summary>
    AcquireClientLicensor = 5,
}
