// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Handles pointing-device selection and document interaction.</summary>
public partial class RichTextBox
{
    /// <summary>Tracks an active selection drag.</summary>
    private bool _selectingWithPointer;

    /// <summary>Stores an embedded visual receiving pointer capture.</summary>
    private UIElement? _pressedInlineChild;

    /// <summary>Scrolls the document in response to unhandled wheel input.</summary>
    /// <param name="e">The wheel event.</param>
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        const double WheelDetent = 120;
        const double LinesPerDetent = 3;
        if (e.Handled || e.Delta == 0)
        {
            return;
        }

        var horizontal = e.IsHorizontal || (Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0;
        var before = horizontal ? HorizontalOffset : VerticalOffset;
        var change = e.Delta / WheelDetent * LinesPerDetent * FontSize * RichLineHeightRatio;
        if (horizontal)
        {
            ScrollToHorizontalOffset(Math.Max(0, before + (e.IsHorizontal ? change : -change)));
        }
        else
        {
            ScrollToVerticalOffset(Math.Max(0, before - change));
        }

        e.Handled = BitConverter.DoubleToInt64Bits(before) != BitConverter.DoubleToInt64Bits(horizontal ? HorizontalOffset : VerticalOffset);
    }

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (_columnResize is { } resize)
        {
            ContinueColumnResize(resize, position);
            return;
        }

        if (_pressedInlineChild is { } child)
        {
            var local = ToTextSpace(position);
            child.DispatchPointerMoved(new(local.X - child.Bounds.X, local.Y - child.Bounds.Y));
        }
        else if (_dragPending)
        {
            ContinuePendingDrag(position);
        }
        else if (_selectingWithPointer)
        {
            ExtendPointerSelection(HitTestOffset(position));
        }
        else
        {
            UpdateTableBorderHover(position);
        }
    }

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerPressed(Point position)
    {
        CompleteImeComposition();
        base.OnPointerPressed(position);
        if (!IsEnabled)
        {
            return;
        }

        var glyph = FindInteractiveGlyph(position);
        if (TryPressInlineChild(glyph, position))
        {
            return;
        }

        // A press that the routed events gave to a hyperlink, which holds the mouse until its release, starts no selection.
        if (Input.Mouse.Captured is Documents.Hyperlink)
        {
            return;
        }

        if (TryBeginColumnResize(position))
        {
            return;
        }

        if (!SelectionEnabled)
        {
            return;
        }

        if (TryBeginSelectionDrag(position))
        {
            return;
        }

        _selectingWithPointer = true;
        MoveCaret(HitTestOffset(position), (Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0);
        BeginPointerSelection();
        EnsureCaretVisible();
    }

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        if (_columnResize is { } resize)
        {
            CompleteColumnResize(resize, position);
            return;
        }

        if (_pressedInlineChild is { } child)
        {
            var local = ToTextSpace(position);
            child.DispatchPointerReleased(new(local.X - child.Bounds.X, local.Y - child.Bounds.Y));
            _pressedInlineChild = null;
        }
        else if (_dragPending)
        {
            EndPendingDrag(position);
        }
        else if (_selectingWithPointer)
        {
            _selectingWithPointer = false;
            if (IsEnabled)
            {
                ExtendPointerSelection(HitTestOffset(position));
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerCanceled()
    {
        base.OnPointerCanceled();
        CancelColumnResize();
    }

    /// <summary>Finds a document cluster directly under the pointer.</summary>
    /// <param name = "position">The control-relative position.</param>
    /// <returns>The hit cluster.</returns>
    private RichGlyph? FindInteractiveGlyph(Point position) => FindGlyphInView(ToTextSpace(position));

    /// <summary>Finds a document cluster directly under a point of the view.</summary>
    /// <param name="local">The position relative to the area the document is laid out in.</param>
    /// <returns>The hit cluster.</returns>
    private RichGlyph? FindGlyphInView(Point local)
    {
        var layout = ResolveScrollLayout(LayoutSize);
        if (!ContainsScrollPoint(_richViewport, local))
        {
            return null;
        }

        foreach (var glyph in layout.Glyphs)
        {
            var rectangle = GlyphRect(glyph);
            if (local.X >= rectangle.X && local.X < rectangle.X + rectangle.Width && local.Y >= rectangle.Y && local.Y < rectangle.Y + rectangle.Height)
            {
                return glyph;
            }
        }

        return null;
    }

    /// <summary>Forwards a press to an enabled embedded visual.</summary>
    /// <param name = "glyph">The document cluster under the pointer.</param>
    /// <param name = "position">The control-relative position.</param>
    /// <returns>Whether an embedded visual received the press.</returns>
    private bool TryPressInlineChild(RichGlyph? glyph, Point position)
    {
        _pressedInlineChild = IsDocumentEnabled && glyph?.Element is Documents.InlineUIContainer container ? container.Child : null;
        if (_pressedInlineChild is not { } child || glyph is null)
        {
            return false;
        }

        var rectangle = GlyphRect(glyph);
        var local = ToTextSpace(position);
        child.DispatchPointerPressed(new(local.X - rectangle.X, local.Y - rectangle.Y));
        return true;
    }
}
