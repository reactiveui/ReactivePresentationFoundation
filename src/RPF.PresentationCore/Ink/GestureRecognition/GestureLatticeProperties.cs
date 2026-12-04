// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The list of properties of a lattice, a column or an element (RECO_LATTICE_PROPERTIES).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureLatticeProperties
{
    /// <summary>Gets or sets the number of properties.</summary>
    internal uint Count { get; set; }

    /// <summary>Gets or sets the address of the array of addresses of the properties.</summary>
    internal nint Items { get; set; }
}
