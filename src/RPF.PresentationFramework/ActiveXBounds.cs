// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>A rectangle in device pixels given by its edges, as OLE passes it in a <c>RECT</c>. This type is an RPF addition to WPF.</summary>
/// <param name="Left">The left edge.</param>
/// <param name="Top">The top edge.</param>
/// <param name="Right">The right edge, exclusive.</param>
/// <param name="Bottom">The bottom edge, exclusive.</param>
public readonly record struct ActiveXBounds(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Gets whether all four edges are zero.</summary>
    public bool IsEmpty => Left == 0 && Top == 0 && Right == 0 && Bottom == 0;
}
