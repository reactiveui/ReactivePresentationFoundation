// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Documents;

#nullable disable annotations
/// <summary>An ordered collection of named document destinations.</summary>
[SuppressMessage("Design", "CA1058", Justification = "WPF requires CollectionBase inheritance and its observable non-generic IList behavior.")]
public sealed class LinkTargetCollection : CollectionBase
{
    /// <summary>Gets or sets the destination at the specified index.</summary>
    /// <param name="index">The zero-based position.</param>
    /// <returns>The destination at that position.</returns>
    public LinkTarget this[int index]
    {
        get => (LinkTarget)((IList)this)[index];
        set => ((IList)this)[index] = value;
    }

    /// <summary>Appends a destination.</summary>
    /// <param name="value">The destination to append.</param>
    /// <returns>The inserted destination's index.</returns>
    public int Add(LinkTarget value) => ((IList)this).Add(value);

    /// <summary>Removes the first matching destination.</summary>
    /// <param name="value">The destination to remove.</param>
    public void Remove(LinkTarget value) => ((IList)this).Remove(value);

    /// <summary>Tests whether the collection contains a destination.</summary>
    /// <param name="value">The destination to locate.</param>
    /// <returns>Whether the destination is present.</returns>
    public bool Contains(LinkTarget value) => ((IList)this).Contains(value);

    /// <summary>Copies destinations to an array.</summary>
    /// <param name="array">The destination array.</param>
    /// <param name="index">The starting array position.</param>
    public void CopyTo(LinkTarget[] array, int index) => ((ICollection)this).CopyTo(array, index);

    /// <summary>Finds the first matching destination.</summary>
    /// <param name="value">The destination to locate.</param>
    /// <returns>The index, or negative one when absent.</returns>
    public int IndexOf(LinkTarget value) => ((IList)this).IndexOf(value);

    /// <summary>Inserts a destination at a position.</summary>
    /// <param name="index">The zero-based insertion position.</param>
    /// <param name="value">The destination to insert.</param>
    public void Insert(int index, LinkTarget value) => ((IList)this).Insert(index, value);
}
#nullable restore annotations
