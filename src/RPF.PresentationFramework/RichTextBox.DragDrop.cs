// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorDragDrop.cs.
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Holds the drag and drop of selected content in and out of a rich text box.</summary>
public partial class RichTextBox : IDragDropTargetCleanup
{
    /// <inheritdoc />
    void IDragDropTargetCleanup.ClearDragFeedback() => ClearDropCaret();

    /// <summary>The value of the drop caret while no drag is over the rich text box.</summary>
    private const int NoDropCaret = -1;

    /// <summary>The opacity of the drop caret.</summary>
    private const double DropCaretOpacity = 0.5;

    /// <summary>The width of the drop caret.</summary>
    private const double DropCaretWidth = 1;

    /// <summary>The factor that turns the drag distance into a rectangle that is centered on the pressed point.</summary>
    private const double DragRectangleFactor = 2;

    /// <summary>The size of the rectangle around the pressed point inside which the pointer does not start a drag.</summary>
    private Size _dragSize;

    /// <summary>The corner of the rectangle around the pressed point inside which the pointer does not start a drag.</summary>
    private Point _dragOrigin;

    /// <summary>The offset at which the drop would insert the dragged content, or <see cref="NoDropCaret"/>.</summary>
    private int _dropCaret = NoDropCaret;

    /// <summary>The start of the selection that is being dragged out of this rich text box, or -1.</summary>
    private int _dragSourceStart = -1;

    /// <summary>The length of the selection that is being dragged out of this rich text box.</summary>
    private int _dragSourceLength;

    /// <summary>Whether the pointer was pressed inside the selection and has not left the drag rectangle yet.</summary>
    private bool _dragPending;

    /// <summary>Whether a drop into this rich text box already removed the content of a move that started in this rich text box.</summary>
    private bool _dragMoveApplied;

    /// <summary>Accepts dragged content and shows where it would be inserted.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        TargetOnDrag(e);
    }

    /// <summary>Follows dragged content over the rich text box and moves the drop caret.</summary>
    /// <param name="e">The drag event.</param>
    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        TargetOnDrag(e);
    }

    /// <summary>Hides the drop caret when the drag leaves the rich text box.</summary>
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

    /// <summary>Inserts the dropped content at the drop position.</summary>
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

    /// <summary>Gets whether the data holds a formatted representation.</summary>
    /// <param name="data">The dragged data.</param>
    /// <returns><see langword="true"/> when a rich representation is present.</returns>
    private static bool HasRichFormat(IDataObject data) =>
        data.GetDataPresent(DataFormats.XamlPackage, false) || data.GetDataPresent(DataFormats.Xaml, false)
        || data.GetDataPresent(DataFormats.Rtf, false) || data.GetDataPresent(DataFormats.Html, false) || data.GetDataPresent(DataFormats.Bitmap, false);

    /// <summary>Gets whether the data holds a representation the rich text box can insert.</summary>
    /// <param name="data">The dragged data.</param>
    /// <returns><see langword="true"/> when a rich or plain text representation is present.</returns>
    private static bool HasDroppableFormat(IDataObject data) =>
        data.GetDataPresent(DataFormats.XamlPackage, false) || data.GetDataPresent(DataFormats.Xaml, false)
        || data.GetDataPresent(DataFormats.Rtf, false) || data.GetDataPresent(DataFormats.Html, false)
        || data.GetDataPresent(DataFormats.Bitmap, false) || data.GetDataPresent(DataFormats.UnicodeText) || data.GetDataPresent(DataFormats.Text);

    /// <summary>Gets the format the paste event reports: the most expressive rich format, or the given text format.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="textFormat">The text format to fall back to.</param>
    /// <returns>A format that is present in the data.</returns>
    private static string FirstPresentFormat(IDataObject data, string textFormat)
    {
        foreach (var format in new[] { DataFormats.XamlPackage, DataFormats.Xaml, DataFormats.Rtf, DataFormats.Html, DataFormats.Bitmap })
        {
            if (data.GetDataPresent(format, false))
            {
                return format;
            }
        }

        return data.GetDataPresent(textFormat) ? textFormat : DataFormats.Text;
    }

    /// <summary>Remembers a press inside the selection, so that a drag can start from it instead of the press collapsing the selection.</summary>
    /// <param name="position">The local pointer location.</param>
    /// <returns><see langword="true"/> when the press is inside the selection and the selection must stay.</returns>
    private bool TryBeginSelectionDrag(Point position)
    {
        _dragPending = false;
        if (SelectedLength == 0 || FindInteractiveGlyph(position) is not { } glyph)
        {
            return false;
        }

        if (glyph.Start < SelectedStart || glyph.Start >= SelectedStart + SelectedLength)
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

    /// <summary>Starts the drag once the pointer has left the rectangle around the point where it was pressed.</summary>
    /// <param name="position">The local pointer location.</param>
    private void ContinuePendingDrag(Point position)
    {
        if (new Rect(_dragOrigin, _dragSize).Contains(position))
        {
            return;
        }

        _dragPending = false;
        StartSelectionDrag();
    }

    /// <summary>Ends a press inside the selection that did not turn into a drag by placing the caret there.</summary>
    /// <param name="position">The local pointer location.</param>
    private void EndPendingDrag(Point position)
    {
        _dragPending = false;
        if (!IsEnabled)
        {
            return;
        }

        MoveCaret(HitTestOffset(position), false);
        EnsureCaretVisible();
    }

    /// <summary>Drags the selection out of the rich text box and removes it when it was moved.</summary>
    private void StartSelectionDrag()
    {
        var data = Documents.RichDocumentFormats.CopySelection(Selection);
        var copying = new DataObjectCopyingEventArgs(data, true);
        RaiseEvent(copying);
        if (copying.CommandCancelled)
        {
            return;
        }

        var start = SelectedStart;
        var length = SelectedLength;
        var text = Text.Substring(start, length);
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

        if (!IsReadOnly && effect == DragDropEffects.Move && !_dragMoveApplied && start + length <= Text.Length
            && string.CompareOrdinal(Text, start, text, 0, length) == 0)
        {
            SelectOffsets(start, length);
            ReplaceSelection(string.Empty);
        }

        _dragMoveApplied = false;
        if (!ReferenceEquals(Input.Mouse.Captured, this))
        {
            return;
        }

        _ = Input.Mouse.Capture(null);
    }

    /// <summary>Gets whether the rich text box accepts dropped data.</summary>
    /// <param name="e">The drag event, whose effect is cleared when nothing can be dropped.</param>
    /// <returns><see langword="true"/> when the rich text box is editable, enabled and the data holds content it can insert.</returns>
    private bool AllowsDrop(DragEventArgs e)
    {
        var allowed = !IsReadOnly && IsEnabled && e.Data is not null && HasDroppableFormat(e.Data);
        if (!allowed)
        {
            e.Effects = DragDropEffects.None;
        }

        return allowed;
    }

    /// <summary>Sets the effect of a drag over the rich text box and moves the drop caret.</summary>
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

        var offset = HitTestOffset(e.GetPosition(this));
        if (offset == _dropCaret)
        {
            return;
        }

        _dropCaret = offset;
        InvalidateContent();
    }

    /// <summary>Inserts the dropped content, moving it out of the rich text box it came from when the effect is move.</summary>
    /// <param name="e">The drop event.</param>
    private void TargetOnDrop(DragEventArgs e)
    {
        e.Effects = (e.KeyStates & DragDropKeyStates.ControlKey) != 0 || e.Effects == DragDropEffects.Copy
            ? DragDropEffects.Copy
            : DragDropEffects.Move;
        var offset = HitTestOffset(e.GetPosition(this));
        var droppedInSelection = _dragSourceStart >= 0 && SelectedLength > 0 && offset >= SelectedStart && offset < SelectedStart + SelectedLength;
        if (droppedInSelection)
        {
            SelectOffsets(offset, 0);
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        var format = e.Data.GetDataPresent(DataFormats.UnicodeText) ? DataFormats.UnicodeText : DataFormats.Text;
        var pasting = new DataObjectPastingEventArgs(e.Data, true, FirstPresentFormat(e.Data, format));
        RaiseEvent(pasting);
        if (pasting.CommandCancelled)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        InsertDroppedContent(e, offset, pasting.DataObject);
    }

    /// <summary>Inserts content at an offset, as one undo unit with the removal of the moved content.</summary>
    /// <param name="e">The drop event, whose effect tells whether the content is moved.</param>
    /// <param name="offset">The offset to insert at.</param>
    /// <param name="data">The dragged data.</param>
    private void InsertDroppedContent(DragEventArgs e, int offset, IDataObject data)
    {
        var undoDepth = _undo.Count;
        if ((e.Effects & DragDropEffects.Move) != 0)
        {
            offset = RemoveMovedSource(offset);
        }

        SelectOffsets(Math.Min(offset, Text.Length), 0);
        InsertContent(data);
        while (_undo.Count > undoDepth + 1)
        {
            _ = _undo.Pop();
        }

        e.Handled = true;
        _ = Focus();
    }

    /// <summary>Removes the content that is dragged out of this rich text box and moved into it.</summary>
    /// <param name="offset">The drop offset before the removal.</param>
    /// <returns>The drop offset after the removal.</returns>
    private int RemoveMovedSource(int offset)
    {
        if (_dragSourceStart < 0 || _dragSourceLength <= 0)
        {
            return offset;
        }

        SelectOffsets(_dragSourceStart, _dragSourceLength);
        ReplaceSelection(string.Empty);
        _dragMoveApplied = true;
        return offset > _dragSourceStart ? offset - Math.Min(_dragSourceLength, offset - _dragSourceStart) : offset;
    }

    /// <summary>Inserts the richest representation of dragged data at the caret.</summary>
    /// <param name="data">The dragged data.</param>
    private void InsertContent(IDataObject data)
    {
        if (HasRichFormat(data))
        {
            PasteFormatted(data);
        }
        else if ((data.GetData(DataFormats.UnicodeText) ?? data.GetData(DataFormats.Text)) is string text)
        {
            ReplaceSelection(FilterInput(text));
        }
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

    /// <summary>Draws the drop caret.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawDropCaret(DrawingContext drawingContext)
    {
        if (_dropCaret == NoDropCaret)
        {
            return;
        }

        var rectangle = GetTextSpaceCharacterRect(Math.Min(_dropCaret, Text.Length));
        var x = Math.Clamp(rectangle.X, 0, Math.Max(0, _richViewport.Right - 1));
        drawingContext.PushOpacity(DropCaretOpacity);
        drawingContext.DrawRectangle(Foreground, null, new(x, rectangle.Y, DropCaretWidth, rectangle.Height));
        drawingContext.Pop();
    }
}
