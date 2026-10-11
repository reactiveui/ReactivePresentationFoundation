// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Groups named inline elements into a paragraph.</summary>
public class ParagraphStructure : SemanticBasicElement, IAddChild, IEnumerable<NamedElement>
{
    /// <summary>Adds a named element.</summary>
    /// <param name="element">The named element to add.</param>
    public void Add(NamedElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }

    /// <summary>Gets an enumerator for the paragraph's named elements.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<NamedElement> IEnumerable<NamedElement>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the paragraph's named elements.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<NamedElement>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this paragraph.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is NamedElement namedElement)
        {
            BlockElementList.Add(namedElement);
            return;
        }

        throw new ArgumentException(
            $"Parameter of unexpected type '{value.GetType()}'. Expected type is '{typeof(NamedElement)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
