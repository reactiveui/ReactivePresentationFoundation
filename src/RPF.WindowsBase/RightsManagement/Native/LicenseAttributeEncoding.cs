// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/WindowsBase/MS/Internal/Security/RightsManagement/NativeRightsManagementAPIsConstants.cs.

namespace MS.Internal.Security.RightsManagement;

/// <summary>The encodings of license attributes.</summary>
internal enum LicenseAttributeEncoding
{
    /// <summary>Base64 text.</summary>
    Base64 = 0,

    /// <summary>A UTF-16 string.</summary>
    String = 1,

    /// <summary>A signed integer.</summary>
    Long = 2,

    /// <summary>A system time.</summary>
    Time = 3,

    /// <summary>An unsigned integer.</summary>
    UInt = 4,

    /// <summary>Raw bytes.</summary>
    Raw = 5,
}
