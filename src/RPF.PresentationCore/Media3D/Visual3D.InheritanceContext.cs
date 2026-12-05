// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media3D/Visual3D.cs.
namespace System.Windows.Media.Media3D;

/// <content>Gives a three-dimensional visual the inheritance context of its parent, so bindings on it and on its model resources resolve.</content>
public abstract partial class Visual3D
{
    /// <summary>Stores the context that differs from the parent, when <see cref="_hasContextOverride"/> is set.</summary>
    private DependencyObject? _contextOverride;

    /// <summary>Stores whether the context is held separately instead of being the parent.</summary>
    private bool _hasContextOverride;

    /// <inheritdoc/>
    internal override DependencyObject? InheritanceContext => _hasContextOverride ? _contextOverride : Parent3D;

    /// <inheritdoc/>
    internal override void AddInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        base.AddInheritanceContext(context, property);
        AddOrRemoveInheritanceContext(context);
    }

    /// <inheritdoc/>
    internal override void RemoveInheritanceContext(DependencyObject context, DependencyProperty? property)
    {
        base.RemoveInheritanceContext(context, property);
        AddOrRemoveInheritanceContext(null);
    }

    /// <inheritdoc/>
    internal override void OnInheritanceContextChangedCore(EventArgs args)
    {
        base.OnInheritanceContextChangedCore(args);
        for (var index = 0; index < Visual3DChildrenCount; index++)
        {
            var child = GetVisual3DChild(index);
            if (ReferenceEquals(child.InheritanceContext, this))
            {
                child.OnInheritanceContextChanged(args);
            }
        }
    }

    /// <summary>Finds the object that offers its inheritance context to the children of a parent node.</summary>
    /// <param name="node">The parent node, or null.</param>
    /// <returns>The viewport element for a viewport visual, the node itself otherwise, or null.</returns>
    private static DependencyObject? GetContextProvider(DependencyObject? node) =>
        node is Viewport3DVisual viewport ? viewport.InheritanceContextForChildren : node;

    /// <summary>Takes a new context, or falls back to the parent, and notifies the dependants when the context changed.</summary>
    /// <param name="newContext">The new context, or null when the context is removed.</param>
    private void AddOrRemoveInheritanceContext(DependencyObject? newContext)
    {
        // A parent that is the context already shows through InheritanceContext, but the dependants still have to be told.
        var changed = !ReferenceEquals(InheritanceContext, newContext) || (!_hasContextOverride && ReferenceEquals(newContext, Parent3D));
        if (!changed)
        {
            return;
        }

        _hasContextOverride = !ReferenceEquals(newContext, Parent3D);
        _contextOverride = _hasContextOverride ? newContext : null;
        OnInheritanceContextChanged(EventArgs.Empty);
    }
}
