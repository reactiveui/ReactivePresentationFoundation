// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Provides effective visual-tree visibility.</summary>
public partial class UIElement
{
    /// <summary>Identifies the read-only effective visibility state.</summary>
#nullable disable annotations
    public static readonly DependencyProperty IsVisibleProperty;
#nullable restore annotations

    /// <summary>Authorizes publication of the effective visibility state.</summary>
    internal static readonly DependencyPropertyKey IsVisiblePropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsVisible),
        typeof(bool),
        typeof(UIElement),
        new(false, static (owner, args) => ((UIElement)owner).OnIsVisibleChanged(args)));

    /// <summary>Stores effective visibility separately from the requested visibility.</summary>
    private bool _isVisibleCache;

    /// <summary>Occurs when the effective visibility changes.</summary>
    [SuppressMessage("Design", "RCS1159:Use EventHandler<T>", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304:Use standard event handler", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsVisibleChanged;
#nullable restore annotations

    /// <summary>Gets whether this element is visible in a connected presentation tree.</summary>
    public bool IsVisible => _isVisibleCache;

    /// <summary>Reconciles an element or walks through a transparent visual subtree.</summary>
    /// <param name="visual">The root of the changed visual subtree.</param>
    internal static void UpdateIsVisibleSubtree(Media.Visual visual)
    {
        if (visual is UIElement element)
        {
            element.UpdateIsVisibleCache();
            return;
        }

        UpdateIsVisibleChildren(visual);
    }

    /// <summary>Reconciles children that still belong to this exact captured visual transition.</summary>
    /// <param name="visual">The visual whose immediate children are traversed.</param>
    internal static void UpdateIsVisibleChildren(Media.Visual visual)
    {
        var count = visual.DeclaredVisualChildrenCount;
        if (count == 0)
        {
            return;
        }

        if (count == 1)
        {
            var child = visual.DeclaredVisualChild(0);
            var version = child.ParentChangeVersion;
            if (child.ParentChangeVersion == version && ReferenceEquals(child.VisualParent, visual))
            {
                UpdateIsVisibleSubtree(child);
            }

            return;
        }

        var children = new (Media.Visual Child, ulong Version)[count];
        for (var index = 0; index < count; index++)
        {
            var child = visual.DeclaredVisualChild(index);
            children[index] = (child, child.ParentChangeVersion);
        }

        foreach (var (child, version) in children)
        {
            if (child.ParentChangeVersion == version && ReferenceEquals(child.VisualParent, visual))
            {
                UpdateIsVisibleSubtree(child);
            }
        }
    }

    /// <summary>Reconciles effective visibility after a local, parent, or presentation change.</summary>
    internal void UpdateIsVisibleCache()
    {
        var visible = _visibilityCache == Visibility.Visible && IsVisibleAllowedByParent();
        if (_isVisibleCache == visible)
        {
            return;
        }

        _isVisibleCache = visible;
        SetValue(IsVisiblePropertyKey, visible);
    }

    /// <summary>Determines whether a containing element or presentation source permits visibility.</summary>
    /// <returns>Whether the ancestor constraint permits visibility.</returns>
    private bool IsVisibleAllowedByParent()
    {
        for (var parent = VisualParent; parent is not null; parent = parent.VisualParent)
        {
            if (parent is UIElement element)
            {
                return element.IsVisible;
            }
        }

        return IsPresentationRoot;
    }

    /// <summary>Notifies observers before invalidating effective visibility on descendants.</summary>
    /// <param name="args">The committed dependency-property change.</param>
    private void OnIsVisibleChanged(DependencyPropertyChangedEventArgs args)
    {
        IsVisibleChanged?.Invoke(this, args);
        UpdateIsVisibleChildren(this);
    }
}
