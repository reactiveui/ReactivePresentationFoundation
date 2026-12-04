// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>How the security provider is specified.</summary>
internal enum DrmSpecType : uint
{
    /// <summary>Unknown specification.</summary>
    Unknown = 0,

    /// <summary>A file name.</summary>
    FileName = 1,
}
