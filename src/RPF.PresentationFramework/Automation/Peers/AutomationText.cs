// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Automation.Peers;

/// <summary>Finds the text a screen reader should speak for content.</summary>
internal static class AutomationText
{
    /// <summary>Gets the text of content that may be a string, an element or any object.</summary>
    /// <param name="content">The content.</param>
    /// <returns>The text, or an empty string.</returns>
    internal static string FromContent(object? content) => content switch
    {
        null => string.Empty,
        string text => text,
        Visual visual => FindText(visual) ?? string.Empty,
        _ => content.ToString() ?? string.Empty,
    };

    /// <summary>Finds the first text in a visual tree.</summary>
    /// <param name="visual">The root of the search.</param>
    /// <returns>The text, or null when the tree has none.</returns>
    private static string? FindText(Visual visual)
    {
        if (visual is TextBlock { Text.Length: > 0 } block)
        {
            return block.Text;
        }

        var children = visual.VisualChildren;
        for (var index = 0; index < children.Count; index++)
        {
            if (FindText(children[index]) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
