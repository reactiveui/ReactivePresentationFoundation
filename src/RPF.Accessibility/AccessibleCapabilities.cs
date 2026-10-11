// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>What a platform backend can ask of an element beyond the basics every element answers.</summary>
[Flags]
internal enum AccessibleCapabilities : uint
{
    /// <summary>Nothing beyond the basics.</summary>
    None = 0,

    /// <summary>The element has text to read by character, word, sentence and line.</summary>
    Text = 1,

    /// <summary>The element's text can be changed.</summary>
    EditableText = 2,

    /// <summary>The element holds a number in a range.</summary>
    RangeValue = 4,

    /// <summary>The element holds children that can be selected.</summary>
    Selection = 8,

    /// <summary>The element has actions.</summary>
    Actions = 16,
}
