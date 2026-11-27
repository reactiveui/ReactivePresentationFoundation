// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Xml.Linq;
using AngleSharp.Dom;

namespace System.Windows.Documents;

/// <summary>Converts lists and tables of pasted HTML.</summary>
internal sealed partial class RichHtmlImporter
{
    /// <summary>The most columns or rows a cell span may cover.</summary>
    private const int MaximumSpan = 64;

    /// <summary>The most columns that a converted table has.</summary>
    private const int MaximumColumns = 128;

    /// <summary>The thickness of the borders of a table that asks for a border.</summary>
    private const string CellBorderThickness = "1";

    /// <summary>The color of the borders of a table that asks for a border.</summary>
    private const string CellBorderColor = "#FF000000";

    /// <summary>Sets the numbering of an ordered list.</summary>
    /// <param name="element">The HTML list.</param>
    /// <param name="list">The XAML list.</param>
    private static void SetOrdered(IElement element, XElement list)
    {
        if (element.LocalName != "ol")
        {
            return;
        }

        list.SetAttributeValue(nameof(List.MarkerStyle), "Decimal");
        if (!int.TryParse(element.GetAttribute("start"), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var start) || start < 0)
        {
            return;
        }

        list.SetAttributeValue(nameof(List.StartIndex), start.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Tests whether a node is text of whitespace only.</summary>
    /// <param name="node">The HTML node.</param>
    /// <returns>Whether the node is blank text.</returns>
    private static bool IsBlankText(INode node) => node is IText { Data: var data } && string.IsNullOrWhiteSpace(data);

    /// <summary>Sets the marker style named by a <c>type</c> attribute or <c>list-style-type</c> declaration.</summary>
    /// <param name="element">The HTML list.</param>
    /// <param name="list">The XAML list.</param>
    private static void SetMarker(IElement element, XElement list)
    {
        if (element.GetAttribute("type") is { } type && RichHtmlStyle.TryMarker(type, out var marker))
        {
            list.SetAttributeValue(nameof(List.MarkerStyle), marker);
        }

        var style = element.GetAttribute("style");
        if (style is null)
        {
            return;
        }

        foreach (var declaration in style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = declaration.IndexOf(':');
            if (colon > 0 && declaration[..colon].Trim().Equals("list-style-type", StringComparison.OrdinalIgnoreCase)
                && RichHtmlStyle.TryMarker(declaration[(colon + 1)..], out marker))
            {
                list.SetAttributeValue(nameof(List.MarkerStyle), marker);
            }
        }
    }

    /// <summary>Adds an item for content that sits directly in a list without an item element.</summary>
    /// <param name="list">The XAML list.</param>
    /// <returns>The new item.</returns>
    private static XElement AddLooseItem(XElement list)
    {
        var item = Xaml(nameof(ListItem));
        list.Add(item);
        return item;
    }

    /// <summary>Reads a span attribute.</summary>
    /// <param name="cell">The HTML cell.</param>
    /// <param name="name">The attribute name.</param>
    /// <returns>The span from one to the maximum.</returns>
    private static int ReadSpan(IElement cell, string name) =>
        int.TryParse(cell.GetAttribute(name), NumberStyles.None, CultureInfo.InvariantCulture, out var span) ? Math.Clamp(span, 1, MaximumSpan) : 1;

    /// <summary>Tests whether a table asks for borders.</summary>
    /// <param name="table">The HTML table.</param>
    /// <returns>Whether its border attribute is a positive number.</returns>
    private static bool HasBorder(IElement table) =>
        table.GetAttribute("border") is { } border && int.TryParse(border, NumberStyles.None, CultureInfo.InvariantCulture, out var width) && width > 0;

    /// <summary>Finds the column a cell starts in and records the rows its span occupies.</summary>
    /// <param name="layout">The remaining row span of every column.</param>
    /// <param name="column">The first column to consider.</param>
    /// <param name="columnSpan">The column span of the cell.</param>
    /// <param name="rowSpan">The row span of the cell.</param>
    /// <returns>The first column of the cell.</returns>
    private static int PlaceCell(List<int> layout, int column, int columnSpan, int rowSpan)
    {
        while (column < layout.Count && layout[column] > 0)
        {
            column++;
        }

        while (layout.Count < column + columnSpan && layout.Count < MaximumColumns)
        {
            layout.Add(0);
        }

        for (var offset = 0; offset < columnSpan && column + offset < layout.Count; offset++)
        {
            layout[column + offset] = rowSpan;
        }

        return column;
    }

    /// <summary>Sets the span, weight and border attributes of a table cell.</summary>
    /// <param name="source">The HTML cell.</param>
    /// <param name="cell">The XAML cell.</param>
    /// <param name="bordered">Whether the cell gets a border.</param>
    /// <param name="columnSpan">The column span.</param>
    /// <param name="rowSpan">The row span.</param>
    private static void SetCellAttributes(IElement source, XElement cell, bool bordered, int columnSpan, int rowSpan)
    {
        if (source.LocalName == "th")
        {
            cell.SetAttributeValue(nameof(TextElement.FontWeight), BoldWeight);
        }

        if (columnSpan > 1)
        {
            cell.SetAttributeValue(nameof(TableCell.ColumnSpan), columnSpan.ToString(CultureInfo.InvariantCulture));
        }

        if (rowSpan > 1)
        {
            cell.SetAttributeValue(nameof(TableCell.RowSpan), rowSpan.ToString(CultureInfo.InvariantCulture));
        }

        if (!bordered)
        {
            return;
        }

        cell.SetAttributeValue(nameof(TableCell.BorderThickness), CellBorderThickness);
        cell.SetAttributeValue(nameof(TableCell.BorderBrush), CellBorderColor);
    }

    /// <summary>Converts an ordered or unordered list.</summary>
    /// <param name="element">The HTML list.</param>
    /// <param name="target">The XAML parent.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadList(IElement element, XElement target, int depth, bool preserve)
    {
        var list = Xaml(nameof(List));
        SetOrdered(element, list);
        SetMarker(element, list);
        RichHtmlStyle.Apply(element, list, true);
        ReadListChildren(element, list, depth, preserve);
        if (!list.HasElements)
        {
            return;
        }

        target.Add(list);
        _endsInline = false;
    }

    /// <summary>Converts the items of a list and the loose content between them.</summary>
    /// <param name="element">The HTML list.</param>
    /// <param name="list">The XAML list.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadListChildren(IElement element, XElement list, int depth, bool preserve)
    {
        XElement? loose = null;
        foreach (var child in element.ChildNodes)
        {
            if (IsSkipped(child))
            {
                continue;
            }

            if (child is IElement { LocalName: "li" } item)
            {
                loose = null;
                AddListItem(list, item, depth, preserve);
                continue;
            }

            if (loose is not null || !IsBlankText(child))
            {
                loose ??= AddLooseItem(list);
                ReadLooseChild(child, loose, depth, preserve);
            }
        }
    }

    /// <summary>Converts content that sits directly in a list into a paragraph of its item.</summary>
    /// <param name="child">The HTML node.</param>
    /// <param name="item">The XAML item.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadLooseChild(INode child, XElement item, int depth, bool preserve)
    {
        if (item.LastNode is not XElement { Name.LocalName: nameof(Paragraph) } paragraph)
        {
            paragraph = Xaml(nameof(Paragraph));
            item.Add(paragraph);
        }

        ReadInline(child, paragraph, depth + 1, preserve);
    }

    /// <summary>Converts a list item.</summary>
    /// <param name="list">The XAML list.</param>
    /// <param name="source">The HTML item.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void AddListItem(XElement list, IElement source, int depth, bool preserve)
    {
        var item = Xaml(nameof(ListItem));
        RichHtmlStyle.Apply(source, item, true);
        list.Add(item);
        ReadBlocks(source, item, depth + 1, preserve || RichHtmlStyle.PreservesWhitespace(source));
        if (item.HasElements)
        {
            return;
        }

        item.Add(Xaml(nameof(Paragraph)));
    }

    /// <summary>Converts a table with its columns, row groups, rows and cells.</summary>
    /// <param name="element">The HTML table.</param>
    /// <param name="target">The XAML parent.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadTable(IElement element, XElement target, int depth, bool preserve)
    {
        var table = Xaml(nameof(Table));
        var columns = new XElement(XName.Get("Table.Columns", RichXamlCodec.PresentationNamespace));
        table.Add(columns);
        var layout = new List<int>();
        ReadTableSections(element, table, target, layout, depth, preserve);
        var count = Math.Min(layout.Count, MaximumColumns);
        if (count == 0 || ReferenceEquals(table.LastNode, columns))
        {
            return;
        }

        for (var index = 0; index < count; index++)
        {
            columns.Add(Xaml(nameof(TableColumn)));
        }

        target.Add(table);
        _endsInline = false;
    }

    /// <summary>Converts the captions and row groups of a table.</summary>
    /// <param name="element">The HTML table.</param>
    /// <param name="table">The XAML table.</param>
    /// <param name="target">The XAML parent, which receives the captions as paragraphs.</param>
    /// <param name="layout">The remaining row span of every column.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void ReadTableSections(IElement element, XElement table, XElement target, List<int> layout, int depth, bool preserve)
    {
        var bordered = HasBorder(element);
        foreach (var section in element.Children)
        {
            if (section.LocalName == "caption" && !IsSkipped(section))
            {
                ReadParagraph(section, target, depth, preserve);
            }
            else if (section.LocalName is "thead" or "tbody" or "tfoot")
            {
                AddRowGroup(table, section, bordered, layout, depth, preserve);
            }
        }
    }

    /// <summary>Converts the rows of a table section into a row group.</summary>
    /// <param name="table">The XAML table.</param>
    /// <param name="section">The HTML section.</param>
    /// <param name="bordered">Whether cells get borders.</param>
    /// <param name="layout">The remaining row span of every column.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    private void AddRowGroup(XElement table, IElement section, bool bordered, List<int> layout, int depth, bool preserve)
    {
        var group = Xaml(nameof(TableRowGroup));
        foreach (var row in section.Children)
        {
            if (row.LocalName != "tr" || IsSkipped(row))
            {
                continue;
            }

            group.Add(ReadRow(row, bordered, layout, depth + 1, preserve));
        }

        if (!group.HasElements)
        {
            return;
        }

        table.Add(group);
    }

    /// <summary>Converts a table row.</summary>
    /// <param name="source">The HTML row.</param>
    /// <param name="bordered">Whether cells get borders.</param>
    /// <param name="layout">The remaining row span of every column.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    /// <returns>The XAML row.</returns>
    private XElement ReadRow(IElement source, bool bordered, List<int> layout, int depth, bool preserve)
    {
        var row = Xaml(nameof(TableRow));
        var column = 0;
        foreach (var cell in source.Children)
        {
            if (cell.LocalName is not ("td" or "th") || IsSkipped(cell))
            {
                continue;
            }

            var columnSpan = ReadSpan(cell, "colspan");
            var rowSpan = ReadSpan(cell, "rowspan");
            column = PlaceCell(layout, column, columnSpan, rowSpan);
            row.Add(ReadCell(cell, bordered, columnSpan, rowSpan, depth + 1, preserve));
            column += columnSpan;
        }

        for (var index = 0; index < layout.Count; index++)
        {
            layout[index] = Math.Max(0, layout[index] - 1);
        }

        return row;
    }

    /// <summary>Converts a table cell.</summary>
    /// <param name="source">The HTML cell.</param>
    /// <param name="bordered">Whether the cell gets a border.</param>
    /// <param name="columnSpan">The column span.</param>
    /// <param name="rowSpan">The row span.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="preserve">Whether whitespace is preserved.</param>
    /// <returns>The XAML cell.</returns>
    private XElement ReadCell(IElement source, bool bordered, int columnSpan, int rowSpan, int depth, bool preserve)
    {
        var cell = Xaml(nameof(TableCell));
        SetCellAttributes(source, cell, bordered, columnSpan, rowSpan);
        RichHtmlStyle.Apply(source, cell, true);
        ReadBlocks(source, cell, depth + 1, preserve || RichHtmlStyle.PreservesWhitespace(source));
        if (!cell.HasElements)
        {
            cell.Add(Xaml(nameof(Paragraph)));
        }

        return cell;
    }
}
