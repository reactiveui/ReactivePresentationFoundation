// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Finds the first framework resource and data-context mentor through an inheritance-context chain.</summary>
internal static class FrameworkMentorResolver
{
    /// <summary>Finds the target itself or its first framework inheritance-context mentor.</summary>
    /// <param name="target">The dependency object whose context chain is searched.</param>
    /// <returns>The first framework element or content element, or null.</returns>
    internal static DependencyObject? Find(DependencyObject target)
    {
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        for (DependencyObject? current = target; current is not null && visited.Add(current); current = current.InheritanceContext)
        {
            if (current is FrameworkElement or FrameworkContentElement)
            {
                return current;
            }
        }

        return null;
    }
}
