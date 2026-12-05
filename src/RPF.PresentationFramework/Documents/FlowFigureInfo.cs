// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A figure with the place the layout gave it.</summary>
/// <param name="AnchorOffset">The UTF-16 offset of the anchor of the figure.</param>
/// <param name="AnchorTop">The top of the line that holds the anchor.</param>
/// <param name="Height">The height of the margin box of the figure.</param>
/// <param name="CanDelay">Whether the figure may move to the next column when it does not fit.</param>
/// <param name="VerticalAnchor">What the figure is anchored to vertically.</param>
internal readonly record struct FlowFigureInfo(int AnchorOffset, double AnchorTop, double Height, bool CanDelay, FigureVerticalAnchor VerticalAnchor);
