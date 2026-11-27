// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Platform.MacOS;

/// <summary>Decides whether the description of a taskbar item fits the badge of the dock tile, and what the badge says.</summary>
internal static class MacBadgeText
{
    /// <summary>The longest text the badge shows, counted in text elements: the red badge of the dock has room for about six characters before AppKit shortens the label.</summary>
    internal const int MaximumLength = 6;

    /// <summary>Gets the text of the badge.</summary>
    /// <param name="description">The description of the taskbar item, which WPF shows as the tooltip of the thumbnail.</param>
    /// <returns>The trimmed description when it has at most <see cref="MaximumLength"/> text elements; null (no badge) for an empty or longer text, which would be clipped.</returns>
    internal static string? From(string? description)
    {
        var text = description?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        return new StringInfo(text).LengthInTextElements <= MaximumLength ? text : null;
    }
}
