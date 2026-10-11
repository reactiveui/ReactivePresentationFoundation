// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Validates hyperlink nesting within the supported inline text schema.</summary>
internal static class HyperlinkSchema
{
    /// <summary>Rejects hyperlink descendants within an existing hyperlink before changing its text tree.</summary>
    /// <param name="owner">The proposed parent or containing inline at an insertion position.</param>
    /// <param name="child">The proposed child subtree.</param>
    internal static void ValidateChild(DependencyObject owner, TextElement child)
    {
        var ancestor = owner as Inline;
        while (ancestor is not null && ancestor is not Hyperlink)
        {
            ancestor = ancestor.Parent as Inline;
        }

        if (ancestor is null || !ContainsHyperlink(child))
        {
            return;
        }

        throw new InvalidOperationException("A hyperlink cannot contain another hyperlink.");
    }

    /// <summary>Inspects inline spans without entering documents hosted by embedded UI elements.</summary>
    /// <param name="element">The proposed inline subtree.</param>
    /// <returns>Whether the subtree contains a hyperlink.</returns>
    private static bool ContainsHyperlink(TextElement element)
    {
        if (element is Hyperlink)
        {
            return true;
        }

        if (element is not Span span)
        {
            return false;
        }

        foreach (var inline in span.Inlines)
        {
            if (ContainsHyperlink(inline))
            {
                return true;
            }
        }

        return false;
    }
}
