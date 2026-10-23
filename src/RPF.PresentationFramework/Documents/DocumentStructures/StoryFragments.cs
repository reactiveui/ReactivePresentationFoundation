// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions derived from the .NET Foundation dotnet/wpf repository.
// Copyright (c) .NET Foundation and contributors. Licensed under the MIT License.
#nullable disable annotations
using System.Collections;
using System.Windows.Markup;

[assembly: XmlnsDefinition("http://schemas.microsoft.com/xps/2005/06/documentstructure", "System.Windows.Documents.DocumentStructures")]

namespace System.Windows.Documents.DocumentStructures;

/// <summary>Contains the story fragments in a document.</summary>
[ContentProperty("StoryFragmentList")]
public class StoryFragments : IAddChild, IEnumerable<StoryFragment>
{
    /// <summary>Gets the story fragment list used for markup content.</summary>
    internal List<StoryFragment> StoryFragmentList { get; } = new();

    /// <summary>Adds a story fragment.</summary>
    /// <param name="storyFragment">The story fragment to add.</param>
    public void Add(StoryFragment storyFragment)
    {
        ArgumentNullException.ThrowIfNull(storyFragment);
        ((IAddChild)this).AddChild(storyFragment);
    }

    /// <summary>Gets an enumerator for the story fragments.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator<StoryFragment> IEnumerable<StoryFragment>.GetEnumerator() => throw new NotSupportedException();

    /// <summary>Gets an enumerator for the story fragments.</summary>
    /// <returns>An enumerator; this WPF collection contract does not support enumeration.</returns>
    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable<StoryFragment>)this).GetEnumerator();

    /// <summary>Adds a child object accepted by this collection.</summary>
    /// <param name="value">The child object to add.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is StoryFragment fragment)
        {
            StoryFragmentList.Add(fragment);
            return;
        }

        throw new ArgumentException(
            $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(StoryFragment)}'.",
            nameof(value));
    }

    /// <summary>Accepts a markup text node.</summary>
    /// <param name="text">The text content.</param>
    void IAddChild.AddText(string text)
    {
    }
}
