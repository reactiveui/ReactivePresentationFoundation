// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Win32/UnsafeNativeMethodsTextServices.cs.
namespace RPF.Platform.Windows;

/// <summary>Mirrors <c>TS_RUNINFO</c>: the length and kind of a run of text.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct TsfRunInfo
{
    /// <summary>Gets or sets the number of code units in the run.</summary>
    internal uint Count { get; set; }

    /// <summary>Gets or sets the kind of the run, <c>TS_RT_PLAIN</c> for text.</summary>
    internal int Type { get; set; }
}
