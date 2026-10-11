// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.UiaCore;

/// <summary>The kind of change that a text edit control reports with the text edit text changed event, as <c>TextEditChangeType</c> of Windows UI Automation.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart.</remarks>
public enum TextEditChangeType
{
    /// <summary>No specific kind of change.</summary>
    None = 0,

    /// <summary>The text was changed by auto correction.</summary>
    AutoCorrect = 1,

    /// <summary>The text is being composed, as by an input method editor.</summary>
    Composition = 2,

    /// <summary>The composition was finalized.</summary>
    CompositionFinalized = 3,

    /// <summary>The text was completed automatically.</summary>
    AutoComplete = 4,
}
