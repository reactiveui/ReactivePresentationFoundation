// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media;

/// <summary>Queries the current physical visual tree without retaining traversal state.</summary>
public partial class Visual
{
    /// <summary>Determines whether this visual contains the supplied visual in its physical ancestry.</summary>
    /// <param name="descendant">The two-dimensional or three-dimensional visual to inspect.</param>
    /// <returns>Whether this visual is an ancestor of the supplied visual, including itself.</returns>
#nullable disable annotations
    public bool IsAncestorOf(DependencyObject descendant)
#nullable restore annotations
    {
        VerifyAncestryArgument(descendant, nameof(descendant));
        for (DependencyObject? node = descendant; node is not null; node = SceneTree.Parent(node))
        {
            if (ReferenceEquals(node, this))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether the supplied visual contains this visual in its physical ancestry.</summary>
    /// <param name="ancestor">The two-dimensional or three-dimensional visual to inspect.</param>
    /// <returns>Whether this visual descends from the supplied visual, including itself.</returns>
#nullable disable annotations
    public bool IsDescendantOf(DependencyObject ancestor)
#nullable restore annotations
    {
        VerifyAncestryArgument(ancestor, nameof(ancestor));
        for (DependencyObject? node = this; node is not null; node = SceneTree.Parent(node))
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the nearest physical visual shared with another visual.</summary>
    /// <param name="otherVisual">The two-dimensional or three-dimensional visual to inspect.</param>
    /// <returns>The nearest shared visual, or null when the trees are disconnected.</returns>
#nullable disable annotations
    public DependencyObject FindCommonVisualAncestor(DependencyObject otherVisual)
#nullable restore annotations
    {
        VerifyAncestryArgument(otherVisual, nameof(otherVisual));
        var difference = GetAncestryDepth(this) - GetAncestryDepth(otherVisual);
        var left = difference > 0 ? AdvanceAncestry(this, difference) : this;
        var right = difference < 0 ? AdvanceAncestry(otherVisual, -difference) : otherVisual;
        while (left is not null && right is not null)
        {
            if (ReferenceEquals(left, right))
            {
                return left;
            }

            left = SceneTree.Parent(left);
            right = SceneTree.Parent(right);
        }

        return null;
    }

    /// <summary>Counts a physical parent chain using constant auxiliary storage.</summary>
    /// <param name="visual">The admitted query endpoint.</param>
    /// <returns>The number of visuals up to and including the root.</returns>
    private static int GetAncestryDepth(DependencyObject visual)
    {
        var depth = 0;
        for (DependencyObject? node = visual; node is not null; node = SceneTree.Parent(node))
        {
            depth++;
        }

        return depth;
    }

    /// <summary>Aligns a deeper endpoint with another physical parent chain.</summary>
    /// <param name="visual">The deeper admitted endpoint.</param>
    /// <param name="distance">The number of parent links to follow.</param>
    /// <returns>The endpoint at the requested depth, or null for an exhausted chain.</returns>
    private static DependencyObject? AdvanceAncestry(DependencyObject visual, int distance)
    {
        DependencyObject? node = visual;
        while (distance > 0 && node is not null)
        {
            node = SceneTree.Parent(node);
            distance--;
        }

        return node;
    }

    /// <summary>Validates ownership and admitted visual types before reading any parent pointers.</summary>
    /// <param name="visual">The proposed query endpoint.</param>
    /// <param name="parameterName">The canonical argument name.</param>
    private void VerifyAncestryArgument(DependencyObject? visual, string parameterName)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(visual, parameterName);
        if (visual is not (Visual or Visual3D))
        {
            throw new ArgumentException("The object must be a two-dimensional or three-dimensional visual.", parameterName);
        }

        visual.VerifyAccess();
    }
}
