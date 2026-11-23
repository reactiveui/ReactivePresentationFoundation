// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Helper.cs.
namespace System.Windows;

/// <summary>Finds the first framework resource and data-context mentor through an inheritance-context chain.</summary>
internal static class FrameworkMentorResolver
{
    /// <summary>Bounds a walk over a corrupted, cyclic inheritance-context chain.</summary>
    private const int MaxChainLength = 4096;

    /// <summary>Finds the target itself or its first framework inheritance-context mentor.</summary>
    /// <param name="target">The dependency object whose context chain is searched.</param>
    /// <returns>The first framework element or content element, or null.</returns>
    internal static DependencyObject? Find(DependencyObject? target)
    {
        var current = target;
        for (var steps = 0; current is not null && steps < MaxChainLength; steps++)
        {
            if (current is FrameworkElement or FrameworkContentElement)
            {
                return current;
            }

            current = current.InheritanceContext;
        }

        return null;
    }

    /// <summary>Finds the framework element that holds the names and the logical tree a mentor looks through.</summary>
    /// <param name="mentor">The mentor, or null.</param>
    /// <returns>The mentor itself, the nearest framework element above a framework content element, or null.</returns>
    internal static FrameworkElement? FindLookupRoot(DependencyObject? mentor)
    {
        var current = mentor;
        for (var steps = 0; current is not null && steps < MaxChainLength; steps++)
        {
            if (current is FrameworkElement element)
            {
                return element;
            }

            current = current is FrameworkContentElement content ? content.Parent ?? Find(content.InheritanceContext) : null;
        }

        return null;
    }
}
