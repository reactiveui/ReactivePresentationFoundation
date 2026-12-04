// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Text;

namespace System.Windows.Controls;

/// <summary>Hands the text options of the text block (metrics mode and hyphenation) to its captured appearances.</summary>
public partial class TextBlock
{
    /// <summary>Gives every captured appearance the options that belong to the host and not to a single inline.</summary>
    /// <param name="ranges">The captured appearance ranges, whose styles are replaced.</param>
    /// <param name="defaultStyle">The host appearance of blank lines.</param>
    /// <returns>The host appearance with the options.</returns>
    private InlineLayoutStyle ApplyHostTextOptions(List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle)
    {
        var pixelsPerDip = DynamicPropertyReader.GetDisplayPixelsPerDip(this);
        var hyphenate = IsHyphenationEnabled;
        for (var index = 0; index < ranges.Count; index++)
        {
            var range = ranges[index];
            range.Style = range.Style with { DisplayPixelsPerDip = pixelsPerDip, IsHyphenationEnabled = hyphenate };
        }

        return defaultStyle with { DisplayPixelsPerDip = pixelsPerDip, IsHyphenationEnabled = hyphenate };
    }
}
