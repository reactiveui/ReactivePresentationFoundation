// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The layout of the packets of a stroke (PACKET_DESCRIPTION).</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct GesturePacketDescription
{
    /// <summary>Gets or sets the size of a packet in bytes.</summary>
    internal uint PacketSize { get; set; }

    /// <summary>Gets or sets the number of properties in a packet.</summary>
    internal uint PropertyCount { get; set; }

    /// <summary>Gets or sets the address of the properties.</summary>
    internal nint Properties { get; set; }

    /// <summary>Gets or sets the number of buttons.</summary>
    internal uint ButtonCount { get; set; }

    /// <summary>Gets or sets the address of the identifiers of the buttons.</summary>
    internal nint Buttons { get; set; }
}
