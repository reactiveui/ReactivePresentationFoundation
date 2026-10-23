// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups table row groups into a table.</summary>
public class TableStructure : SemanticBasicElement, IAddChild, IEnumerable<TableRowGroupStructure>
{
    /// <summary>Adds a table row group.</summary>
    /// <param name="tableRowGroup">The row group to add.</param>
    public void Add(TableRowGroupStructure tableRowGroup)
    {
        ArgumentNullException.ThrowIfNull(tableRowGroup);
        ((IAddChild)this).AddChild(tableRowGroup);
    }

    /// <summary>Gets an enumerator for the row groups.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<TableRowGroupStructure> IEnumerable<TableRowGroupStructure>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the row groups.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<TableRowGroupStructure>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this table.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is TableRowGroupStructure group)
        {
            BlockElementList.Add(group);
            return;
        }

        throw new ArgumentException(
            $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(TableRowGroupStructure)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
