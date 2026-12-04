// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>Where <c>DRMGetServiceLocation</c> looks for a service.</summary>
internal enum DrmServiceLocation : uint
{
    /// <summary>The internet.</summary>
    Internet = 0x01,

    /// <summary>The enterprise.</summary>
    Enterprise = 0x02,
}
