// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups cells into a table row.</summary>
public class TableRowStructure : SemanticBasicElement, IAddChild, IEnumerable<TableCellStructure>
{
    /// <summary>Adds a table cell.</summary>
    /// <param name="tableCell">The cell to add.</param>
    public void Add(TableCellStructure tableCell)
    {
        ArgumentNullException.ThrowIfNull(tableCell);
        ((IAddChild)this).AddChild(tableCell);
    }

    /// <summary>Gets an enumerator for the cells.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<TableCellStructure> IEnumerable<TableCellStructure>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the cells.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TableCellStructure>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this row.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is TableCellStructure cell)
        {
            BlockElementList.Add(cell);
            return;
        }

        throw new ArgumentException(
            $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(TableCellStructure)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
