// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

#nullable disable annotations

/// <summary>Holds the list items of a list.</summary>
public sealed class ListItemCollection : TextElementCollection<ListItem>
{
    /// <summary>Initializes a new instance of the <see cref="ListItemCollection"/> class for a list.</summary>
    /// <param name="owner">The list that owns the collection.</param>
    internal ListItemCollection(List owner)
        : base(owner)
    {
    }

    /// <summary>Gets the first list item, or null when the collection is empty.</summary>
    public ListItem FirstListItem => Count > 0 ? this[0] : null;

    /// <summary>Gets the last list item, or null when the collection is empty.</summary>
    public ListItem LastListItem => Count > 0 ? this[Count - 1] : null;
}

#nullable restore annotations
