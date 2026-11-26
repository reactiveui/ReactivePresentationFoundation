// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/LineServicesCallbacks.cs.

using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Shapes the leader of a tab: the character of <see cref="TextTabProperties.TabLeader"/> repeated over the width of the tab.</summary>
internal static class LineTabLeaders
{
    /// <summary>Creates the segment that holds the leader characters that fill a tab, or the single leader character that the glyph run enumeration lists.</summary>
    /// <param name="tab">The tab segment, which has a leader and a width.</param>
    /// <param name="context">The context that gives the units and the direction of the paragraph.</param>
    /// <param name="repeated">True for as many characters as fit in the tab, false for one character.</param>
    /// <returns>The segment, or null when no leader character fits or the character has no valid form.</returns>
    internal static LineSegment? Create(LineSegment tab, LineLayout context, bool repeated)
    {
        if (tab.TabLeader <= 0 || !Rune.IsValid(tab.TabLeader) || tab.Properties is null)
        {
            return null;
        }

        var leader = char.ConvertFromUtf32(tab.TabLeader);
        var rightToLeft = Bidi.IsRightToLeft(tab.Level);
        var single = LineShaping.Shape(leader, tab.Properties, rightToLeft, context.Units);
        var count = GetCount(tab, single, repeated);
        return count <= 0 ? null : Build(tab, (leader, count), single, (rightToLeft, context.Units));
    }

    /// <summary>Gets how many leader characters fill a tab.</summary>
    /// <param name="tab">The tab segment.</param>
    /// <param name="single">The shaped leader character.</param>
    /// <param name="repeated">True for as many characters as fit in the tab, false for one.</param>
    /// <returns>The number of characters, or 0 when the leader cannot be shaped or has no width.</returns>
    private static int GetCount(LineSegment tab, List<ShapedRunData> single, bool repeated)
    {
        var advance = single.Count == 1 ? single[0].GetTotalWidth() : 0;
        if (advance <= 0)
        {
            return 0;
        }

        return repeated ? tab.Width / advance : 1;
    }

    /// <summary>Shapes the repeated leader and wraps it in a segment.</summary>
    /// <param name="tab">The tab segment.</param>
    /// <param name="leader">The leader character and how many of them there are.</param>
    /// <param name="single">The shaped leader character.</param>
    /// <param name="shaping">Whether the text runs from right to left and the units of the line.</param>
    /// <returns>The segment, or null when the repeated leader does not shape to one run.</returns>
    private static LineSegment? Build(LineSegment tab, (string Text, int Count) leader, List<ShapedRunData> single, (bool RightToLeft, LineUnits Units) shaping)
    {
        var text = leader.Count == 1 ? leader.Text : new StringBuilder(leader.Text.Length * leader.Count).Insert(0, leader.Text, leader.Count).ToString();
        var shaped = leader.Count == 1 ? single : LineShaping.Shape(text, tab.Properties!, shaping.RightToLeft, shaping.Units);
        return shaped.Count == 1 ? CreateSegment(tab, text, shaped[0]) : null;
    }

    /// <summary>Wraps shaped leader text in a segment at the place of the tab.</summary>
    /// <param name="tab">The tab segment.</param>
    /// <param name="text">The leader text.</param>
    /// <param name="shaped">The shaped text.</param>
    /// <returns>The segment.</returns>
    private static LineSegment CreateSegment(LineSegment tab, string text, ShapedRunData shaped) =>
        new(LineSegmentKind.Text, tab.Run, tab.Index, tab.Length, tab.Properties)
        {
            Text = text,
            Shaped = shaped,
            Level = tab.Level,
            Width = shaped.GetTotalWidth(),
            Offset = tab.Offset,
            BaselineShift = tab.BaselineShift,
        };
}
