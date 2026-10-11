// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows.Interop;

/// <summary>Mirrors the OLE <c>POINTF</c>: two single precision coordinates.</summary>
[StructLayout(LayoutKind.Sequential)]
internal record struct PointF
{
    /// <summary>Gets or sets the horizontal coordinate.</summary>
    internal float X { get; set; }

    /// <summary>Gets or sets the vertical coordinate.</summary>
    internal float Y { get; set; }
}
