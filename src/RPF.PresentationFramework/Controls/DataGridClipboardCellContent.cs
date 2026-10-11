// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Holds the clipboard content of one <see cref="DataGrid"/> cell.</summary>
public readonly struct DataGridClipboardCellContent : IEquatable<DataGridClipboardCellContent>
{
    /// <summary>Initializes a new instance of the <see cref="DataGridClipboardCellContent"/> struct.</summary>
    /// <param name="item">The data item of the row.</param>
    /// <param name="column">The column of the cell.</param>
    /// <param name="content">The clipboard content of the cell.</param>
    public DataGridClipboardCellContent(object item, DataGridColumn column, object? content)
    {
        Item = item;
        Column = column;
        Content = content;
    }

    /// <summary>Gets the column of the cell.</summary>
    public DataGridColumn Column { get; }

    /// <summary>Gets the clipboard content of the cell.</summary>
    public object? Content { get; }

    /// <summary>Gets the data item of the row.</summary>
    public object Item { get; }

    /// <summary>Determines whether two contents are equal.</summary>
    /// <param name="clipboardCellContent1">The first content.</param>
    /// <param name="clipboardCellContent2">The second content.</param>
    /// <returns><see langword="true"/> when the contents are equal.</returns>
    public static bool operator ==(DataGridClipboardCellContent clipboardCellContent1, DataGridClipboardCellContent clipboardCellContent2) =>
        clipboardCellContent1.Equals(clipboardCellContent2);

    /// <summary>Determines whether two contents differ.</summary>
    /// <param name="clipboardCellContent1">The first content.</param>
    /// <param name="clipboardCellContent2">The second content.</param>
    /// <returns><see langword="true"/> when the contents differ.</returns>
    public static bool operator !=(DataGridClipboardCellContent clipboardCellContent1, DataGridClipboardCellContent clipboardCellContent2) =>
        !clipboardCellContent1.Equals(clipboardCellContent2);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DataGridClipboardCellContent other && Equals(other);

    /// <inheritdoc/>
    public bool Equals(DataGridClipboardCellContent other) =>
        ReferenceEquals(Column, other.Column) && Equals(Content, other.Content) && Equals(Item, other.Item);

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Column, Content, Item);
}
