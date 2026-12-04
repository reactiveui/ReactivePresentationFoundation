// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeSerialization.cs.
namespace System.Windows.Documents;

/// <content>Copies the cells that a range selects as a table.</content>
internal static partial class TextEditorTables
{
    /// <summary>The paragraph break that ends the text of the last paragraph of a fragment.</summary>
    private const string ParagraphBreak = "\r\n";

    /// <summary>Copies the cells that a text range selects into a document that holds them as a table, as a copy of the cells to the clipboard does.</summary>
    /// <param name="range">The range.</param>
    /// <returns>The document with the table, or null when the range is not a table cell range.</returns>
    internal static FlowDocument? ExtractCells(TextRange range)
    {
        return range.Start.Container.Document is { } document && TryGetCellRange(document, range.Start.Utf16Offset, range.End.Utf16Offset, out var selection)
            ? CreateFragment(selection!)
            : null;
    }

    /// <summary>Gets the plain text of a fragment without the paragraph break that ends it.</summary>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The text.</returns>
    internal static string GetFragmentText(FlowDocument fragment)
    {
        var text = fragment.PlainText;
        return text.EndsWith(ParagraphBreak, StringComparison.Ordinal) ? text[..^ParagraphBreak.Length] : text;
    }

    /// <summary>Builds a document with one plain paragraph for each line of the text of a cell fragment, for the writers that have no tables.</summary>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The document.</returns>
    internal static FlowDocument CreateTextFragment(FlowDocument fragment)
    {
        var document = new FlowDocument();
        var lines = GetFragmentText(fragment).Split("\r\n");
        for (var index = 0; index < lines.Length; index++)
        {
            document.Blocks.Add(new Paragraph(new Run(lines[index])));
        }

        document.FragmentLength = document.PlainText.Length;
        return document;
    }

    /// <summary>Builds a document that holds a copy of the selected cells as a table.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <returns>The document.</returns>
    private static FlowDocument CreateFragment(TableCellSelection selection)
    {
        var bounds = selection.Bounds;
        var table = new Table();
        selection.Table.CopyLocalFormattingTo(table);
        table.CellSpacing = selection.Table.CellSpacing;
        for (var column = bounds.FirstColumn; column <= bounds.LastColumn && column < selection.Table.Columns.Count; column++)
        {
            var source = selection.Table.Columns[column];
            table.Columns.Add(new TableColumn { Width = source.Width, Background = source.Background });
        }

        var group = new TableRowGroup();
        selection.RowGroup.CopyLocalFormattingTo(group);
        for (var rowIndex = bounds.FirstRow; rowIndex <= bounds.LastRow; rowIndex++)
        {
            group.Rows.Add(CopyRow(selection, rowIndex));
        }

        table.RowGroups.Add(group);
        var fragment = new FlowDocument(table);
        fragment.FragmentLength = fragment.PlainText.Length;
        return fragment;
    }

    /// <summary>Copies the selected cells of a row.</summary>
    /// <param name="selection">The selected cells.</param>
    /// <param name="rowIndex">The index of the row on the grid.</param>
    /// <returns>The row.</returns>
    private static TableRow CopyRow(TableCellSelection selection, int rowIndex)
    {
        var info = selection.Grid.Rows[rowIndex];
        var row = new TableRow();
        info.Element.CopyLocalFormattingTo(row);
        for (var index = info.FirstCell; index < info.FirstCell + info.CellCount; index++)
        {
            var cell = selection.Grid.Cells[index].Element;
            if (selection.Contains(cell))
            {
                row.Cells.Add(FlowDocument.CloneTableCell(cell));
            }
        }

        return row;
    }
}
