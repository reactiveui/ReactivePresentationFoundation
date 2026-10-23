// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups rows into a table row group.</summary>
public class TableRowGroupStructure : SemanticBasicElement, IAddChild, IEnumerable<TableRowStructure>
{
    /// <summary>Adds a table row.</summary>
    /// <param name="tableRow">The row to add.</param>
    public void Add(TableRowStructure tableRow)
    {
        ArgumentNullException.ThrowIfNull(tableRow);
        ((IAddChild)this).AddChild(tableRow);
    }

    /// <summary>Gets an enumerator for the rows.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<TableRowStructure> IEnumerable<TableRowStructure>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the rows.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TableRowStructure>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this row group.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is TableRowStructure row)
        {
            BlockElementList.Add(row);
            return;
        }

        throw new ArgumentException(
            $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(TableRowStructure)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
