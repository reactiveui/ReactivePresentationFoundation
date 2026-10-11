// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A column of a lattice (RECO_LATTICE_COLUMN).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureLatticeColumn
{
    /// <summary>Gets or sets the key of the column.</summary>
    internal uint Key { get; set; }

    /// <summary>Gets or sets the properties of the column.</summary>
    internal GestureLatticeProperties Properties { get; set; }

    /// <summary>Gets or sets the number of strokes of the column.</summary>
    internal uint StrokeCount { get; set; }

    /// <summary>Gets or sets the address of the strokes.</summary>
    internal nint Strokes { get; set; }

    /// <summary>Gets or sets the number of elements.</summary>
    internal uint ElementCount { get; set; }

    /// <summary>Gets or sets the address of the elements.</summary>
    internal nint Elements { get; set; }
}
