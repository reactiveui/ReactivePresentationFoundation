// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Draws text using a particular font face.</summary>
/// <param name = "Text">The text descriptor.</param>
/// <param name = "Origin">The top left origin.</param>
public sealed record FormattedTextDrawCommand(FormattedText Text, Point Origin) : DrawCommand
{
    /// <summary>Gets the direction and OpenType features the single run of the text is shaped with.</summary>
    public TextShapingOptions Shaping { get; init; }

    /// <summary>Gets the characters the text is measured and drawn with, which differ from the text where its number substitution replaced digits.</summary>
    public string? ShapedText { get; init; }

    /// <summary>Gets the characters the command draws: the substituted digits when there are any, otherwise the text.</summary>
    public string DrawnText => ShapedText ?? Text.Text;
}
