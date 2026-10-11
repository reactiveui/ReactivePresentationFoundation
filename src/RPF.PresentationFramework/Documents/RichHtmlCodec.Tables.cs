// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Xml.Linq;

namespace System.Windows.Documents;

/// <summary>Writes tables and lists of a flow document as HTML tables and lists.</summary>
internal static partial class RichHtmlCodec
{
    /// <summary>The HTML list item tag.</summary>
    private const string ListItemTag = "li";

    /// <summary>The CSS declaration that keeps the white space of a block.</summary>
    private const string PreservedWhiteSpace = "white-space:pre-wrap;";

    /// <summary>Gets whether an element of the XAML tree is a table, a row group, a row, a cell, a list or a list item, which have their own HTML writers.</summary>
    /// <param name="name">The local name of the XAML element.</param>
    /// <returns>Whether the element is written as a table or list element.</returns>
    private static bool IsTableOrListElement(string name) =>
        name is nameof(Table) or nameof(List) or nameof(ListItem);

    /// <summary>Writes a table, a list or a list item.</summary>
    /// <param name="source">The XAML element.</param>
    /// <returns>The HTML element.</returns>
    private static XElement WriteTableOrList(XElement source) => source.Name.LocalName switch
    {
        nameof(Table) => WriteTable(source),
        nameof(List) => WriteList(source),
        _ => WriteListItem(source),
    };

    /// <summary>Writes a table with its row groups, rows and cells, where the column definitions of the table are not written.</summary>
    /// <param name="source">The XAML table.</param>
    /// <returns>The HTML table.</returns>
    private static XElement WriteTable(XElement source)
    {
        var table = new XElement(TableTag, new XAttribute(StyleAttributeName, $"border-collapse:collapse;{PreservedWhiteSpace}"));
        if (source.Attribute(nameof(Table.CellSpacing)) is { } spacing)
        {
            table.SetAttributeValue("cellspacing", spacing.Value);
        }

        foreach (var group in source.Elements())
        {
            if (group.Name.LocalName != nameof(TableRowGroup))
            {
                continue;
            }

            var body = new XElement(TableBodyTag);
            foreach (var row in group.Elements())
            {
                if (row.Name.LocalName == nameof(TableRow))
                {
                    body.Add(WriteRow(row));
                }
            }

            table.Add(body);
        }

        return table;
    }

    /// <summary>Writes a table row.</summary>
    /// <param name="source">The XAML row.</param>
    /// <returns>The HTML row.</returns>
    private static XElement WriteRow(XElement source)
    {
        var row = new XElement(RowTag);
        foreach (var cell in source.Elements())
        {
            if (cell.Name.LocalName == nameof(TableCell))
            {
                row.Add(WriteCell(cell));
            }
        }

        return row;
    }

    /// <summary>Writes a table cell with its spans, border, padding, alignment and blocks.</summary>
    /// <param name="source">The XAML cell.</param>
    /// <returns>The HTML cell.</returns>
    private static XElement WriteCell(XElement source)
    {
        var cell = new XElement(CellTag);
        var style = new StringBuilder(PreservedWhiteSpace);
        foreach (var attribute in source.Attributes())
        {
            WriteCellAttribute(cell, style, attribute);
        }

        cell.SetAttributeValue(StyleAttributeName, style.ToString());
        foreach (var child in source.Elements())
        {
            cell.Add(WriteElement(child));
        }

        return cell;
    }

    /// <summary>Writes one attribute of a cell as an HTML attribute or a CSS declaration, and leaves out the attributes that HTML cannot hold.</summary>
    /// <param name="cell">The HTML cell.</param>
    /// <param name="style">The CSS declarations of the cell.</param>
    /// <param name="attribute">The XAML attribute.</param>
    private static void WriteCellAttribute(XElement cell, StringBuilder style, XAttribute attribute)
    {
        var value = attribute.Value;
        var name = attribute.Name.LocalName;
        if (name == nameof(TableCell.ColumnSpan))
        {
            cell.SetAttributeValue(ColumnSpanAttribute, value);
        }
        else if (name == nameof(TableCell.RowSpan))
        {
            cell.SetAttributeValue(RowSpanAttribute, value);
        }
        else if (name == nameof(TableCell.BorderThickness))
        {
            _ = style.Append("border-style:solid;border-width:").Append(CssLengths(value)).Append(';');
        }
        else if (name == nameof(TableCell.Padding))
        {
            _ = style.Append("padding:").Append(CssLengths(value)).Append(';');
        }
        else if (name == nameof(TableCell.BorderBrush))
        {
            _ = style.Append("border-color:").Append(CssColor(value)).Append(';');
        }
        else if (name == nameof(TextAlignment))
        {
            _ = style.Append("text-align:").Append(value).Append(';');
        }
    }

    /// <summary>Converts a thickness to the CSS box shorthand in pixels, which lists top, right, bottom and left.</summary>
    /// <param name="value">The thickness, as the XAML writer writes it: the left, top, right and bottom sides.</param>
    /// <returns>The CSS lengths.</returns>
    private static string CssLengths(string value)
    {
        var thickness = (Thickness)new ThicknessConverter().ConvertFromInvariantString(value)!;
        var top = CssLength(thickness.Top);
        var right = CssLength(thickness.Right);
        var bottom = CssLength(thickness.Bottom);
        var left = CssLength(thickness.Left);
        return top == right && top == bottom && top == left ? top : string.Create(CultureInfo.InvariantCulture, $"{top} {right} {bottom} {left}");
    }

    /// <summary>Formats a length of a thickness in pixels, where an automatic side counts as zero.</summary>
    /// <param name="length">The length.</param>
    /// <returns>The CSS length.</returns>
    private static string CssLength(double length) => string.Create(CultureInfo.InvariantCulture, $"{(double.IsFinite(length) ? length : 0D):R}px");

    /// <summary>Writes a list as an ordered or an unordered HTML list.</summary>
    /// <param name="source">The XAML list.</param>
    /// <returns>The HTML list.</returns>
    private static XElement WriteList(XElement source)
    {
        var marker = source.Attribute(nameof(List.MarkerStyle))?.Value ?? nameof(TextMarkerStyle.Disc);
        var style = Enum.TryParse<TextMarkerStyle>(marker, true, out var parsed) ? parsed : TextMarkerStyle.Disc;
        var ordered = style is >= TextMarkerStyle.LowerRoman and <= TextMarkerStyle.Decimal;
        var list = new XElement(ordered ? OrderedListTag : UnorderedListTag, new XAttribute(StyleAttributeName, $"{PreservedWhiteSpace}list-style-type:{CssMarker(style)};"));
        if (ordered && source.Attribute(nameof(List.StartIndex)) is { } startIndex)
        {
            list.SetAttributeValue("start", startIndex.Value);
        }

        foreach (var item in source.Elements())
        {
            if (item.Name.LocalName == nameof(ListItem))
            {
                list.Add(WriteListItem(item));
            }
        }

        return list;
    }

    /// <summary>Writes a list item with its blocks.</summary>
    /// <param name="source">The XAML list item.</param>
    /// <returns>The HTML list item.</returns>
    private static XElement WriteListItem(XElement source)
    {
        var item = new XElement(ListItemTag, new XAttribute(StyleAttributeName, PreservedWhiteSpace));
        foreach (var child in source.Elements())
        {
            item.Add(WriteElement(child));
        }

        return item;
    }

    /// <summary>Maps a marker style to the CSS list style type.</summary>
    /// <param name="style">The marker style.</param>
    /// <returns>The CSS value.</returns>
    private static string CssMarker(TextMarkerStyle style) => style switch
    {
        TextMarkerStyle.None => "none",
        TextMarkerStyle.Circle => "circle",
        TextMarkerStyle.Square or TextMarkerStyle.Box => "square",
        TextMarkerStyle.LowerRoman => "lower-roman",
        TextMarkerStyle.UpperRoman => "upper-roman",
        TextMarkerStyle.LowerLatin => "lower-alpha",
        TextMarkerStyle.UpperLatin => "upper-alpha",
        TextMarkerStyle.Decimal => "decimal",
        _ => "disc",
    };
}
