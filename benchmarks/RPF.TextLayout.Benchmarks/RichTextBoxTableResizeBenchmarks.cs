// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the pointer over the borders of the columns of a large table in a rich text box: hovering along a row, and dragging a border with the undo of the drag.</summary>
public class RichTextBoxTableResizeBenchmarks
{
    /// <summary>The number of columns of the table.</summary>
    private const int Columns = 6;

    /// <summary>The width of a column.</summary>
    private const double ColumnWidth = 90;

    /// <summary>The distance the drag moves the border.</summary>
    private const double DragDistance = 20;

    /// <summary>The width the editor is laid out in.</summary>
    private const double EditorWidth = 700;

    /// <summary>The height the editor is laid out in.</summary>
    private const double EditorHeight = 400;

    /// <summary>The offset of the middle of the mark of a border.</summary>
    private const double BorderCenter = 0.5;

    /// <summary>The number of places of the pointer for each column: inside the cell and on its border.</summary>
    private const int HoverPerColumn = 2;

    /// <summary>The editor that holds the table.</summary>
    private RichTextBox _box = new();

    /// <summary>The x of the border between the first two columns.</summary>
    private double _border;

    /// <summary>The y of the middle of the first row.</summary>
    private double _rowY;

    /// <summary>The x positions that a hover walks along: inside the cells and over each border.</summary>
    private double[] _hover = [];

    /// <summary>Gets or sets the number of rows of the table.</summary>
    [Params(100, 500)]
    public int Rows { get; set; }

    /// <summary>Builds the editor with the table and finds the places of the pointer.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer = new CharacterMeasurer();
        _box = new RichTextBox { IsUndoEnabled = true };
        _ = new StackPanel().Children.Add(_box);
        _ = _box.ApplyTemplate();
        _box.Document.Blocks.Clear();
        var table = new Table { CellSpacing = 0 };
        for (var column = 0; column < Columns; column++)
        {
            table.Columns.Add(new() { Width = new(ColumnWidth) });
        }

        var group = new TableRowGroup();
        for (var rowIndex = 0; rowIndex < Rows; rowIndex++)
        {
            var row = new TableRow();
            for (var column = 0; column < Columns; column++)
            {
                row.Cells.Add(new(new Paragraph(new Run(string.Create(CultureInfo.InvariantCulture, $"r{rowIndex}c{column}"))) { Margin = default }));
            }

            group.Rows.Add(row);
        }

        table.RowGroups.Add(group);
        _box.Document.Blocks.Add(table);
        _box.ClearUndo();
        _box.Measure(new(EditorWidth, EditorHeight));
        _box.Arrange(new(0, 0, EditorWidth, EditorHeight));
        var first = table.RowGroups[0].Rows[0];
        var rectangle = ((Paragraph)first.Cells[1].Blocks.FirstBlock).ContentStart.GetInsertionPosition(LogicalDirection.Forward).GetCharacterRect(LogicalDirection.Forward);
        if (!double.IsFinite(rectangle.X))
        {
            throw new InvalidOperationException("The border of the table has no place, so the editor has no layout.");
        }

        _border = rectangle.X;
        _rowY = rectangle.Y + (rectangle.Height * BorderCenter);
        var hover = new List<double>(Columns * HoverPerColumn);
        for (var index = 0; index < Columns; index++)
        {
            hover.Add(_border + ((index - 1) * ColumnWidth) + (ColumnWidth * BorderCenter));
            hover.Add(_border + (index * ColumnWidth));
        }

        _hover = [.. hover];
    }

    /// <summary>Moves the pointer along the first row, over every cell and every border.</summary>
    /// <returns>The number of moves.</returns>
    [Benchmark]
    public int HoverAlongARow()
    {
        foreach (var x in _hover)
        {
            _box.DispatchPointerMoved(new(x, _rowY));
        }

        return _hover.Length;
    }

    /// <summary>Presses at a border, moves the pointer twice, releases it and undoes the change.</summary>
    /// <returns>The width of the first column after the undo.</returns>
    [Benchmark]
    public double DragABorderAndUndo()
    {
        _box.DispatchPointerPressed(new(_border, _rowY));
        _box.DispatchPointerMoved(new(_border + (DragDistance * BorderCenter), _rowY));
        _box.DispatchPointerMoved(new(_border + DragDistance, _rowY));
        _box.DispatchPointerReleased(new(_border + DragDistance + BorderCenter, _rowY));
        _ = _box.Undo();
        return ((Table)_box.Document.Blocks.FirstBlock).Columns[0].Width.Value;
    }

    /// <summary>Measures characters independently of installed fonts.</summary>
    private sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <summary>The share of the font size that a character is wide.</summary>
        private const double CharacterShare = 0.5;

        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize * CharacterShare, fontSize);
    }
}
