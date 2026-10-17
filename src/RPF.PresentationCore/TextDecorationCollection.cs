// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Contains text decoration lines.</summary>
[System.ComponentModel.TypeConverter(typeof(TextDecorationCollectionConverter))]
public sealed class TextDecorationCollection : System.Collections.ObjectModel.Collection<TextDecoration>
{
    /// <summary>Initializes a new instance of the <see cref="TextDecorationCollection"/> class.</summary>
    public TextDecorationCollection()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextDecorationCollection"/> class with the specified initial capacity.</summary>
    /// <param name="capacity">The initial capacity; negative values are treated as zero.</param>
    public TextDecorationCollection(int capacity)
        : base(new List<TextDecoration>(Math.Max(0, capacity)))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextDecorationCollection"/> class by copying the decorations from a collection.</summary>
    /// <param name="collection">The decorations to copy.</param>
    public TextDecorationCollection(IEnumerable<TextDecoration> collection)
    {
        ArgumentNullException.ThrowIfNull(collection);
        foreach (TextDecoration decoration in collection)
        {
            if (decoration is null)
            {
                throw new ArgumentException(TextDecorationCollectionConverter.FormatResource("Collection_NoNull", null!));
            }

            Add(decoration);
        }
    }
}
