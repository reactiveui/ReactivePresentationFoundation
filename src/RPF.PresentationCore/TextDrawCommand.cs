// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides text draw command behavior.</summary>
/// <param name = "Text">The Text value.</param>
/// <param name = "Foreground">The Foreground value.</param>
/// <param name = "FontSize">The FontSize value.</param>
/// <param name = "Origin">The Origin value.</param>
public sealed record TextDrawCommand(string Text, Brush Foreground, double FontSize, Point Origin) : DrawCommand
{
    /// <summary>Gets the direction the text is shaped in, or null to let the backend choose from the text.</summary>
    public bool? IsRightToLeft { get; init; }
}
