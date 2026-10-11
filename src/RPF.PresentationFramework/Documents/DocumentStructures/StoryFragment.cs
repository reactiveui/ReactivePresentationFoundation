// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Represents a named fragment containing document structure blocks.</summary>
[ContentProperty("BlockElementList")]
public class StoryFragment : IAddChild, IEnumerable<BlockElement>
{
    /// <summary>Gets or sets the fragment name.</summary>
    public string FragmentName { get; set; }

    /// <summary>Gets or sets the fragment type.</summary>
    public string FragmentType { get; set; }

    /// <summary>Gets or sets the story name.</summary>
    public string StoryName { get; set; }

    /// <summary>Gets the block element list used for markup content.</summary>
    internal List<BlockElement> BlockElementList { get; } = new();

    /// <summary>Adds a section, paragraph, figure, list, table, or story break.</summary>
    /// <param name="element">The block to add.</param>
    public void Add(BlockElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        ((IAddChild)this).AddChild(element);
    }

    /// <summary>Gets an enumerator for the fragment's blocks.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<BlockElement> IEnumerable<BlockElement>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the fragment's blocks.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<BlockElement>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this fragment.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is SectionStructure or ParagraphStructure or FigureStructure or ListStructure or TableStructure or StoryBreak)
        {
            BlockElementList.Add((BlockElement)value);
            return;
        }

        throw new ArgumentException(
            $"Parameter of unexpected type '{value.GetType()}'. Expected types are '{typeof(SectionStructure)}', '{typeof(
                ParagraphStructure)}', '{typeof(FigureStructure)}', '{typeof(ListStructure)}', '{typeof(TableStructure)}', '{typeof(StoryBreak)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
