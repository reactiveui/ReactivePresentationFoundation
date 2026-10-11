// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Documents;

/// <summary>Provides the retained visual wrapper used by an embedded document element.</summary>
internal sealed class UIElementIsland : ContainerVisual
{
    /// <summary>Initializes a new instance of the <see cref="UIElementIsland"/> class.</summary>
    /// <param name="owner">The logical inline owner.</param>
    internal UIElementIsland(InlineUIContainer owner)
    {
        Owner = owner;
        IsLayoutIslandRoot = true;
    }

    /// <summary>Gets the inline that owns the embedded element logically.</summary>
    internal InlineUIContainer Owner { get; }

    /// <summary>Gets the visual root retained inside this island.</summary>
    internal UIElement? Root { get; private set; }

    /// <summary>Validates and reserves the root's retained membership before any owner fields change.</summary>
    /// <param name="child">The proposed new embedded root.</param>
    internal void PrepareRootAttachment(UIElement child) => Children.PrepareChildAttachment(child, Root is null ? 0 : 1);

    /// <summary>Commits physical replacement without invoking application callbacks.</summary>
    /// <param name="child">The prepared new root, or null.</param>
    /// <returns>The deferred notifications for both physical transitions.</returns>
    internal (VisualParentChange? Removed, VisualParentChange? Added) CommitRootReplacement(UIElement? child)
    {
        var previous = Root;
        var removed = previous is null ? null : Children.CommitChildDetachment(previous);
        Root = child;
        VisualParentChange? added = child is null ? null : Children.CommitPreparedChildAttachment(child, 0);
        return (removed, added);
    }
}
