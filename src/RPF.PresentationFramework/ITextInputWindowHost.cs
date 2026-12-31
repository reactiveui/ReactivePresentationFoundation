// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Lets a text control tell the native input method of a window about the text it edits. RPF addition, WPF talks to Text Services Framework instead.</summary>
public interface ITextInputWindowHost
{
    /// <summary>Enables or disables the input method for the window.</summary>
    /// <param name="enabled">Whether the focused control accepts input method composition.</param>
    /// <param name="purpose">The kind of text the focused control takes.</param>
    void SetTextInputEnabled(bool enabled, TextInputPurpose purpose);

    /// <summary>Reports where the caret is so that the input method can place its candidate window.</summary>
    /// <param name="caret">The caret rectangle in logical units of the window client area.</param>
    void SetTextInputCursorRectangle(Rect caret);

    /// <summary>Reports the text around the caret so that the input method can use it for conversion.</summary>
    /// <param name="text">The text that surrounds the caret.</param>
    /// <param name="cursor">The index of the caret in the text.</param>
    /// <param name="anchor">The index of the other end of the selection in the text.</param>
    void SetTextInputSurroundingText(string text, int cursor, int anchor);

    /// <summary>Queries or requests reconversion of the focused editor's selection.</summary>
    /// <param name="reconvert">True to request reconversion, false to check availability only.</param>
    /// <returns>Whether the input method accepts the request.</returns>
    bool ReconvertSelection(bool reconvert) => false;

    /// <summary>Ends the composition in progress, keeping its text, and tells the input method to forget it.</summary>
    void ResetTextInput();

    /// <summary>Tells the input method the state and the content hints that the focused control asks for. A host without such a control ignores it.</summary>
    /// <param name="mode">The state and the hints.</param>
    void SetTextInputMode(TextInputMode mode)
    {
        // A host that has no native input method state ignores the request.
    }
}
