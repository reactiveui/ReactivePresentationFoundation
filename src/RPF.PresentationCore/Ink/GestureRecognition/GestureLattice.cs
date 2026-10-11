// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The lattice of alternatives that a recognizer returns (RECO_LATTICE).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GestureLattice
{
    /// <summary>Gets or sets the number of columns.</summary>
    internal uint ColumnCount { get; set; }

    /// <summary>Gets or sets the address of the columns.</summary>
    internal nint Columns { get; set; }

    /// <summary>Gets or sets the number of properties.</summary>
    internal uint PropertyCount { get; set; }

    /// <summary>Gets or sets the address of the identifiers of the properties.</summary>
    internal nint PropertyIds { get; set; }

    /// <summary>Gets or sets the number of columns of the best result.</summary>
    internal uint BestResultColumnCount { get; set; }

    /// <summary>Gets or sets the address of the numbers of the columns of the best result, which are 64 bit values.</summary>
    internal nint BestResultColumns { get; set; }

    /// <summary>Gets or sets the address of the indices of the best result.</summary>
    internal nint BestResultIndexes { get; set; }
}
