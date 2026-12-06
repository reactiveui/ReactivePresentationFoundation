// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>Mirrors <c>TS_TEXTCHANGE</c>: the range that a change replaced.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TsfTextChange
{
    /// <summary>Gets or sets the start of the changed range.</summary>
    internal int Start { get; set; }

    /// <summary>Gets or sets the end of the range before the change.</summary>
    internal int OldEnd { get; set; }

    /// <summary>Gets or sets the end of the range after the change.</summary>
    internal int NewEnd { get; set; }
}
