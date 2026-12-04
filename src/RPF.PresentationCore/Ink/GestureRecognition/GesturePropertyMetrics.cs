// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The metrics of a property of a packet: its range and unit (PROPERTY_METRICS).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GesturePropertyMetrics
{
    /// <summary>Gets or sets the lowest logical value.</summary>
    internal int LogicalMinimum { get; set; }

    /// <summary>Gets or sets the highest logical value.</summary>
    internal int LogicalMaximum { get; set; }

    /// <summary>Gets or sets the unit of the property.</summary>
    internal int Units { get; set; }

    /// <summary>Gets or sets the resolution of the property.</summary>
    internal float Resolution { get; set; }
}
