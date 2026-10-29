// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Provides a declared collection Add method distinct from the runtime method.</summary>
public class XamlGetObjectCompletionParityCollection : IEnumerable<XamlGetObjectCompletionParityLeaf>
{
    /// <summary>The items inserted through the declared method.</summary>
    private readonly List<XamlGetObjectCompletionParityLeaf> _items = [];

    /// <summary>Gets the count of items inserted through the declared method.</summary>
    public int Count => _items.Count;

    /// <summary>Inserts an item using the declared collection contract.</summary>
    /// <param name="item">The item to insert.</param>
    public void Add(XamlGetObjectCompletionParityLeaf item) => _items.Add(item);

    /// <inheritdoc/>
    public IEnumerator<XamlGetObjectCompletionParityLeaf> GetEnumerator() => _items.GetEnumerator();

    /// <inheritdoc/>
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
