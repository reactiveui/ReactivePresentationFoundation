// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves sources that depend on the tree for the binding of a setter of the style of a content element.</summary>
internal sealed partial class BindingValueObserver
{
    /// <summary>Gets the content element the binding is evaluated for, when the target is the proxy of a style setter of one.</summary>
    private FrameworkContentElement? ContentOwner => (_target as StyleBindingProxy)?.Owner;

    /// <summary>Finds the next element above one in the logical tree, through content elements as well as framework elements.</summary>
    /// <param name="element">The child whose parent is required.</param>
    /// <returns>The parent, or null.</returns>
    internal static DependencyObject? ContentRelativeParent(DependencyObject element) =>
        element is FrameworkContentElement { Parent: { } parent } ? parent : RelativeParent(element);

    /// <summary>Finds the specified occurrence among assignable ancestors of a content element.</summary>
    /// <param name="owner">The content element.</param>
    /// <param name="relative">The required type and matching occurrence.</param>
    /// <returns>The matching ancestor, or null.</returns>
    private static DependencyObject? FindContentAncestor(FrameworkContentElement owner, RelativeSource relative)
    {
        var remaining = relative.AncestorLevel;
        for (var ancestor = ContentRelativeParent(owner); ancestor is not null; ancestor = ContentRelativeParent(ancestor))
        {
            if (relative.AncestorType?.IsInstanceOfType(ancestor) != true)
            {
                continue;
            }

            remaining--;
            if (remaining == 0)
            {
                return ancestor;
            }
        }

        return null;
    }

    /// <summary>Resolves a source that does not depend on where the target is: an explicit one, or one found from a content element.</summary>
    /// <param name="source">The source, or null when there is none.</param>
    /// <returns>Whether the source is resolved.</returns>
    private bool TryResolveFixedSource(out object? source)
    {
        if (_binding.HasExplicitSource)
        {
            ClearNameSubscriptions();
            ClearRelativeSubscriptions();
            source = _binding.Source;
            return true;
        }

        return TryResolveContentSource(out source);
    }

    /// <summary>Resolves a source named or relative to the content element the binding is evaluated for.</summary>
    /// <param name="source">The source, or null when there is none.</param>
    /// <returns>Whether the target is the proxy of a content element and the binding names a source by element name, Self or FindAncestor.</returns>
    private bool TryResolveContentSource(out object? source)
    {
        source = null;
        if (ContentOwner is not { } owner)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(_binding.ElementName))
        {
            source = owner.FindName(_binding.ElementName);
            return true;
        }

        if (_binding.RelativeSource is not { } relative || relative.Mode is not (RelativeSourceMode.Self or RelativeSourceMode.FindAncestor))
        {
            return false;
        }

        source = relative.Mode == RelativeSourceMode.Self ? owner : FindContentAncestor(owner, relative);
        return true;
    }
}
