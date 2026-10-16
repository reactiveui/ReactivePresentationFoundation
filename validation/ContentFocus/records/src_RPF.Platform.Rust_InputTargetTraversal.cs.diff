// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Resolves a nonvisual input target to its associated visual tree.</summary>
internal static class InputTargetTraversal
{
    /// <summary>Finds the first visual input element reached through public content-parent associations.</summary>
    /// <param name="target">The input target.</param>
    /// <param name="requireEnabled">Whether disabled content ancestors stop the search.</param>
    /// <returns>The associated visual input element, or null for an unsupported, unassociated or cyclic content chain.</returns>
    internal static Visual? GetContainingVisual(IInputElement? target, bool requireEnabled = false)
    {
        DependencyObject? current = target as DependencyObject;
        HashSet<DependencyObject>? visited = null;
        while (current is not null)
        {
            current.VerifyAccess();
            if (current is UIElement visual)
            {
                return visual;
            }

            if (current is not ContentElement content || (requireEnabled && !content.IsEnabled))
            {
                return null;
            }

            visited ??= [with(comparer: ReferenceEqualityComparer.Instance)];
            if (!visited.Add(content))
            {
                return null;
            }

            current = ContentOperations.GetParent(content);
        }

        return null;
    }
}
