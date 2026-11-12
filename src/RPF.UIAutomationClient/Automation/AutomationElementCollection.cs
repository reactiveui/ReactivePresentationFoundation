// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the automation element collection.</summary>
[SuppressMessage("Design", "CA1024", Justification = "WPF declares these members as methods.")]
public class AutomationElementCollection : ICollection
{
    /// <summary>Gets the count.</summary>
    public int Count { get; }

    /// <summary>Gets a value indicating whether is synchronized applies.</summary>
    public virtual bool IsSynchronized { get; }

    /// <summary>Gets the sync root.</summary>
    public virtual object SyncRoot { get; } = new();

    /// <summary>Gets the item.</summary>
    /// <param name="index">The index.</param>
    public AutomationElement this[int index]
    {
        get => throw new NotSupportedException("AutomationElementCollection.Item is not implemented by RPF yet.");
    }

    /// <summary>Performs the copy to operation.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index.</param>
    public virtual void CopyTo(Array array, int index) => throw new NotSupportedException("AutomationElementCollection.CopyTo is not implemented by RPF yet.");

    /// <summary>Performs the copy to operation.</summary>
    /// <param name="array">The array.</param>
    /// <param name="index">The index.</param>
    public void CopyTo(AutomationElement[] array, int index) => throw new NotSupportedException("AutomationElementCollection.CopyTo is not implemented by RPF yet.");

    /// <summary>Gets the enumerator.</summary>
    /// <returns>The i enumerator.</returns>
    public IEnumerator GetEnumerator() => throw new NotSupportedException("AutomationElementCollection.GetEnumerator is not implemented by RPF yet.");
}
