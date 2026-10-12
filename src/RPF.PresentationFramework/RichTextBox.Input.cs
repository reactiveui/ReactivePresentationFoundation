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

    /// <inheritdoc/>
    /// <param name = "position">The position value.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (_pressedInlineChild is { } child)
        {
            child.DispatchPointerMoved(new(position.X - child.Bounds.X, position.Y - child.Bounds.Y));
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
            child.DispatchPointerReleased(new(position.X - child.Bounds.X, position.Y - child.Bounds.Y));
            _pressedInlineChild = null;
        }
        else if (_pressedHyperlink is { } hyperlink)
        {
            _pressedHyperlink = null;
            if (IsEnabled && IsDocumentEnabled && ReferenceEquals(hyperlink, FindHyperlink(FindInteractiveGlyph(position)?.Element)))
            {
                hyperlink.DoClick();
            }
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

    /// <summary>Finds a document cluster directly under the pointer.</summary>
    /// <param name = "position">The control-relative position.</param>
    /// <returns>The hit cluster.</returns>
    private RichGlyph? FindInteractiveGlyph(Point position)
    {
        if (position.X < ContentInset || position.Y < ContentInset || position.X >= Bounds.Width - ContentInset || position.Y >= Bounds.Height - ContentInset)
        {
            return null;
        }

        foreach (var glyph in BuildLayout(Math.Max(1, Bounds.Width - ContentInsets)).Glyphs)
        {
            var rectangle = GlyphRect(glyph);
            if (position.X >= rectangle.X && position.X < rectangle.X + rectangle.Width && position.Y >= rectangle.Y && position.Y < rectangle.Y + rectangle.Height)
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
        child.DispatchPointerPressed(new(position.X - rectangle.X, position.Y - rectangle.Y));
        return true;
    }
}
