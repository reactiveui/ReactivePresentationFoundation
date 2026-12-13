// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorMouse.cs.
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <content>Resizes the columns of a table by dragging the border between two columns.</content>
public partial class RichTextBox
{
    /// <summary>The width of the line that shows where the border will be.</summary>
    private const double ResizeMarkThickness = 2;

    /// <summary>The pen of the line that shows where the border will be, which WPF draws in light slate gray.</summary>
    private static readonly Pen ResizeMarkPen = FrozenPens.Create(Brushes.LightSlateGray, ResizeMarkThickness);

    /// <summary>Stores the drag of a border between two columns, or null while there is none.</summary>
    private TableColumnResize? _columnResize;

    /// <summary>Tracks whether the pointer is over a border between two columns that can be dragged.</summary>
    private bool _overTableBorder;

    /// <summary>Registers the class handler that shows the cursor of a horizontal resize over a border between two columns.</summary>
    /// <param name="type">The control class.</param>
    private static void RegisterColumnResizeCursor(Type type) =>
        EventManager.RegisterClassHandler(type, Mouse.QueryCursorEvent, new QueryCursorEventHandler(OnQueryColumnResizeCursor));

    /// <summary>Specifies the cursor of a horizontal resize while the pointer is over a border between two columns or drags one.</summary>
    /// <param name="sender">The rich text box.</param>
    /// <param name="e">The cursor query.</param>
    private static void OnQueryColumnResizeCursor(object sender, QueryCursorEventArgs e)
    {
        var box = (RichTextBox)sender;
        if (!box._overTableBorder && box._columnResize is null)
        {
            return;
        }

        e.Cursor = Cursors.SizeWE;
        e.Handled = true;
    }

    /// <summary>Starts a drag when a press is on a border between two columns of a table that can be edited.</summary>
    /// <param name="position">The control-relative position of the press.</param>
    /// <returns>Whether a drag started.</returns>
    private bool TryBeginColumnResize(Point position)
    {
        if (!TryFindTableBorder(position, out var hit))
        {
            return false;
        }

        _columnResize = new(hit, (double[])hit.Columns.Widths.Clone(), hit.Center);
        _overTableBorder = true;
        InvalidateContent();
        return true;
    }

    /// <summary>Moves the line that shows the new place of the border while the pointer moves.</summary>
    /// <param name="resize">The drag.</param>
    /// <param name="position">The control-relative position of the pointer.</param>
    private void ContinueColumnResize(TableColumnResize resize, Point position)
    {
        var x = resize.Hit.ClampX(ToDocumentPoint(position).X);
        if (BitConverter.DoubleToInt64Bits(x) == BitConverter.DoubleToInt64Bits(resize.X))
        {
            return;
        }

        resize.X = x;
        InvalidateContent();
    }

    /// <summary>Ends the drag at the place of the pointer: the widths of the columns change by the distance the pointer moved, as one change of the document.</summary>
    /// <param name="resize">The drag.</param>
    /// <param name="position">The control-relative position of the pointer.</param>
    private void CompleteColumnResize(TableColumnResize resize, Point position)
    {
        _columnResize = null;
        InvalidateContent();
        var delta = resize.Hit.GetDelta(ToDocumentPoint(position).X);
        if (delta == 0 || !IsEnabled || IsReadOnly)
        {
            return;
        }

        var widths = resize.Widths;
        var index = resize.Hit.ColumnIndex;
        widths[index] += delta;
        if (index < widths.Length - 1)
        {
            widths[index + 1] -= delta;
        }

        var document = Document;
        _previous = Capture();
        document.BeginChange();
        try
        {
            TextRangeEditTables.EnsureTableColumnsAreFixedSize(resize.Hit.Table, widths);
            document.NotifyDocumentChanged();
        }
        finally
        {
            document.EndChange();
        }
    }

    /// <summary>Drops the drag of a border without changing the document.</summary>
    private void CancelColumnResize()
    {
        if (_columnResize is null)
        {
            return;
        }

        _columnResize = null;
        InvalidateContent();
    }

    /// <summary>Remembers whether the pointer is over a border between two columns that can be dragged.</summary>
    /// <param name="position">The control-relative position of the pointer.</param>
    private void UpdateTableBorderHover(Point position) => _overTableBorder = TryFindTableBorder(position, out _);

    /// <summary>Finds the border between two columns of an editable table under a position.</summary>
    /// <param name="position">The control-relative position.</param>
    /// <param name="hit">Receives the border.</param>
    /// <returns>Whether the position is on a border and the control can be edited.</returns>
    private bool TryFindTableBorder(Point position, out TextRangeEditTables.TableBorderHit hit)
    {
        hit = default;
        if (!IsEnabled || IsReadOnly)
        {
            return false;
        }

        var layout = ResolveScrollLayout(LayoutSize);
        var local = ToTextSpace(position);
        return layout.Root is { } root
            && ContainsScrollPoint(_richViewport, local)
            && TextRangeEditTables.TableBorderHitTest(root, new(local.X + _horizontalOffset, local.Y + _verticalOffset), out hit);
    }

    /// <summary>Converts a control-relative position to the coordinates of the laid out document.</summary>
    /// <param name="position">The control-relative position.</param>
    /// <returns>The position in the document.</returns>
    private Point ToDocumentPoint(Point position)
    {
        var local = ToTextSpace(position);
        return new(local.X + _horizontalOffset, local.Y + _verticalOffset);
    }

    /// <summary>Draws the line that shows where the border will be after the drag.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    private void DrawColumnResize(DrawingContext drawingContext)
    {
        if (_columnResize is not { } resize)
        {
            return;
        }

        var x = resize.X - _horizontalOffset;
        var mark = resize.Hit.Mark;
        drawingContext.DrawLine(ResizeMarkPen, new(x, mark.Top - _verticalOffset), new(x, mark.Bottom - _verticalOffset));
    }

    /// <summary>The drag of a border between two columns.</summary>
    /// <param name="hit">The border.</param>
    /// <param name="widths">The widths of the columns that the drag changes when it ends.</param>
    /// <param name="x">The position of the line that shows the new place of the border, in document coordinates.</param>
    private sealed class TableColumnResize(TextRangeEditTables.TableBorderHit hit, double[] widths, double x)
    {
        /// <summary>Gets the border.</summary>
        internal TextRangeEditTables.TableBorderHit Hit { get; } = hit;

        /// <summary>Gets the widths of the columns that the drag changes when it ends.</summary>
        internal double[] Widths { get; } = widths;

        /// <summary>Gets or sets the position of the line that shows the new place of the border, in document coordinates.</summary>
        internal double X { get; set; } = x;
    }
}
