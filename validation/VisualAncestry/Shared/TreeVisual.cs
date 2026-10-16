// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace VisualDeclaredFixture;

/// <summary>Provides ordinary custom WPF visual child storage and declared child hooks.</summary>
public sealed class TreeVisual : Visual
{
    /// <summary>Stores the declared children.</summary>
    private readonly List<Visual> _children = [];

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _children.Count;

    /// <summary>Appends a fresh visual child using the canonical ownership API.</summary>
    /// <param name="child">The unparented child.</param>
    public void Append(Visual child)
    {
        _children.Add(child);
        AddVisualChild(child: child);
    }

    /// <summary>Removes an existing visual child using the canonical ownership API.</summary>
    /// <param name="child">The owned child.</param>
    public void Remove(Visual child)
    {
        RemoveVisualChild(child: child);
        _ = _children.Remove(child);
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index) => _children[index];
}
