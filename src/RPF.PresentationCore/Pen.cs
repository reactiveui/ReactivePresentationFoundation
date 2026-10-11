// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides pen behavior.</summary>
/// <param name = "brush">The brush value.</param>
/// <param name = "thickness">The thickness value.</param>
public sealed class Pen(Brush brush, double thickness)
{
    /// <summary>Gets the brush.</summary>
    public Brush Brush { get; } = brush;

    /// <summary>Gets the thickness.</summary>
    public double Thickness { get; } = thickness;
}
