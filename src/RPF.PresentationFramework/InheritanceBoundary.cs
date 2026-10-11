// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Applies framework inheritance boundaries without changing structural ownership.</summary>
internal static class InheritanceBoundary
{
    /// <summary>Gets the lookup behavior of a framework scope.</summary>
    /// <param name="owner">The scope to inspect.</param>
    /// <returns>The scope behavior, or the default for other objects.</returns>
    internal static InheritanceBehavior GetBehavior(DependencyObject owner) =>
        owner is FrameworkElement element ? element.InheritanceBehavior : InheritanceBehavior.Default;

    /// <summary>Captures the boundaries on one structural parent edge.</summary>
    /// <param name="owner">The inheriting object.</param>
    /// <param name="parent">Its actual parent.</param>
    /// <returns>The boundaries on that edge.</returns>
    internal static InheritanceBoundaryFlags Capture(DependencyObject owner, DependencyObject parent)
    {
        var flags = InheritanceBoundaryFlags.None;
        if (SkipNext(GetBehavior(owner)))
        {
            flags |= InheritanceBoundaryFlags.SkipNext;
        }

        if (SkipNow(GetBehavior(parent)))
        {
            flags |= InheritanceBoundaryFlags.SkipNow;
        }

        return flags;
    }

    /// <summary>Determines whether property metadata overrides captured edge boundaries.</summary>
    /// <param name="owner">The inheriting object.</param>
    /// <param name="parentType">The original parent's runtime type.</param>
    /// <param name="property">The inherited property.</param>
    /// <param name="flags">The captured edge boundaries.</param>
    /// <returns>Whether inheritance can cross the captured edge.</returns>
    internal static bool Allows(DependencyObject owner, Type parentType, DependencyProperty property, InheritanceBoundaryFlags flags) =>
        ((flags & InheritanceBoundaryFlags.SkipNext) == 0 || property.GetMetadata(owner.GetType()) is FrameworkPropertyMetadata { OverridesInheritanceBehavior: true }) &&
        ((flags & InheritanceBoundaryFlags.SkipNow) == 0 || property.GetMetadata(parentType) is FrameworkPropertyMetadata { OverridesInheritanceBehavior: true });

    /// <summary>Determines whether a boundary excludes its own scope.</summary>
    /// <param name="behavior">The lookup behavior.</param>
    /// <returns>Whether lookup stops before the scope.</returns>
    internal static bool SkipNow(InheritanceBehavior behavior) => behavior is InheritanceBehavior.SkipToAppNow or InheritanceBehavior.SkipToThemeNow or InheritanceBehavior.SkipAllNow;

    /// <summary>Determines whether a boundary excludes scopes above itself.</summary>
    /// <param name="behavior">The lookup behavior.</param>
    /// <returns>Whether lookup stops after the scope.</returns>
    internal static bool SkipNext(InheritanceBehavior behavior) => behavior is InheritanceBehavior.SkipToAppNext or InheritanceBehavior.SkipToThemeNext or InheritanceBehavior.SkipAllNext;

    /// <summary>Advances resource lookup across the current scope's inheritance boundary.</summary>
    /// <param name="owner">The scope already searched.</param>
    /// <param name="boundary">The behavior that terminated the walk, or Default.</param>
    /// <returns>The next searchable scope, or null at a boundary.</returns>
    internal static DependencyObject? GetNextResourceScope(DependencyObject owner, out InheritanceBehavior boundary)
    {
        boundary = InheritanceBoundary.GetBehavior(owner);
        if (boundary is InheritanceBehavior.SkipToAppNext or InheritanceBehavior.SkipToThemeNext or InheritanceBehavior.SkipAllNext)
        {
            return null;
        }

        var parent = FrameworkElement.GetResourceParent(owner);
        boundary = parent is null ? InheritanceBehavior.Default : InheritanceBoundary.GetBehavior(parent);
        if (boundary is InheritanceBehavior.SkipToAppNow or InheritanceBehavior.SkipToThemeNow or InheritanceBehavior.SkipAllNow)
        {
            return null;
        }

        boundary = InheritanceBehavior.Default;
        return parent;
    }

    /// <summary>Determines whether a terminated resource walk admits application resources.</summary>
    /// <param name="boundary">The terminating boundary behavior.</param>
    /// <returns>Whether application dictionaries participate.</returns>
    internal static bool IncludesApplicationResources(InheritanceBehavior boundary) =>
        boundary is InheritanceBehavior.Default or InheritanceBehavior.SkipToAppNow or InheritanceBehavior.SkipToAppNext;
}
