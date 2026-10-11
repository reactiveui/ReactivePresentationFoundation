// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Automation;

/// <summary>Exposes the text, caret and selection of an editable element so platform bridges can offer character-level reading without building UI Automation text ranges.</summary>
/// <remarks>This is an RPF extension point with no WPF equivalent. A peer's <c>GetPattern</c> never returns it; a bridge tests the peer itself.</remarks>
public interface IAutomationTextCaretProvider
{
    /// <summary>Gets the text a screen reader reads.</summary>
    string Text { get; }

    /// <summary>Gets the caret position as a character offset.</summary>
    int CaretOffset { get; }

    /// <summary>Gets the offset where the selection starts.</summary>
    int SelectionStart { get; }

    /// <summary>Gets the number of selected characters.</summary>
    int SelectionLength { get; }

    /// <summary>Moves the caret.</summary>
    /// <param name="offset">The new character offset.</param>
    /// <returns>True when the caret moved.</returns>
    bool SetCaretOffset(int offset);

    /// <summary>Selects text.</summary>
    /// <param name="start">The offset where the selection starts.</param>
    /// <param name="length">The number of characters to select.</param>
    /// <returns>True when the selection was set.</returns>
    bool SetSelection(int start, int length);
}
