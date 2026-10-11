// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A range of the recognized text (RECO_RANGE).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureRecoRange
{
    /// <summary>Gets or sets the index of the first character.</summary>
    internal uint Begin { get; set; }

    /// <summary>Gets or sets the number of characters.</summary>
    internal uint Count { get; set; }
}
