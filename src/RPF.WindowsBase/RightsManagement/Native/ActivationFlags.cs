// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The flags of <c>DRMActivate</c> and <c>DRMIsActivated</c>.</summary>
[Flags]
internal enum ActivationFlags : uint
{
    /// <summary>No flag is set.</summary>
    None = 0,

    /// <summary>Activates the machine.</summary>
    Machine = 0x01,

    /// <summary>Activates a group identity.</summary>
    GroupIdentity = 0x02,

    /// <summary>Creates a temporary certificate.</summary>
    Temporary = 0x04,

    /// <summary>Cancels a previous request.</summary>
    Cancel = 0x08,

    /// <summary>Activates without user interface.</summary>
    Silent = 0x10,

    /// <summary>Creates a shared group identity certificate.</summary>
    SharedGroupIdentity = 0x20,

    /// <summary>Delays the activation.</summary>
    Delayed = 0x40,
}
