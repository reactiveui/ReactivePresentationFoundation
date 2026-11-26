// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Media.Imaging;
using System.Xml.Linq;

namespace System.Windows.Documents;

/// <summary>Reads a whitelist of flow document elements without instantiating XAML types.</summary>
internal static partial class RichXamlCodec
{
    /// <summary>The element that holds the column definitions of a table.</summary>
    private const string TableColumnsElement = "Table.Columns";

    /// <summary>The nesting depth of a cell below its table.</summary>
    private const int CellDepthOffset = 2;

    /// <summary>Reads a table with its columns, row groups, rows and cells.</summary>
    /// <param name="node">The table element.</param>
    /// <param name="imageReader">The optional package image reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The parsed table.</returns>
    private static Table ReadTable(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        var table = new Table();
        if (node.Attribute(nameof(Table.CellSpacing)) is { } spacing)
        {
            table.CellSpacing = double.Parse(spacing.Value, CultureInfo.InvariantCulture);
        }

        foreach (var child in node.Elements())
        {
            CheckElement(child, depth + 1);
            if (child.Name.LocalName == TableColumnsElement)
            {
                ReadTableColumns(child, table, depth + 1);
            }
            else if (child.Name.LocalName == nameof(TableRowGroup))
            {
                table.RowGroups.Add(ReadRowGroup(child, imageReader, depth + 1));
            }
            else
            {
                throw new NotSupportedException($"XAML table child '{child.Name.LocalName}' is not supported.");
            }
        }

        return table;
    }

    /// <summary>Reads the column definitions of a table.</summary>
    /// <param name="node">The column collection element.</param>
    /// <param name="table">The table receiving the columns.</param>
    /// <param name="depth">The current nesting depth.</param>
    private static void ReadTableColumns(XElement node, Table table, int depth)
    {
        foreach (var child in node.Elements())
        {
            CheckElement(child, depth + 1);
            if (child.Name.LocalName != nameof(TableColumn))
            {
                throw new NotSupportedException($"XAML table column '{child.Name.LocalName}' is not supported.");
            }

            var column = new TableColumn();
            if (child.Attribute(nameof(TableColumn.Width)) is { } width)
            {
                column.Width = ReadGridLength(width.Value);
            }

            if (child.Attribute(nameof(TableColumn.Background)) is { } background)
            {
                column.Background = new SolidColorBrush(Color.Parse(background.Value));
            }

            table.Columns.Add(column);
        }
    }

    /// <summary>Reads a grid length of the forms <c>Auto</c>, <c>*</c>, <c>2*</c> and <c>100</c>.</summary>
    /// <param name="text">The grid length text.</param>
    /// <returns>The grid length.</returns>
    private static GridLength ReadGridLength(string text)
    {
        if (text.Equals("Auto", StringComparison.OrdinalIgnoreCase))
        {
            return GridLength.Auto;
        }

        if (!text.EndsWith('*'))
        {
            return new(double.Parse(text, CultureInfo.InvariantCulture));
        }

        var factor = text.Length == 1 ? 1 : double.Parse(text.AsSpan(0, text.Length - 1), CultureInfo.InvariantCulture);
        return new(factor, GridUnitType.Star);
    }

    /// <summary>Formats a grid length so that <see cref="ReadGridLength"/> restores it.</summary>
    /// <param name="length">The grid length.</param>
    /// <returns>The grid length text.</returns>
    private static string WriteGridLength(GridLength length)
    {
        if (length.IsAuto)
        {
            return "Auto";
        }

        var value = length.Value.ToString("R", CultureInfo.InvariantCulture);
        if (!length.IsStar)
        {
            return value;
        }

        return value == "1" ? "*" : $"{value}*";
    }

    /// <summary>Reads a row group.</summary>
    /// <param name="node">The row group element.</param>
    /// <param name="imageReader">The optional package image reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The parsed row group.</returns>
    private static TableRowGroup ReadRowGroup(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        var group = new TableRowGroup();
        ReadFormatting(node, group);
        foreach (var rowNode in node.Elements())
        {
            CheckElement(rowNode, depth + 1);
            if (rowNode.Name.LocalName != nameof(TableRow))
            {
                throw new NotSupportedException($"XAML row group child '{rowNode.Name.LocalName}' is not supported.");
            }

            var row = new TableRow();
            ReadFormatting(rowNode, row);
            foreach (var cellNode in rowNode.Elements())
            {
                CheckElement(cellNode, depth + CellDepthOffset);
                row.Cells.Add(ReadCell(cellNode, imageReader, depth + CellDepthOffset));
            }

            group.Rows.Add(row);
        }

        return group;
    }

    /// <summary>Reads a table cell and its blocks.</summary>
    /// <param name="node">The cell element.</param>
    /// <param name="imageReader">The optional package image reader.</param>
    /// <param name="depth">The current nesting depth.</param>
    /// <returns>The parsed cell.</returns>
    private static TableCell ReadCell(XElement node, Func<string, BitmapSource>? imageReader, int depth)
    {
        if (node.Name.LocalName != nameof(TableCell))
        {
            throw new NotSupportedException($"XAML table row child '{node.Name.LocalName}' is not supported.");
        }

        var cell = new TableCell();
        ReadFormatting(node, cell);
        ReadCellProperties(node, cell);
        foreach (var block in node.Elements())
        {
            cell.Blocks.Add(ReadBlock(block, imageReader, depth + 1));
        }

        return cell;
    }

    /// <summary>Reads the span, border, padding and alignment of a cell.</summary>
    /// <param name="node">The cell element.</param>
    /// <param name="cell">The cell receiving the values.</param>
    private static void ReadCellProperties(XElement node, TableCell cell)
    {
        if (node.Attribute(nameof(TableCell.ColumnSpan)) is { } columnSpan)
        {
            cell.ColumnSpan = int.Parse(columnSpan.Value, CultureInfo.InvariantCulture);
        }

        if (node.Attribute(nameof(TableCell.RowSpan)) is { } rowSpan)
        {
            cell.RowSpan = int.Parse(rowSpan.Value, CultureInfo.InvariantCulture);
        }

        if (node.Attribute(nameof(TableCell.BorderThickness)) is { } thickness)
        {
            cell.BorderThickness = (Thickness)new ThicknessConverter().ConvertFromInvariantString(thickness.Value)!;
        }

        if (node.Attribute(nameof(TableCell.Padding)) is { } padding)
        {
            cell.Padding = (Thickness)new ThicknessConverter().ConvertFromInvariantString(padding.Value)!;
        }

        if (node.Attribute(nameof(TableCell.BorderBrush)) is { } border)
        {
            cell.BorderBrush = new SolidColorBrush(Color.Parse(border.Value));
        }

        if (node.Attribute(nameof(TextAlignment)) is not { } alignment)
        {
            return;
        }

        cell.TextAlignment = Enum.Parse<TextAlignment>(alignment.Value, true);
    }

    /// <summary>Writes the properties and columns of a table element.</summary>
    /// <param name="node">The XML destination.</param>
    /// <param name="element">The table, row group, row or cell.</param>
    private static void WriteTableProperties(XElement node, TextElement element)
    {
        if (element is Table table)
        {
            if (table.HasLocalValue(Table.CellSpacingProperty))
            {
                node.SetAttributeValue(nameof(Table.CellSpacing), table.CellSpacing.ToString("R", CultureInfo.InvariantCulture));
            }

            WriteTableColumns(node, table);
        }
        else if (element is TableCell cell)
        {
            WriteCellProperties(node, cell);
        }
    }

    /// <summary>Writes the column definitions of a table.</summary>
    /// <param name="node">The table element.</param>
    /// <param name="table">The table.</param>
    private static void WriteTableColumns(XElement node, Table table)
    {
        if (table.Columns.Count == 0)
        {
            return;
        }

        var columns = new XElement(XName.Get(TableColumnsElement, PresentationNamespace));
        foreach (var column in table.Columns)
        {
            var columnNode = new XElement(XName.Get(nameof(TableColumn), PresentationNamespace), new XAttribute(nameof(TableColumn.Width), WriteGridLength(column.Width)));
            if (column.Background is SolidColorBrush background)
            {
                columnNode.SetAttributeValue(nameof(TableColumn.Background), ColorText(background.Color));
            }

            columns.Add(columnNode);
        }

        node.Add(columns);
    }

    /// <summary>Writes the locally set span, border, padding and alignment of a cell.</summary>
    /// <param name="node">The cell element.</param>
    /// <param name="cell">The cell.</param>
    private static void WriteCellProperties(XElement node, TableCell cell)
    {
        if (cell.ColumnSpan != 1)
        {
            node.SetAttributeValue(nameof(TableCell.ColumnSpan), cell.ColumnSpan.ToString(CultureInfo.InvariantCulture));
        }

        if (cell.RowSpan != 1)
        {
            node.SetAttributeValue(nameof(TableCell.RowSpan), cell.RowSpan.ToString(CultureInfo.InvariantCulture));
        }

        if (cell.HasLocalValue(TableCell.BorderThicknessProperty))
        {
            node.SetAttributeValue(nameof(TableCell.BorderThickness), cell.BorderThickness.ToString());
        }

        if (cell.HasLocalValue(TableCell.PaddingProperty))
        {
            node.SetAttributeValue(nameof(TableCell.Padding), cell.Padding.ToString());
        }

        if (cell.BorderBrush is SolidColorBrush border)
        {
            node.SetAttributeValue(nameof(TableCell.BorderBrush), ColorText(border.Color));
        }

        if (!cell.HasLocalValue(TableCell.TextAlignmentProperty))
        {
            return;
        }

        node.SetAttributeValue(nameof(TextAlignment), cell.TextAlignment);
    }
}
