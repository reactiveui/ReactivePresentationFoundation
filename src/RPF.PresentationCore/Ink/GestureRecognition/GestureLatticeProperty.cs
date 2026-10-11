// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A property of a lattice, a column or an element, with its value (RECO_LATTICE_PROPERTY).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureLatticeProperty
{
    /// <summary>Gets or sets the identifier of the property.</summary>
    internal Guid Id { get; set; }

    /// <summary>Gets or sets the size of the value in bytes.</summary>
    internal ushort ValueSize { get; set; }

    /// <summary>Gets or sets the address of the value.</summary>
    internal nint Value { get; set; }
}
