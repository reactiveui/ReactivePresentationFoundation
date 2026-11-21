// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The line breaking classes the line formatter distinguishes.</summary>
internal enum LineBreakClass
{
    /// <summary>Letters, digits and everything that does not break by itself.</summary>
    Other,

    /// <summary>A space: a break is allowed after a run of spaces.</summary>
    Space,

    /// <summary>A tab character.</summary>
    Tab,

    /// <summary>A zero width space: a break is allowed after it.</summary>
    ZeroWidthSpace,

    /// <summary>A hyphen: a break is allowed after it.</summary>
    Hyphen,

    /// <summary>A character that allows no break before or after it.</summary>
    Glue,

    /// <summary>An ideograph: a break is allowed before and after it.</summary>
    Ideograph,

    /// <summary>Closing punctuation: no break before it.</summary>
    Closing,

    /// <summary>Opening punctuation: no break after it.</summary>
    Opening,

    /// <summary>A decimal digit.</summary>
    Digit,

    /// <summary>A mandatory break: carriage return, line feed, next line, line separator, paragraph separator, form feed or vertical tab.</summary>
    Newline,
}
