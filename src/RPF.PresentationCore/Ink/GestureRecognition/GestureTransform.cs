// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>The transformation that is applied to a stroke (XFORM). The recognizer gets the identity.</summary>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct GestureTransform
{
    /// <summary>Gets or sets the first row, first column.</summary>
    internal float M11 { get; init; }

    /// <summary>Gets or sets the first row, second column.</summary>
    internal float M12 { get; init; }

    /// <summary>Gets or sets the second row, first column.</summary>
    internal float M21 { get; init; }

    /// <summary>Gets or sets the second row, second column.</summary>
    internal float M22 { get; init; }

    /// <summary>Gets or sets the horizontal offset.</summary>
    internal float OffsetX { get; init; }

    /// <summary>Gets or sets the vertical offset.</summary>
    internal float OffsetY { get; init; }
}
