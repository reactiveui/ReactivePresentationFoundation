// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Handles pointing-device selection and document interaction.</summary>
public partial class RichTextBox
{
    /// <summary>Tracks an active selection drag.</summary>
    private bool _selectingWithPointer;

    /// <summary>Stores the pressed hyperlink until release.</summary>
    private Documents.Hyperlink? _pressedHyperlink;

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
            MoveCaret(HitTestOffset(position), true);
            EnsureCaretVisible();
        }
    }

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerPressed(Point position)
    {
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

        _pressedHyperlink = IsDocumentEnabled && (IsReadOnly || (Input.Keyboard.Modifiers & Input.ModifierKeys.Control) != 0) ? FindHyperlink(glyph?.Element) : null;
        if (_pressedHyperlink is not null)
        {
            return;
        }

        if (TryBeginSelectionDrag(position))
        {
            return;
        }

        _selectingWithPointer = true;
        MoveCaret(HitTestOffset(position), (Input.Keyboard.Modifiers & Input.ModifierKeys.Shift) != 0);
        EnsureCaretVisible();
    }

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        if (_pressedInlineChild is { } child)
        {
            var local = ToTextSpace(position);
            child.DispatchPointerReleased(new(local.X - child.Bounds.X, local.Y - child.Bounds.Y));
            _pressedInlineChild = null;
        }
        else if (_pressedHyperlink is { } hyperlink)
        {
            ReleaseHyperlink(hyperlink, position);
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
                MoveCaret(HitTestOffset(position), true);
                EnsureCaretVisible();
            }
        }
    }

    /// <summary>Finds a hyperlink enclosing nested inline content.</summary>
    /// <param name = "element">The hit document element.</param>
    /// <returns>The enclosing hyperlink.</returns>
    private static Documents.Hyperlink? FindHyperlink(Documents.TextElement? element)
    {
        for (var current = element; current is not null; current = current.Parent as Documents.TextElement)
        {
            if (current is Documents.Hyperlink hyperlink)
            {
                return hyperlink;
            }
        }

        return null;
    }

    /// <summary>Clicks a pressed hyperlink when the pointer is released over it.</summary>
    /// <param name="hyperlink">The pressed hyperlink.</param>
    /// <param name="position">The control-relative position.</param>
    private void ReleaseHyperlink(Documents.Hyperlink hyperlink, Point position)
    {
        _pressedHyperlink = null;

        // With a view the press and release are routed to the hyperlink itself, as the pointer hit tests into the document.
        if (_view is not null || !IsEnabled || !IsDocumentEnabled || !ReferenceEquals(hyperlink, FindHyperlink(FindInteractiveGlyph(position)?.Element)))
        {
            return;
        }

        hyperlink.DoClick();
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
