// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides rectangle draw command behavior.</summary>
/// <param name = "Brush">The Brush value.</param>
/// <param name = "Pen">The Pen value.</param>
/// <param name = "Rect">The Rect value.</param>
/// <param name = "RadiusX">The RadiusX value.</param>
/// <param name = "RadiusY">The RadiusY value.</param>
public sealed record RectangleDrawCommand(Brush? Brush, Pen? Pen, Rect Rect, double RadiusX, double RadiusY) : DrawCommand;
