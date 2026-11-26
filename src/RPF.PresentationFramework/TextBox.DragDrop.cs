// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorDragDrop.cs.
using System.Windows.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Holds the drag and drop of selected text in and out of a text box.</summary>
public partial class TextBox : IDragDropTargetCleanup
{
    /// <inheritdoc />
    void IDragDropTargetCleanup.ClearDragFeedback() => ClearDropCaret();

    /// <summary>The value of the drop caret while no drag is over the text box.</summary>
    private const int NoDropCaret = -1;

    /// <summary>The opacity of the drop caret.</summary>
    private const double DropCaretOpacity = 0.5;

    /// <summary>The width of the drop caret.</summary>
    private const double DropCaretWidth = 1;

    /// <summary>The factor that turns the drag distance into a rectangle that is centered on the pressed point.</summary>
    private const double DragRectangleFactor = 2;

    /// <summary>The size of the rectangle around the pressed point inside which the pointer does not start a drag.</summary>
    private Size _dragSize;

    /// <summary>The position the pointer was pressed at inside the selection, from where a drag starts once the pointer leaves the drag rectangle.</summary>
    private Point _dragOrigin;

    /// <summary>The index at which the drop would insert the dragged text, or <see cref="NoDropCaret"/>.</summary>
    private int _dropCaret = NoDropCaret;

    /// <summary>The start of the selection that is being dragged out of this text box, or -1.</summary>
    private int _dragSourceStart = -1;

    /// <summary>The length of the selection that is being dragged out of this text box.</summary>
    private int _dragSourceLength;

    /// <summary>Whether the pointer was pressed inside the selection and has not left the drag rectangle yet.</summary>
    private bool _dragPending;

    /// <summary>Whether a drop into this text box already removed the text of a move that started in this text box.</summary>
    private bool _dragMoveApplied;

    /// <summary>Handles pointer motion that starts dragging the selection out of the text box.</summary>
    /// <param name="position">The local pointer location.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        ExtendPointerSelection(position);
        if (!_dragPending || !IsOutsideDragRectangle(position))
        {
            return;
        }

        _dragPending = false;
        StartSelectionDrag();
    }

    /// <summary>Ends a press inside the selection that did not turn into a drag by placing the caret there.</summary>
    /// <param name="position">The local pointer location.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        ExtendPointerSelection(position);
        _isSelectingWithPointer = false;
        if (!_dragPending)
        {
            return;
        }

        _dragPending = false;
        var index = IndexFromPoint(position, true, out var upstream);
        Select(index, 0);
        _caretHasUpstreamAffinity = upstream;
        InvalidateContent();
    }

    /// <summary>Accepts dragged text and shows where it would be inserted.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        TargetOnDrag(e);
    }

    /// <summary>Follows dragged text over the text box and moves the drop caret.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        TargetOnDrag(e);
    }

    /// <summary>Hides the drop caret when the drag leaves the text box.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        e.Handled = true;
        if (!e.OwnsNativeFeedback)
        {
            return;
        }

        ClearDropCaret();
    }

    /// <summary>Inserts the dropped text at the drop position.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        if (e.OwnsNativeFeedback)
        {
            ClearDropCaret();
        }

        if (!AllowsDrop(e))
        {
            return;
        }

        TargetOnDrop(e);
    }

    /// <summary>Gets the text format the text box takes from dropped data.</summary>
    /// <param name="data">The dragged data.</param>
    /// <returns>The format, or an empty string when the data holds no text.</returns>
    private static string GetDroppedFormat(IDataObject data)
    {
        if (data.GetDataPresent(DataFormats.UnicodeText))
        {
            return DataFormats.UnicodeText;
        }

        return data.GetDataPresent(DataFormats.Text) ? DataFormats.Text : string.Empty;
    }

    /// <summary>Remembers a press inside the selection, so that a drag can start from it instead of the press collapsing the selection.</summary>
    /// <param name="position">The local pointer location.</param>
    /// <returns><see langword="true"/> when the press is inside the selection and the selection must stay.</returns>
    private bool TryBeginSelectionDrag(Point position)
    {
        _dragPending = false;
        if (SelectionLength == 0)
        {
            return false;
        }

        var index = IndexFromPoint(position, false, out _);
        if (index < SelectionStart || index >= SelectionStart + SelectionLength)
        {
            return false;
        }

        var width = SystemParameters.MinimumHorizontalDragDistance;
        var height = SystemParameters.MinimumVerticalDragDistance;
        _dragOrigin = new(position.X - width, position.Y - height);
        _dragSize = new(width * DragRectangleFactor, height * DragRectangleFactor);
        _dragPending = true;
        return true;
    }

    /// <summary>Gets whether the pointer left the rectangle around the point where it was pressed.</summary>
    /// <param name="position">The local pointer location.</param>
    /// <returns><see langword="true"/> when the pointer is outside the rectangle.</returns>
    private bool IsOutsideDragRectangle(Point position) => !new Rect(_dragOrigin, _dragSize).Contains(position);

    /// <summary>Drags the selection out of the text box and removes it when it was moved.</summary>
    private void StartSelectionDrag()
    {
        var data = new DataObject(DataFormats.UnicodeText, SelectedText);
        var copying = new DataObjectCopyingEventArgs(data, true);
        RaiseEvent(copying);
        if (copying.CommandCancelled)
        {
            return;
        }

        var start = SelectionStart;
        var length = SelectionLength;
        var text = SelectedText;
        _dragSourceStart = start;
        _dragSourceLength = length;
        _dragMoveApplied = false;
        var allowed = IsReadOnly ? DragDropEffects.Copy : DragDropEffects.Copy | DragDropEffects.Move;
        DragDropEffects effect;
        try
        {
            effect = DragDrop.DoDragDrop(this, data, allowed);
        }
        finally
        {
            _dragSourceStart = -1;
            _dragSourceLength = 0;
        }

        if (!IsReadOnly && effect == DragDropEffects.Move && !_dragMoveApplied && string.CompareOrdinal(EditingText, start, text, 0, length) == 0)
        {
            Select(start, length);
            ReplaceSelection(string.Empty, true);
        }

        _dragMoveApplied = false;
        if (!ReferenceEquals(Input.Mouse.Captured, this))
        {
            return;
        }

        _ = Input.Mouse.Capture(null);
    }

    /// <summary>Gets whether the text box accepts dropped data.</summary>
    /// <param name="e">The drag event, whose effect is cleared when nothing can be dropped.</param>
    /// <returns><see langword="true"/> when the text box is editable, enabled and the data holds text.</returns>
    private bool AllowsDrop(DragEventArgs e)
    {
        var allowed = !IsReadOnly && IsEnabled && e.Data is not null && GetDroppedFormat(e.Data).Length != 0;
        if (!allowed)
        {
            e.Effects = DragDropEffects.None;
        }

        return allowed;
    }

    /// <summary>Sets the effect of a drag over the text box and moves the drop caret.</summary>
    /// <param name="e">The drag event.</param>
    private void TargetOnDrag(DragEventArgs e)
    {
        e.Handled = true;
        if (!AllowsDrop(e))
        {
            if (e.OwnsNativeFeedback)
            {
                ClearDropCaret();
            }

            return;
        }

        if ((e.AllowedEffects & DragDropEffects.Move) != 0)
        {
            e.Effects = DragDropEffects.Move;
        }

        if ((e.KeyStates & DragDropKeyStates.ControlKey) != 0)
        {
            e.Effects |= DragDropEffects.Copy;
        }

        if (!e.OwnsNativeFeedback)
        {
            return;
        }

        var index = IndexFromPoint(e.GetPosition(this), true, out _);
        if (index == _dropCaret)
        {
            return;
        }

        _dropCaret = index;
        InvalidateContent();
    }

    /// <summary>Inserts the dropped text, moving it out of the text box it came from when the effect is move.</summary>
    /// <param name="e">The drop event.</param>
    private void TargetOnDrop(DragEventArgs e)
    {
        e.Effects = (e.KeyStates & DragDropKeyStates.ControlKey) != 0 || e.Effects == DragDropEffects.Copy
            ? DragDropEffects.Copy
            : DragDropEffects.Move;
        var dropIndex = IndexFromPoint(e.GetPosition(this), true, out _);
        var pasting = new DataObjectPastingEventArgs(e.Data, true, GetDroppedFormat(e.Data));
        RaiseEvent(pasting);
        var text = pasting.CommandCancelled ? null : FilterDroppedText(pasting.DataObject.GetData(pasting.FormatToApply) as string);
        if (string.IsNullOrEmpty(text))
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        var droppedInSelection = _dragSourceStart >= 0 && SelectionLength > 0 && dropIndex >= SelectionStart && dropIndex < SelectionStart + SelectionLength;
        if (droppedInSelection)
        {
            Select(dropIndex, 0);
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        InsertDroppedText(e, dropIndex, text);
    }

    /// <summary>Removes the line breaks and tabs the text box does not accept from dropped text.</summary>
    /// <param name="text">The dropped text.</param>
    /// <returns>The text to insert.</returns>
    private string FilterDroppedText(string text)
    {
        if (text is null)
        {
            return null;
        }

        if (!AcceptsReturn)
        {
            text = text.Replace("\r", string.Empty, StringComparison.Ordinal).Replace("\n", string.Empty, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Inserts text at an index as one undo unit with the removal of the moved text.</summary>
    /// <param name="e">The drop event, whose effect tells whether the text is moved.</param>
    /// <param name="dropIndex">The index to insert at.</param>
    /// <param name="text">The text to insert.</param>
    private void InsertDroppedText(DragEventArgs e, int dropIndex, string text)
    {
        using (DeclareChangeBlock())
        {
            if ((e.Effects & DragDropEffects.Move) != 0 && _dragSourceStart >= 0 && _dragSourceLength > 0)
            {
                Select(_dragSourceStart, _dragSourceLength);
                ReplaceSelection(string.Empty, true);
                if (dropIndex > _dragSourceStart)
                {
                    dropIndex -= Math.Min(_dragSourceLength, dropIndex - _dragSourceStart);
                }

                _dragMoveApplied = true;
            }

            Select(Boundary(Math.Min(dropIndex, EditingText.Length), false), 0);
            ReplaceSelection(text, true);
        }

        e.Handled = true;
        _ = Focus();
    }

    /// <summary>Hides the drop caret.</summary>
    private void ClearDropCaret()
    {
        if (_dropCaret == NoDropCaret)
        {
            return;
        }

        _dropCaret = NoDropCaret;
        InvalidateContent();
    }

    /// <summary>Draws the drop caret when it is on a visual line.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="visualLine">The visual line.</param>
    /// <param name="line">The text of the line.</param>
    /// <param name="x">The horizontal position of the line.</param>
    /// <param name="y">The vertical position of the line.</param>
    private void DrawDropCaret(DrawingContext drawingContext, TextBoxVisualLine visualLine, ReadOnlySpan<char> line, double x, double y)
    {
        if (_dropCaret < visualLine.Start || _dropCaret > visualLine.End || (_dropCaret == visualLine.End && !visualLine.EndsParagraph && _dropCaret < EditingText.Length))
        {
            return;
        }

        drawingContext.PushOpacity(DropCaretOpacity);
        drawingContext.DrawRectangle(CaretBrush ?? Foreground, null, new(x + WidthOf(line[..(_dropCaret - visualLine.Start)]), y, DropCaretWidth, LineHeight));
        drawingContext.Pop();
    }
}

#nullable restore annotations
