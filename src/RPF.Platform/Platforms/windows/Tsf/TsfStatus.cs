// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>Mirrors <c>TS_STATUS</c>: the dynamic and static status flags of the document.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TsfStatus
{
    /// <summary>Gets or sets the dynamic flags, <c>TS_SD_*</c>.</summary>
    internal uint Dynamic { get; set; }

    /// <summary>Gets or sets the static flags, <c>TS_SS_*</c>.</summary>
    internal uint Static { get; set; }
}
