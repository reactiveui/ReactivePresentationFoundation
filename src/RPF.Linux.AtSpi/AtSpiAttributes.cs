// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi;

/// <summary>
/// The object attributes a screen reader reads beside the role. Attributes are produced one at a time by index, so replying to a request
/// writes them straight into the message instead of building a dictionary.
/// </summary>
internal static class AtSpiAttributes
{
    /// <summary>The number of attribute slots <see cref="TryGet"/> knows.</summary>
    internal const int SlotCount = 8;

    /// <summary>The slot of the toolkit attribute.</summary>
    private const int ToolkitSlot = 0;

    /// <summary>The slot of the automation identifier attribute.</summary>
    private const int IdSlot = 1;

    /// <summary>The slot of the class attribute.</summary>
    private const int ClassSlot = 2;

    /// <summary>The slot of the heading level attribute.</summary>
    private const int LevelSlot = 3;

    /// <summary>The slot of the tag attribute.</summary>
    private const int TagSlot = 4;

    /// <summary>The slot of the place in set attribute.</summary>
    private const int PositionSlot = 5;

    /// <summary>The slot of the set size attribute.</summary>
    private const int SetSizeSlot = 6;

    /// <summary>The slot of the live region attribute.</summary>
    private const int LiveSlot = 7;

    /// <summary>The heading tags, indexed by level.</summary>
    private static readonly string[] HeadingTags = ["h0", "h1", "h2", "h3", "h4", "h5", "h6", "h7", "h8", "h9"];

    /// <summary>Reads one attribute slot of a node.</summary>
    /// <param name="node">The node.</param>
    /// <param name="slot">The attribute slot, from 0 to <see cref="SlotCount"/> minus one.</param>
    /// <param name="key">The attribute name.</param>
    /// <param name="value">The attribute value.</param>
    /// <returns>Whether the node has the attribute.</returns>
    internal static bool TryGet(ref NodeData node, int slot, out string key, out string value)
    {
        (key, value) = slot switch
        {
            ToolkitSlot => ("toolkit", AtSpiNames.ToolkitName),
            IdSlot when node.AutomationId.Length > 0 => ("id", node.AutomationId),
            ClassSlot when node.ClassName.Length > 0 => ("class", node.ClassName),
            LevelSlot when node.HeadingLevel > 0 => ("level", NumberText.Of(node.HeadingLevel)),
            TagSlot when node.HeadingLevel > 0 && node.HeadingLevel < HeadingTags.Length => ("tag", HeadingTags[node.HeadingLevel]),
            PositionSlot when node.PositionInSet > 0 && node.SetSize > 0 => ("posinset", NumberText.Of(node.PositionInSet)),
            SetSizeSlot when node.PositionInSet > 0 && node.SetSize > 0 => ("setsize", NumberText.Of(node.SetSize)),
            LiveSlot when node.Live > 0 => ("live", node.Live == 1 ? "polite" : "assertive"),
            _ => (string.Empty, string.Empty),
        };
        return key.Length > 0;
    }
}
