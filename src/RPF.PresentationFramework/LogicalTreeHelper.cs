// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows;

/// <summary>Traverses the logical ownership supplied by framework elements.</summary>
public static class LogicalTreeHelper
{
    /// <summary>Brings the element or content element into view.</summary>
    /// <param name="current">The element or content element to bring into view.</param>
    public static void BringIntoView(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);
        if (current is FrameworkElement element)
        {
            element.BringIntoView();
        }
        else if (current is FrameworkContentElement content)
        {
            content.BringIntoView();
        }
        else
        {
            throw new ArgumentException("The node must be a FrameworkElement or FrameworkContentElement.", nameof(current));
        }
    }

    /// <summary>Finds the first named node in root-first, depth-first logical order.</summary>
    /// <param name="logicalTreeNode">The starting node.</param>
    /// <param name="elementName">The name to match.</param>
    /// <returns>The matching node, or null.</returns>
#nullable disable annotations
    public static DependencyObject FindLogicalNode(DependencyObject logicalTreeNode, string elementName)
    {
        ArgumentNullException.ThrowIfNull(logicalTreeNode);
        ArgumentException.ThrowIfNullOrEmpty(elementName);
        var name = logicalTreeNode switch
        {
            IFrameworkInputElement input => input.Name,
            _ => null,
        };
        if (name == elementName)
        {
            return logicalTreeNode;
        }

        var children = logicalTreeNode switch
        {
            FrameworkElement element => element.LogicalChildren,
            FrameworkContentElement content => content.LogicalChildren,
            _ => null,
        };
        if (children is null)
        {
            return null;
        }

        children.Reset();
        while (children.MoveNext())
        {
            if (children.Current is DependencyObject child && FindLogicalNode(child, elementName) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Gets the logical owner of a framework element or content element.</summary>
    /// <param name="current">The node.</param>
    /// <returns>The logical owner, or null.</returns>
    public static DependencyObject GetParent(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return current switch
        {
            FrameworkElement element => element.Parent,
            FrameworkContentElement content => content.Parent,
            _ => null,
        };
    }

    /// <summary>Gets the logical children, including ordinary data objects.</summary>
    /// <param name="current">The node.</param>
    /// <returns>An enumerable retaining the provider's current enumerator.</returns>
    public static IEnumerable GetChildren(DependencyObject current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return current switch
        {
            FrameworkElement element => GetChildren(element),
            FrameworkContentElement content => GetChildren(content),
            _ => EnumeratorEnumerable.Empty,
        };
    }

    /// <summary>Gets the element's logical children.</summary>
    /// <param name="current">The element.</param>
    /// <returns>An enumerable retaining the provider's current enumerator.</returns>
    public static IEnumerable GetChildren(FrameworkElement current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return new EnumeratorEnumerable(current.LogicalChildren);
    }

    /// <summary>Gets the content element's logical children.</summary>
    /// <param name="current">The content element.</param>
    /// <returns>An enumerable retaining the provider's current enumerator.</returns>
    public static IEnumerable GetChildren(FrameworkContentElement current)
    {
        ArgumentNullException.ThrowIfNull(current);
        return new EnumeratorEnumerable(current.LogicalChildren);
    }
#nullable restore annotations

    /// <summary>Adapts one captured enumerator without resetting or disposing it.</summary>
    private sealed class EnumeratorEnumerable : IEnumerable
    {
        /// <summary>Shares the enumerable for nodes without a framework child provider.</summary>
        internal static readonly EnumeratorEnumerable Empty = new(null);

        /// <summary>Retains the exact provider enumerator.</summary>
        private readonly IEnumerator _enumerator;

        /// <summary>Initializes a new instance of the <see cref="EnumeratorEnumerable"/> class.</summary>
        /// <param name="enumerator">The supplied logical cursor.</param>
        internal EnumeratorEnumerable(IEnumerator? enumerator) => _enumerator = enumerator ?? Array.Empty<object>().GetEnumerator();

        /// <inheritdoc/>
        IEnumerator IEnumerable.GetEnumerator() => _enumerator;
    }
}
