// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups blocks into a table cell.</summary>
public class TableCellStructure : SemanticBasicElement, IAddChild, IEnumerable<BlockElement>
{
    /// <summary>Gets or sets the number of rows spanned by the cell.</summary>
    public int RowSpan { get; set; } = 1;

    /// <summary>Gets or sets the number of columns spanned by the cell.</summary>
    public int ColumnSpan { get; set; } = 1;

    /// <summary>Adds a paragraph, table, list, or figure.</summary>
    /// <param name="element">The block to add.</param>
    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }

    /// <summary>Gets an enumerator for the cell's blocks.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the cell's blocks.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<BlockElement>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this cell.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is ParagraphStructure or TableStructure or ListStructure or FigureStructure)
        {
            BlockElementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(
            $"Parameter of unexpected type '{value.GetType()}'. Expected types are '{typeof(ParagraphStructure)}', '{typeof(TableStructure)}', '{typeof(ListStructure)}', '{typeof(FigureStructure)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
