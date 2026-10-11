// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A property of the packets of a stroke and its metrics (PACKET_PROPERTY).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GesturePacketProperty
{
    /// <summary>Gets or sets the identifier of the property.</summary>
    internal Guid Id { get; set; }

    /// <summary>Gets or sets the metrics of the property.</summary>
    internal GesturePropertyMetrics Metrics { get; set; }
}
