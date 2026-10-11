// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Accessibility;

/// <summary>How much text a screen reader asks for at a position.</summary>
internal enum TextGranularity
{
    /// <summary>One character.</summary>
    Character = 0,

    /// <summary>A word with the spaces after it.</summary>
    Word = 1,

    /// <summary>A sentence with the spaces after it.</summary>
    Sentence = 2,

    /// <summary>A line, up to and including its line feed.</summary>
    Line = 3,
}
