// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/StickyNote.cs.
using System.Windows.Controls.Primitives;
using MS.Internal.Controls.StickyNote;

namespace System.Windows.Controls;

/// <content>The place of the note: its offset from its anchor, dragging it by its title, resizing it, and keeping it on the page.</content>
public sealed partial class StickyNoteControl
{
    /// <summary>The width of the note that stays on the page when the user moves the note off the left edge of the page.</summary>
    private const double LeftBoundary = 45;

    /// <summary>The width of the note that stays on the page when the user moves the note off the right edge of the page.</summary>
    private const double RightBoundary = 20;

    /// <summary>The height of the note that stays on the page when the user moves the note off the bottom edge of the page.</summary>
    private const double BottomBoundary = 20;

    /// <summary>The distance in x that the note was moved to bring it back on the page, which the layout pass computes and which is not saved.</summary>
    private double _deltaX;

    /// <summary>The distance in y that the note was moved to bring it back on the page, which the layout pass computes and which is not saved.</summary>
    private double _deltaY;

    /// <summary>Gets the bounds of the note in the coordinates of the annotated element, from its anchor and its offset, or an empty rectangle without anchor.</summary>
    private Rect StickyNoteBounds
    {
        get
        {
            if (_attachedAnnotation is null)
            {
                return Rect.Empty;
            }

            var anchor = _attachedAnnotation.AnchorPoint;
            return double.IsNaN(anchor.X) || double.IsNaN(anchor.Y)
                ? Rect.Empty
                : new(anchor.X + PositionTransform.X + _deltaX, anchor.Y + PositionTransform.Y + _deltaY, Width, Height);
        }
    }

    /// <summary>Gets the bounds of the page that the note is on: the text of a text box, or at least its viewport, or the size of the annotated element.</summary>
    private Rect PageBounds => AnnotatedElement switch
    {
        RichTextBox box => new(-box.HorizontalOffset, -box.VerticalOffset, Math.Max(box.ExtentWidth, box.ViewportWidth), Math.Max(box.ExtentHeight, box.ViewportHeight)),
        { } element => new(0, 0, element.RenderSize.Width, element.RenderSize.Height),
        _ => Rect.Empty,
    };

    /// <summary>Calculates how far a note is beyond the edges of its page.</summary>
    /// <param name="page">The bounds of the page.</param>
    /// <param name="note">The bounds of the note.</param>
    /// <param name="offsetX">0 inside the page, negative beyond the left edge, positive beyond the right edge.</param>
    /// <param name="offsetY">0 inside the page, negative beyond the top edge, positive beyond the bottom edge.</param>
    private static void GetOffsets(Rect page, Rect note, out double offsetX, out double offsetY)
    {
        offsetX = 0;
        if (note.Left < page.Left)
        {
            offsetX = note.Left - page.Left;
        }
        else if (note.Right > page.Right)
        {
            offsetX = note.Right - page.Right;
        }

        offsetY = 0;
        if (note.Top < page.Top)
        {
            offsetY = note.Top - page.Top;
        }
        else if (note.Bottom > page.Bottom)
        {
            offsetY = note.Bottom - page.Bottom;
        }
    }

    /// <summary>Calculates the offset of an expanded note from its anchor, with the part of the note that the user put beyond the page edges restored.</summary>
    /// <returns>The offset.</returns>
    private TranslateTransform GetExpandedOffset()
    {
        var offset = PositionTransform.Clone();
        _deltaX = 0;
        _deltaY = 0;
        var page = PageBounds;
        var note = StickyNoteBounds;
        GetOffsets(page, note, out var offsetX, out var offsetY);
        if (Math.Abs(offsetX) > Math.Abs(XOffset))
        {
            // Whatever the offset, the note does not move beyond the edge it was beyond.
            var move = XOffset - offsetX;
            _deltaX = move < 0 ? Math.Max(move, -(note.Left - page.Left)) : move;
            offset.X += _deltaX;
        }

        if (Math.Abs(offsetY) > Math.Abs(YOffset))
        {
            var move = YOffset - offsetY;
            _deltaY = move < 0 ? Math.Max(move, -(note.Top - page.Top)) : move;
            offset.Y += _deltaY;
        }

        return offset;
    }

    /// <summary>Remembers the parts of the note that are beyond the edges of the page, after the user moved the note.</summary>
    private void UpdateOffsets()
    {
        if (_attachedAnnotation is null)
        {
            return;
        }

        var page = PageBounds;
        var note = StickyNoteBounds;
        if (page.IsEmpty || note.IsEmpty)
        {
            return;
        }

        GetOffsets(page, note, out var offsetX, out var offsetY);
        XOffset = offsetX;
        YOffset = offsetY;
    }

    /// <summary>Moves the note by the drag of the title thumb, so that part of the note stays on the page.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="args">The drag.</param>
    private void OnTitleDragDelta(object sender, DragDeltaEventArgs args)
    {
        MoveBy(args.HorizontalChange, args.VerticalChange);
        UpdateOffsets();
    }

    /// <summary>Resizes the note by the drag of the resize thumb.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="args">The drag.</param>
    private void OnResizeDragDelta(object sender, DragDeltaEventArgs args)
    {
        ResizeBy(args.HorizontalChange, args.VerticalChange);
        UpdateOffsets();
    }

    /// <summary>Saves the place of the note when the drag of the title thumb is completed.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="args">The drag.</param>
    private void OnTitleDragCompleted(object sender, DragCompletedEventArgs args) =>
        UpdateAnnotationWithNote(XmlToken.XOffset | XmlToken.YOffset | XmlToken.Left | XmlToken.Top);

    /// <summary>Saves the place and the size of the note when the drag of the resize thumb is completed.</summary>
    /// <param name="sender">The thumb.</param>
    /// <param name="args">The drag.</param>
    private void OnResizeDragCompleted(object sender, DragCompletedEventArgs args) =>
        UpdateAnnotationWithNote(XmlToken.XOffset | XmlToken.YOffset | XmlToken.Width | XmlToken.Height | XmlToken.Left | XmlToken.Top);

    /// <summary>Moves the note, but not so far that less than a part of the title is left on the page.</summary>
    /// <param name="horizontalChange">The distance to the right.</param>
    /// <param name="verticalChange">The distance down.</param>
    private void MoveBy(double horizontalChange, double verticalChange)
    {
        var note = StickyNoteBounds;
        var page = PageBounds;
        if (note.IsEmpty || page.IsEmpty)
        {
            PositionTransform = new(PositionTransform.X + horizontalChange, PositionTransform.Y + verticalChange);
            return;
        }

        var minX = -(note.X + note.Width - LeftBoundary);
        var minY = -note.Y;
        var maxX = page.Width - note.X - RightBoundary;
        var maxY = page.Height - note.Y - BottomBoundary;
        horizontalChange = Math.Min(Math.Max(minX, horizontalChange), maxX);
        verticalChange = Math.Min(Math.Max(minY, verticalChange), maxY);

        // The distance that the layout moved the note is made permanent, so the note does not jump.
        PositionTransform = new(PositionTransform.X + horizontalChange + _deltaX, PositionTransform.Y + verticalChange + _deltaY);
        _deltaX = 0;
        _deltaY = 0;
    }

    /// <summary>Resizes the note, not below its minimum size and not so far that its right edge is left of the page.</summary>
    /// <param name="horizontalChange">The change of the width.</param>
    /// <param name="verticalChange">The change of the height.</param>
    private void ResizeBy(double horizontalChange, double verticalChange)
    {
        var note = StickyNoteBounds;
        var width = (note.IsEmpty ? ActualWidth : note.Width) + horizontalChange;
        var height = (note.IsEmpty ? ActualHeight : note.Height) + verticalChange;
        if (!note.IsEmpty && note.X + width < LeftBoundary)
        {
            width = note.Width;
        }

        SetCurrentValue(WidthProperty, Math.Max(width, MinWidth));
        SetCurrentValue(HeightProperty, Math.Max(height, MinHeight));

        // Moving by nothing makes the offsets that the layout added permanent.
        MoveBy(0, 0);
    }
}
