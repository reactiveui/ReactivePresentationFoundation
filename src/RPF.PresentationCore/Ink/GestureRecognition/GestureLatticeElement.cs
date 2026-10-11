// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>An alternative in a column of a lattice (RECO_LATTICE_ELEMENT).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureLatticeElement
{
    /// <summary>Gets or sets the score.</summary>
    internal int Score { get; set; }

    /// <summary>Gets or sets the type of the data: zero for a string and one for a character.</summary>
    internal ushort Type { get; set; }

    /// <summary>Gets or sets the data: for a character, the character itself.</summary>
    internal nint Data { get; set; }

    /// <summary>Gets or sets the next column.</summary>
    internal uint NextColumn { get; set; }

    /// <summary>Gets or sets the number of the stroke.</summary>
    internal uint StrokeNumber { get; set; }

    /// <summary>Gets or sets the properties of the element.</summary>
    internal GestureLatticeProperties Properties { get; set; }
}
