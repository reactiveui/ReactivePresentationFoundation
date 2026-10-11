// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups list items into a list.</summary>
public class ListStructure : SemanticBasicElement, IAddChild, IEnumerable<ListItemStructure>
{
    /// <summary>Adds a list item.</summary>
    /// <param name="listItem">The list item to add.</param>
    public void Add(ListItemStructure listItem)
    {
        ArgumentNullException.ThrowIfNull(listItem);
        ((IAddChild)this).AddChild(listItem);
    }

    /// <summary>Gets an enumerator for the list items.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<ListItemStructure> IEnumerable<ListItemStructure>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the list items.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<ListItemStructure>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this list.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is ListItemStructure item)
        {
            BlockElementList.Add(item);
            return;
        }

        throw new ArgumentException(
            $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(ListItemStructure)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
