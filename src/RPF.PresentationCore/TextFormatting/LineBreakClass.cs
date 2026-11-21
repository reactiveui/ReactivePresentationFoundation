// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>The line breaking classes of the line formatter, named after the classes of Unicode Standard Annex 14 (the abbreviation follows each description).</summary>
internal enum LineBreakClass
{
    /// <summary>Letters and everything that has no other class (AL).</summary>
    Other,

    /// <summary>A space: a break is allowed after a run of spaces (SP).</summary>
    Space,

    /// <summary>A tab character, which is treated like a space.</summary>
    Tab,

    /// <summary>A zero width space: a break is allowed after it (ZW).</summary>
    ZeroWidthSpace,

    /// <summary>The hyphen-minus: a break is allowed after it unless a digit follows (HY).</summary>
    Hyphen,

    /// <summary>A character that allows no break before or after it, such as a no-break space (GL).</summary>
    Glue,

    /// <summary>The word joiner, which allows no break on either side (WJ).</summary>
    WordJoiner,

    /// <summary>An ideograph, a kana or a Hangul syllable: a break is allowed before and after it (ID).</summary>
    Ideograph,

    /// <summary>Closing punctuation of a wide script and the comma and full stop of ideographic text: no break before it (CL).</summary>
    Closing,

    /// <summary>A closing parenthesis or bracket: no break before it (CP).</summary>
    CloseParenthesis,

    /// <summary>An exclamation or question mark: no break before it (EX).</summary>
    Exclamation,

    /// <summary>An infix separator such as a comma or a full stop: no break before it (IS).</summary>
    InfixSeparator,

    /// <summary>The solidus, after which a break is allowed (SY).</summary>
    SymbolBreak,

    /// <summary>Opening punctuation: no break after it (OP).</summary>
    Opening,

    /// <summary>A quotation mark: no break on either side (QU).</summary>
    Quotation,

    /// <summary>A character that may not start a line, such as a small kana (NS).</summary>
    Nonstarter,

    /// <summary>A break opportunity after a character, as after an en dash or a soft hyphen (BA).</summary>
    BreakAfter,

    /// <summary>A break opportunity before a character (BB).</summary>
    BreakBefore,

    /// <summary>A break opportunity on both sides of a character, such as an em dash (B2).</summary>
    BreakBoth,

    /// <summary>A leader such as an ellipsis: no break before it (IN).</summary>
    Inseparable,

    /// <summary>A decimal digit (NU).</summary>
    Digit,

    /// <summary>A prefix of a number such as a currency sign or a plus sign (PR).</summary>
    Prefix,

    /// <summary>A postfix of a number such as a percent sign (PO).</summary>
    Postfix,

    /// <summary>A mandatory break: carriage return, line feed, next line, line separator, paragraph separator, form feed or vertical tab.</summary>
    Newline,
}
