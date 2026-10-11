// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls.Primitives;

/// <summary>Decides how the selection and the caret of a text editing control are drawn.</summary>
public abstract partial class TextBoxBase
{
    /// <summary>Gets whether the selection is drawn, which it is while the control has the focus and, when <see cref="IsInactiveSelectionHighlightEnabled"/> is set, also without.</summary>
    internal bool IsSelectionVisible => IsSelectionActive || IsInactiveSelectionHighlightEnabled;

    /// <summary>Gets whether the caret is drawn, which it is in the control that has the focus, and in a read-only one only when <see cref="IsReadOnlyCaretVisible"/> is set.</summary>
    internal bool IsCaretVisible => IsKeyboardFocused && (!IsReadOnly || IsReadOnlyCaretVisible);

    /// <summary>Gets whether selecting with the pointer takes in whole words, which the combination of the control and shift keys switches off.</summary>
    internal bool ExpandsPointerSelectionByWords =>
        AutoWordSelection && (System.Windows.Input.Keyboard.Modifiers & (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift))
        != (System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift);

    /// <summary>Draws the control again after a property that decides how the selection or the caret looks changed.</summary>
    internal virtual void InvalidateSelectionAppearance() => InvalidateVisual();

    /// <summary>Gets the selection brush with the selection opacity applied, for a brush that cannot be drawn with an opacity of its own.</summary>
    /// <returns>The brush that fills the selection.</returns>
    internal Brush SelectionFill() => SelectionBrush is SolidColorBrush solid
        ? new SolidColorBrush(solid.Color) { Opacity = solid.Opacity * SelectionOpacity }
        : SelectionBrush;

    /// <summary>Checks whether a property decides how the selection or the caret looks.</summary>
    /// <param name="property">The changed property.</param>
    /// <returns>Whether the control has to be drawn again.</returns>
    private static bool IsSelectionAppearanceProperty(DependencyProperty property) =>
        property == SelectionBrushProperty || property == SelectionTextBrushProperty || property == SelectionOpacityProperty || property == CaretBrushProperty
        || property == IsInactiveSelectionHighlightEnabledProperty || property == IsReadOnlyCaretVisibleProperty || property == IsSelectionActiveProperty;
}
