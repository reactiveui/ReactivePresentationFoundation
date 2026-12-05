// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Xml.Linq;
using AngleSharp.Dom;

namespace System.Windows.Documents;

/// <summary>Reads the tables and lists that the HTML writer writes, with the same strict grammar as the other elements.</summary>
internal static partial class RichHtmlCodec
{
    /// <summary>The HTML table tag.</summary>
    private const string TableTag = "table";

    /// <summary>The HTML attribute that holds the column span of a cell.</summary>
    private const string ColumnSpanAttribute = "colspan";

    /// <summary>The HTML attribute that holds the row span of a cell.</summary>
    private const string RowSpanAttribute = "rowspan";

    /// <summary>The HTML table body tag.</summary>
    private const string TableBodyTag = "tbody";

    /// <summary>The HTML table row tag.</summary>
    private const string RowTag = "tr";

    /// <summary>The HTML table cell tag.</summary>
    private const string CellTag = "td";

    /// <summary>The HTML unordered list tag.</summary>
    private const string UnorderedListTag = "ul";

    /// <summary>The HTML ordered list tag.</summary>
    private const string OrderedListTag = "ol";

    /// <summary>The element name of the column definitions of a table.</summary>
    private const string TableColumnsName = "Table.Columns";

    /// <summary>The CSS property that sets the white space handling.</summary>
    private const string WhiteSpaceProperty = "white-space";

    /// <summary>The CSS property that aligns the text of a cell.</summary>
    private const string TextAlignProperty = "text-align";

    /// <summary>The most columns or rows that a cell may span.</summary>
    private const int MaximumCellSpan = 1_000;

    /// <summary>The number of sides of a CSS shorthand that gives top and bottom, then left and right.</summary>
    private const int PairSides = 2;

    /// <summary>The number of sides of a CSS shorthand that gives top, the horizontal sides and bottom.</summary>
    private const int TripleSides = 3;

    /// <summary>The number of sides of a CSS shorthand that gives every side.</summary>
    private const int AllSides = 4;

    /// <summary>Tests whether an HTML tag is read as a table or a list.</summary>
    /// <param name="tag">The HTML tag.</param>
    /// <returns>Whether the tag starts a table or a list.</returns>
    private static bool IsStructureTag(string tag) => tag is TableTag or UnorderedListTag or OrderedListTag;

    /// <summary>Reads a table or a list.</summary>
    /// <param name="source">The HTML table or list.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The XAML table or list.</returns>
    private static XElement ReadStructure(IElement source, int depth)
    {
        ParagraphBoundary(depth);
        return source.LocalName == TableTag ? ReadTableElement(source, depth) : ReadListElement(source, depth);
    }

    /// <summary>Reads a table with its row groups, rows and cells and defines as many columns as the cells need.</summary>
    /// <param name="source">The HTML table.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The XAML table.</returns>
    private static XElement ReadTableElement(IElement source, int depth)
    {
        var table = Xaml(nameof(Table));
        ReadStructureAttributes(source, table);
        var columns = Xaml(TableColumnsName);
        table.Add(columns);
        List<int> coveredUntil = [];
        var rowIndex = 0;
        foreach (var child in source.ChildNodes)
        {
            if (IsIgnorable(child))
            {
                continue;
            }

            if (child is not IElement { LocalName: TableBodyTag or "thead" or "tfoot" } section)
            {
                throw new NotSupportedException("HTML table content other than row groups is not supported.");
            }

            table.Add(ReadRowGroupElement(section, depth + 1, coveredUntil, ref rowIndex));
        }

        for (var index = 0; index < coveredUntil.Count; index++)
        {
            columns.Add(Xaml(nameof(TableColumn)));
        }

        return table;
    }

    /// <summary>Reads a row group.</summary>
    /// <param name="source">The HTML row group.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="coveredUntil">The row index that each column is covered until by a row span.</param>
    /// <param name="rowIndex">The index of the next row of the table.</param>
    /// <returns>The XAML row group.</returns>
    private static XElement ReadRowGroupElement(IElement source, int depth, List<int> coveredUntil, ref int rowIndex)
    {
        ParagraphBoundary(depth);
        var group = Xaml(nameof(TableRowGroup));
        ReadStructureAttributes(source, group);
        foreach (var child in source.ChildNodes)
        {
            if (IsIgnorable(child))
            {
                continue;
            }

            if (child is not IElement { LocalName: RowTag } row)
            {
                throw new NotSupportedException("HTML row group content other than rows is not supported.");
            }

            group.Add(ReadRowElement(row, depth + 1, coveredUntil, rowIndex));
            rowIndex++;
        }

        return group;
    }

    /// <summary>Reads a row and places its cells in the columns that earlier row spans leave free.</summary>
    /// <param name="source">The HTML row.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <param name="coveredUntil">The row index that each column is covered until by a row span.</param>
    /// <param name="rowIndex">The index of the row.</param>
    /// <returns>The XAML row.</returns>
    private static XElement ReadRowElement(IElement source, int depth, List<int> coveredUntil, int rowIndex)
    {
        ParagraphBoundary(depth);
        var row = Xaml(nameof(TableRow));
        ReadStructureAttributes(source, row);
        var column = 0;
        foreach (var child in source.ChildNodes)
        {
            if (IsIgnorable(child))
            {
                continue;
            }

            if (child is not IElement { LocalName: CellTag } cell)
            {
                throw new NotSupportedException("HTML row content other than data cells is not supported.");
            }

            var columnSpan = ReadSpan(cell, ColumnSpanAttribute);
            var rowSpan = ReadSpan(cell, RowSpanAttribute);
            while (column < coveredUntil.Count && coveredUntil[column] > rowIndex)
            {
                column++;
            }

            for (var index = column; index < column + columnSpan; index++)
            {
                if (index == coveredUntil.Count)
                {
                    coveredUntil.Add(0);
                }

                coveredUntil[index] = rowIndex + rowSpan;
            }

            column += columnSpan;
            row.Add(ReadCellElement(cell, depth + 1));
        }

        return row;
    }

    /// <summary>Reads a table cell and its blocks.</summary>
    /// <param name="source">The HTML cell.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The XAML cell.</returns>
    private static XElement ReadCellElement(IElement source, int depth)
    {
        ParagraphBoundary(depth);
        var cell = Xaml(nameof(TableCell));
        ReadStructureAttributes(source, cell);
        ReadBlocks(source, cell, depth + 1);
        if (!cell.HasElements)
        {
            cell.Add(Xaml(nameof(Paragraph)));
        }

        return cell;
    }

    /// <summary>Reads the span of a cell.</summary>
    /// <param name="cell">The HTML cell.</param>
    /// <param name="attribute">The span attribute.</param>
    /// <returns>The span, which is one when the attribute is absent.</returns>
    private static int ReadSpan(IElement cell, string attribute) => cell.GetAttribute(attribute) is { } text ? ParseSpan(text) : 1;

    /// <summary>Reads a list and its items.</summary>
    /// <param name="source">The HTML list.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The XAML list.</returns>
    private static XElement ReadListElement(IElement source, int depth)
    {
        var list = Xaml(nameof(List));
        ReadStructureAttributes(source, list);
        if (list.Attribute(nameof(List.MarkerStyle)) is null)
        {
            list.SetAttributeValue(nameof(List.MarkerStyle), source.LocalName == OrderedListTag ? nameof(TextMarkerStyle.Decimal) : nameof(TextMarkerStyle.Disc));
        }

        foreach (var child in source.ChildNodes)
        {
            if (IsIgnorable(child))
            {
                continue;
            }

            if (child is not IElement { LocalName: ListItemTag } item)
            {
                throw new NotSupportedException("HTML list content other than list items is not supported.");
            }

            list.Add(ReadListItemElement(item, depth + 1));
        }

        return list;
    }

    /// <summary>Reads a list item and its blocks.</summary>
    /// <param name="source">The HTML list item.</param>
    /// <param name="depth">The nesting depth.</param>
    /// <returns>The XAML list item.</returns>
    private static XElement ReadListItemElement(IElement source, int depth)
    {
        ParagraphBoundary(depth);
        var item = Xaml(nameof(ListItem));
        ReadStructureAttributes(source, item);
        ReadBlocks(source, item, depth + 1);
        if (!item.HasElements)
        {
            item.Add(Xaml(nameof(Paragraph)));
        }

        return item;
    }

    /// <summary>Reads the attributes and the inline style of a table or list element and rejects what the writer does not write.</summary>
    /// <param name="source">The HTML element.</param>
    /// <param name="target">The XAML destination.</param>
    private static void ReadStructureAttributes(IElement source, XElement target)
    {
        foreach (var attribute in source.Attributes)
        {
            if (attribute.Name == StyleAttributeName)
            {
                ReadStructureStyle(source.LocalName, attribute.Value, target);
            }
            else if (!IsPassiveAttribute(source, attribute))
            {
                ReadStructureAttribute(source.LocalName, attribute, target);
            }
        }
    }

    /// <summary>Reads one attribute of a table or list element.</summary>
    /// <param name="tag">The HTML tag.</param>
    /// <param name="attribute">The HTML attribute.</param>
    /// <param name="target">The XAML destination.</param>
    private static void ReadStructureAttribute(string tag, IAttr attribute, XElement target)
    {
        var value = attribute.Value;
        var (name, text) = (tag, attribute.Name) switch
        {
            (TableTag, "cellspacing") => (nameof(Table.CellSpacing), Spacing(value)),
            (CellTag, ColumnSpanAttribute) => (nameof(TableCell.ColumnSpan), ParseSpan(value).ToString(CultureInfo.InvariantCulture)),
            (CellTag, RowSpanAttribute) => (nameof(TableCell.RowSpan), ParseSpan(value).ToString(CultureInfo.InvariantCulture)),
            (OrderedListTag, "start") => (nameof(List.StartIndex), ParseStart(value)),
            _ => throw new NotSupportedException($"HTML attribute '{attribute.Name}' is not supported."),
        };
        target.SetAttributeValue(name, text);
    }

    /// <summary>Parses the start index of an ordered list.</summary>
    /// <param name="value">The attribute text.</param>
    /// <returns>The normalized start index.</returns>
    private static string ParseStart(string value) =>
        int.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);

    /// <summary>Parses the value of a span attribute.</summary>
    /// <param name="value">The attribute text.</param>
    /// <returns>The span.</returns>
    private static int ParseSpan(string value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var span) && span >= 1 && span <= MaximumCellSpan
            ? span
            : throw new FormatException("The HTML span is not supported.");

    /// <summary>Validates the spacing between the cells of a table.</summary>
    /// <param name="value">The attribute text.</param>
    /// <returns>The normalized spacing.</returns>
    private static string Spacing(string value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var spacing) && double.IsFinite(spacing) && spacing >= 0
            ? spacing.ToString("R", CultureInfo.InvariantCulture)
            : throw new FormatException("The HTML cell spacing is not supported.");

    /// <summary>Reads the declarations of the inline style of a table or list element.</summary>
    /// <param name="tag">The HTML tag.</param>
    /// <param name="style">The declarations.</param>
    /// <param name="target">The XAML destination.</param>
    private static void ReadStructureStyle(string tag, string style, XElement target)
    {
        foreach (var declaration in style.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var colon = declaration.IndexOf(':');
            if (colon < 1)
            {
                throw new FormatException("Invalid CSS declaration.");
            }

            ReadStructureDeclaration(tag, declaration[..colon].Trim().ToLowerInvariant(), declaration[(colon + 1)..].Trim(), target);
        }
    }

    /// <summary>Reads one declaration of a table or list element.</summary>
    /// <param name="tag">The HTML tag.</param>
    /// <param name="property">The CSS property.</param>
    /// <param name="value">The CSS value.</param>
    /// <param name="target">The XAML destination.</param>
    private static void ReadStructureDeclaration(string tag, string property, string value, XElement target)
    {
        (string? Name, string? Text) assignment = (tag, property) switch
        {
            (_, WhiteSpaceProperty) when value.Equals("pre-wrap", StringComparison.OrdinalIgnoreCase) => default,
            (TableTag, "border-collapse") when value.Equals("collapse", StringComparison.OrdinalIgnoreCase) => default,
            (CellTag, "border-style") when value.Equals("solid", StringComparison.OrdinalIgnoreCase) => default,
            (CellTag, "border-width") => (nameof(TableCell.BorderThickness), CssThickness(value)),
            (CellTag, "padding") => (nameof(TableCell.Padding), CssThickness(value)),
            (CellTag, "border-color") => (nameof(TableCell.BorderBrush), ReadColor(value)),
            (CellTag, TextAlignProperty) => (nameof(TextAlignment), Alignment(value)),
            (UnorderedListTag or OrderedListTag, "list-style-type") => (nameof(List.MarkerStyle), ReadMarker(value)),
            _ => throw new NotSupportedException($"CSS property '{property}' is not supported."),
        };
        if (assignment.Name is not null)
        {
            target.SetAttributeValue(assignment.Name, assignment.Text);
        }
    }

    /// <summary>Converts the CSS list style type to a marker style.</summary>
    /// <param name="value">The CSS value.</param>
    /// <returns>The name of the marker style.</returns>
    private static string ReadMarker(string value) => value.ToLowerInvariant() switch
    {
        "none" => nameof(TextMarkerStyle.None),
        "disc" => nameof(TextMarkerStyle.Disc),
        "circle" => nameof(TextMarkerStyle.Circle),
        "square" => nameof(TextMarkerStyle.Square),
        "lower-roman" => nameof(TextMarkerStyle.LowerRoman),
        "upper-roman" => nameof(TextMarkerStyle.UpperRoman),
        "lower-alpha" or "lower-latin" => nameof(TextMarkerStyle.LowerLatin),
        "upper-alpha" or "upper-latin" => nameof(TextMarkerStyle.UpperLatin),
        "decimal" => nameof(TextMarkerStyle.Decimal),
        _ => throw new NotSupportedException("Unsupported HTML list style."),
    };

    /// <summary>Converts a CSS box shorthand, which lists top, right, bottom and left, to the left, top, right and bottom of a thickness.</summary>
    /// <param name="value">The CSS lengths.</param>
    /// <returns>The thickness text.</returns>
    private static string CssThickness(string value)
    {
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is 0 or > AllSides)
        {
            throw new FormatException("The CSS box lengths are not supported.");
        }

        var top = ReadLength(parts[0]);
        var right = parts.Length > 1 ? ReadLength(parts[1]) : top;
        var bottom = parts.Length >= TripleSides ? ReadLength(parts[PairSides]) : top;
        var left = parts.Length == AllSides ? ReadLength(parts[TripleSides]) : right;
        return string.Create(CultureInfo.InvariantCulture, $"{left:R},{top:R},{right:R},{bottom:R}");
    }

    /// <summary>Reads a CSS length that may be zero.</summary>
    /// <param name="value">The CSS length.</param>
    /// <returns>The length in device independent pixels.</returns>
    private static double ReadLength(string value)
    {
        var scale = 1D;
        if (value.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            value = value[..^UnitSuffixLength];
        }
        else if (value.EndsWith("pt", StringComparison.OrdinalIgnoreCase))
        {
            value = value[..^UnitSuffixLength];
            scale = PixelsPerPoint;
        }

        var number = double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture) * scale;
        return double.IsFinite(number) && number >= 0 ? number : throw new FormatException("CSS box lengths must be finite and not negative.");
    }

    /// <summary>Finds the last child element of an HTML element.</summary>
    /// <param name="parent">The HTML element.</param>
    /// <returns>The last element child, or null.</returns>
    private static IElement? LastElementChild(IElement parent)
    {
        IElement? last = null;
        foreach (var child in parent.Children)
        {
            last = child;
        }

        return last;
    }

    /// <summary>Tests whether the last block of a table ends with a paragraph.</summary>
    /// <param name="table">The HTML table.</param>
    /// <returns>Whether the last cell of the last row ends with a paragraph.</returns>
    private static bool TableEndsWithParagraph(IElement table)
    {
        var section = LastElementChild(table);
        var row = section is null ? null : LastElementChild(section);
        var cell = row is null ? null : LastElementChild(row);
        return cell is not null && EndsWithParagraph(cell);
    }

    /// <summary>Tests whether the last item of a list ends with a paragraph.</summary>
    /// <param name="list">The HTML list.</param>
    /// <returns>Whether the last list item ends with a paragraph.</returns>
    private static bool ListEndsWithParagraph(IElement list) => LastElementChild(list) is { } item && EndsWithParagraph(item);
}
