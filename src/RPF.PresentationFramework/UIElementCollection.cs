// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides u i element collection behavior.</summary>
public sealed class UIElementCollection : Collection<UIElement>
{
    /// <summary>Stores the attach.</summary>
    private readonly Action<UIElement, int> _attach;

    /// <summary>Stores the detach.</summary>
    private readonly Action<UIElement> _detach;

    /// <summary>Initializes a new instance of the <see cref="UIElementCollection"/> class.</summary>
    /// <param name = "attach">The attach value.</param>
    /// <param name = "detach">The detach value.</param>
    internal UIElementCollection(Action<UIElement, int> attach, Action<UIElement> detach)
    {
        _attach = attach;
        _detach = detach;
    }

    /// <summary>Gets a typed enumerator for allocation-free layout traversal.</summary>
    /// <returns>The list enumerator used by this collection.</returns>
    internal List<UIElement>.Enumerator GetLayoutEnumerator() => ((List<UIElement>)Items).GetEnumerator();

    /// <summary>Performs the insert item operation.</summary>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected override void InsertItem(int index, UIElement item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count);
        _attach(item, index);
        base.InsertItem(index, item);
    }

    /// <summary>Performs the remove item operation.</summary>
    /// <param name = "index">The index value.</param>
    protected override void RemoveItem(int index)
    {
        _detach(this[index]);
        base.RemoveItem(index);
    }

    /// <summary>Performs the set item operation.</summary>
    /// <param name = "index">The index value.</param>
    /// <param name = "item">The item value.</param>
    protected override void SetItem(int index, UIElement item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var previous = this[index];
        if (ReferenceEquals(previous, item))
        {
            return;
        }

        _attach(item, index);
        _detach(previous);
        base.SetItem(index, item);
    }

    /// <summary>Performs the clear items operation.</summary>
    protected override void ClearItems()
    {
        foreach (var child in this)
        {
            _detach(child);
        }

        base.ClearItems();
    }
}
