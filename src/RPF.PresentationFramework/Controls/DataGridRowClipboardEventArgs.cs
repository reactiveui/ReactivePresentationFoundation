// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace System.Windows.Controls;

/// <summary>Provides data for the <see cref="DataGrid.CopyingRowClipboardContent"/> event.</summary>
public class DataGridRowClipboardEventArgs : EventArgs
{
    /// <summary>Initializes a new instance of the <see cref="DataGridRowClipboardEventArgs"/> class.</summary>
    /// <param name="item">The data item of the row.</param>
    /// <param name="startColumnDisplayIndex">The display index of the first copied column.</param>
    /// <param name="endColumnDisplayIndex">The display index of the last copied column.</param>
    /// <param name="isColumnHeadersRow">Whether the row holds the column headers.</param>
    public DataGridRowClipboardEventArgs(object item, int startColumnDisplayIndex, int endColumnDisplayIndex, bool isColumnHeadersRow)
    {
        Item = item;
        StartColumnDisplayIndex = startColumnDisplayIndex;
        EndColumnDisplayIndex = endColumnDisplayIndex;
        IsColumnHeadersRow = isColumnHeadersRow;
    }

    /// <summary>Gets the clipboard content of the cells of the row.</summary>
    public List<DataGridClipboardCellContent> ClipboardRowContent { get; } = [];

    /// <summary>Gets the display index of the last copied column.</summary>
    public int EndColumnDisplayIndex { get; }

    /// <summary>Gets a value indicating whether the row holds the column headers.</summary>
    public bool IsColumnHeadersRow { get; }

    /// <summary>Gets the data item of the row.</summary>
    public object Item { get; }

    /// <summary>Gets the display index of the first copied column.</summary>
    public int StartColumnDisplayIndex { get; }

    /// <summary>Formats the clipboard values of the row cells for a clipboard format.</summary>
    /// <param name="format">The clipboard format, for example <c>Text</c> or <c>CSV</c>.</param>
    /// <returns>The formatted row.</returns>
    public string FormatClipboardCellValues(string format)
    {
        var separator = string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase) ? ',' : '\t';
        var builder = new StringBuilder();
        for (var i = 0; i < ClipboardRowContent.Count; i++)
        {
            if (i > 0)
            {
                _ = builder.Append(separator);
            }

            AppendCell(builder, ClipboardRowContent[i].Content, separator);
        }

        return builder.ToString();
    }

    /// <summary>Appends a cell value, quoting it when it contains separators or line breaks.</summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="content">The cell content.</param>
    /// <param name="separator">The cell separator.</param>
    private static void AppendCell(StringBuilder builder, object? content, char separator)
    {
        var text = content?.ToString() ?? string.Empty;
        if (text.IndexOfAny([separator, '"', '\r', '\n']) < 0)
        {
            _ = builder.Append(text);
            return;
        }

        _ = builder.Append('"').Append(text.Replace("\"", "\"\"")).Append('"');
    }
}
