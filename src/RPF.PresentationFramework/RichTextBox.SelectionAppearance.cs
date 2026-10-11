// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextSelection.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Draws the selection of the rich text box with the selection brush, and selects with the pointer by words if the control wants it.</summary>
public partial class RichTextBox
{
    /// <summary>Stores the selection brush that the cached fill was made from.</summary>
    private Brush? _fillSource;

    /// <summary>Stores the selection opacity that the cached fill was made with.</summary>
    private double _fillOpacity;

    /// <summary>Stores the fill of the selection that was made last.</summary>
    private Brush? _fill;

    /// <summary>Stores the offset where the pointer started the selection.</summary>
    private int _pointerAnchor;

    /// <summary>Gets the brush that fills the selection, which is the built-in highlight unless the selection brush or opacity was changed.</summary>
    private Brush SelectionDrawBrush => PageSelection?.Fill ?? OwnSelectionBrush;

    /// <summary>Gets the brush that fills the selection of the text box itself.</summary>
    private Brush OwnSelectionBrush
    {
        get
        {
            var brush = SelectionBrush;
            var opacity = SelectionOpacity;
            if (_fill is not null && ReferenceEquals(brush, _fillSource) && Math.Abs(opacity - _fillOpacity) <= double.Epsilon)
            {
                return _fill;
            }

            _fillSource = brush;
            _fillOpacity = opacity;
            _fill = IsDefaultSelection(brush, opacity) ? RichSelectionBrush : SelectionFill();
            return _fill;
        }
    }

    /// <inheritdoc/>
    internal override void InvalidateSelectionAppearance() => InvalidateContent();

    /// <summary>Selects a range with the caret at its second end, without splitting a text element.</summary>
    /// <param name="anchor">The fixed end.</param>
    /// <param name="caret">The moving end.</param>
    internal void SelectRange(int anchor, int caret)
    {
        VerifyAccess();
        Selection.TypingFormatting.Clear();
        _anchor = Boundary(Math.Clamp(anchor, 0, Text.Length), false);
        _caret = Boundary(Math.Clamp(caret, 0, Text.Length), false);
        UpdateSelection();
        InvalidateContent();
    }

    /// <summary>Checks whether the selection brush and the selection opacity still have the values that the property declares as its defaults.</summary>
    /// <param name="brush">The selection brush.</param>
    /// <param name="opacity">The selection opacity.</param>
    /// <returns>Whether the built-in highlight applies.</returns>
    private static bool IsDefaultSelection(Brush? brush, double opacity) =>
        brush is SolidColorBrush solid && Math.Abs(solid.Opacity - 1) <= double.Epsilon
        && (solid.Color == SystemColors.HighlightColor || (SelectionBrushProperty.DefaultMetadata.DefaultValue is SolidColorBrush initial && solid.Color == initial.Color))
        && Math.Abs(opacity - (double)SelectionOpacityProperty.DefaultMetadata.DefaultValue!) <= double.Epsilon;

    /// <summary>Starts a selection with the pointer at the anchor that the press placed.</summary>
    private void BeginPointerSelection() => _pointerAnchor = _anchor;

    /// <summary>Extends the selection that the pointer started to the position of the pointer.</summary>
    /// <param name="offset">The offset under the pointer.</param>
    private void ExtendPointerSelection(int offset)
    {
        var anchor = _pointerAnchor;
        var caret = offset;
        if (ExpandsPointerSelectionByWords)
        {
            (anchor, caret) = TextEditorWordBreaker.ExpandToWords(Text, anchor, caret);
        }

        SelectRange(anchor, caret);
        EnsureCaretVisible();
    }
}
