// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility.Mirror;

namespace RPF.Platform.MacOS;

/// <summary>
/// Decides which <c>NSAccessibility</c> selectors an element answers. AppKit lists an element's actions and attributes from the selectors it
/// implements, unless <c>isAccessibilitySelectorAllowed:</c> says no, so an element that cannot be pressed refuses the press selector.
/// </summary>
internal static class MacAccessibilitySelectors
{
    /// <summary>The selector of the press action.</summary>
    internal const string PerformPress = "accessibilityPerformPress";

    /// <summary>The selector of the show menu action.</summary>
    internal const string PerformShowMenu = "accessibilityPerformShowMenu";

    /// <summary>The selector of the increment action.</summary>
    internal const string PerformIncrement = "accessibilityPerformIncrement";

    /// <summary>The selector of the decrement action.</summary>
    internal const string PerformDecrement = "accessibilityPerformDecrement";

    /// <summary>The selector of the number of characters.</summary>
    internal const string NumberOfCharacters = "accessibilityNumberOfCharacters";

    /// <summary>The selector of the selected text.</summary>
    internal const string SelectedText = "accessibilitySelectedText";

    /// <summary>The selector of the selected text range.</summary>
    internal const string SelectedTextRange = "accessibilitySelectedTextRange";

    /// <summary>The selector of the setter of the selected text range.</summary>
    internal const string SetSelectedTextRange = "setAccessibilitySelectedTextRange:";

    /// <summary>The selector of the visible character range.</summary>
    internal const string VisibleCharacterRange = "accessibilityVisibleCharacterRange";

    /// <summary>The selector of the text of a range.</summary>
    internal const string StringForRange = "accessibilityStringForRange:";

    /// <summary>The selector of the number of the line of the caret.</summary>
    internal const string InsertionPointLineNumber = "accessibilityInsertionPointLineNumber";

    /// <summary>The selector of the selected children.</summary>
    internal const string SelectedChildren = "accessibilitySelectedChildren";

    /// <summary>Tells whether an element answers a selector.</summary>
    /// <param name="store">The nodes.</param>
    /// <param name="slot">The node.</param>
    /// <param name="selector">The name of the selector.</param>
    /// <returns>Whether the element answers it; selectors this class does not know are answered.</returns>
    internal static bool IsAllowed(NodeStore store, int slot, string selector) => selector switch
    {
        PerformPress => MacAccessibilityActions.IsOffered(store, slot, MacAccessibilityAction.Press),
        PerformShowMenu => MacAccessibilityActions.IsOffered(store, slot, MacAccessibilityAction.ShowMenu),
        PerformIncrement => MacAccessibilityActions.IsOffered(store, slot, MacAccessibilityAction.Increment),
        PerformDecrement => MacAccessibilityActions.IsOffered(store, slot, MacAccessibilityAction.Decrement),
        NumberOfCharacters or SelectedText or SelectedTextRange or SetSelectedTextRange or VisibleCharacterRange or StringForRange or InsertionPointLineNumber =>
            MacAccessibilityText.HasText(store, slot),
        _ => true,
    };
}
