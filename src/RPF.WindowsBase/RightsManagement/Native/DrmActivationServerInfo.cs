// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsStructures.cs.

using System.Runtime.InteropServices;

namespace MS.Internal.Security.RightsManagement;

/// <summary>The <c>DRMACTSERVINFO</c> structure that names an activation server. The text members are addresses of UTF-16 strings that the caller keeps pinned.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct DrmActivationServerInfo
{
    /// <summary>Gets or sets the structure version.</summary>
    internal uint Version { get; set; }

    /// <summary>Gets or sets the address of the public key of the server, or zero.</summary>
    internal nint PublicKey { get; set; }

    /// <summary>Gets or sets the address of the URL of the server.</summary>
    internal nint Url { get; set; }
}
