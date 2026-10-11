// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows.Input;

/// <summary>Takes the three-dimensional input elements of a viewport as stops of the navigation, as WPF does for <see cref="UIElement3D"/>.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Gets the node above a visual or three-dimensional visual in the navigation tree: its parent, or the surface that hosts it.</summary>
    /// <param name="node">The visual or three-dimensional visual.</param>
    /// <returns>The parent, or null at the top of the tree.</returns>
    internal static DependencyObject? GetNavigationParent(DependencyObject node) => node switch
    {
        Visual { ParentVisual: { } parent } => parent,
        Visual { Host3D: { } host } => host,
        Visual3D visual3D => visual3D.Parent3D,
        _ => null,
    };

    /// <summary>Gets the node that shows an input element in the tree the navigation walks: the visual or three-dimensional visual itself, or the host of a content element.</summary>
    /// <param name="source">The element, or null.</param>
    /// <returns>The node, or null when the element is not shown.</returns>
    internal static DependencyObject? GetNavigationNode(DependencyObject? source) => source switch
    {
        Visual or Visual3D => source,
        IInputElement input => GetHostVisual(input),
        _ => null,
    };

    /// <summary>Finds the top of the tree the navigation walks that contains a node.</summary>
    /// <param name="start">The node.</param>
    /// <returns>The top node.</returns>
    internal static DependencyObject RootNode(DependencyObject start)
    {
        var current = start;
        while (GetNavigationParent(current) is { } parent)
        {
            current = parent;
        }

        return current;
    }

    /// <summary>Gets the bounds of a three-dimensional element: the projection of the bounds of its own model into the coordinates of the root of the visual tree.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The bounds, or the empty rectangle when the element has no model or its viewport cannot project.</returns>
    private static Rect GetSceneRectangle(UIElement3D element)
    {
        if (element.Model is not { } model || SceneTree.Viewport(element) is not { Camera: not null } viewport || !Viewport3DVisual.HasDrawableArea(viewport.Viewport))
        {
            return Rect.Empty;
        }

        var bounds = model.Bounds;
        if (bounds.IsEmpty)
        {
            return Rect.Empty;
        }

        Visual top = viewport;
        while (top.ParentVisual is { } parent)
        {
            top = parent;
        }

        return element.TransformToAncestor(top)?.TransformBounds(bounds) ?? Rect.Empty;
    }

    /// <summary>Gets the stop that a node is, when it is one.</summary>
    /// <param name="node">The visual or three-dimensional visual.</param>
    /// <returns>The element, or null when the node is not an enabled tab stop that can take focus.</returns>
    private static IInputElement? GetCandidate(DependencyObject node) => node switch
    {
        UIElement element when IsCandidate(element) => element,
        UIElement3D element when IsCandidate(element) => element,
        _ => null,
    };

    /// <summary>Checks whether a three-dimensional element is an eligible navigation stop.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether the element is eligible.</returns>
    private static bool IsCandidate(UIElement3D element) => GetIsTabStop(element) && Keyboard.CanFocus(element);

    /// <summary>Tells whether the tab order walk skips a node and everything below it: an element that is collapsed, hidden or disabled.</summary>
    /// <param name="node">The visual or three-dimensional visual.</param>
    /// <returns>Whether the node is skipped.</returns>
    private static bool IsExcludedFromNavigation(DependencyObject node) => node switch
    {
        UIElement element => element.Visibility != Visibility.Visible || !element.IsEnabled,
        UIElement3D element => element.Visibility != Visibility.Visible || !element.IsEnabled,
        _ => false,
    };

    /// <summary>Collects the three-dimensional nodes below a node in display order, with the visual that a surface hosts.</summary>
    /// <param name="node">The visual or three-dimensional visual.</param>
    /// <param name="result">The collected order.</param>
    private static void CollectSceneOrder(DependencyObject node, List<DependencyObject> result)
    {
        if (node is Viewport3DVisual viewport)
        {
            for (var index = 0; index < viewport.Children.Count; index++)
            {
                CollectVisualOrder(viewport.Children[index], result);
            }

            return;
        }

        if (node is not Visual3D visual3D)
        {
            return;
        }

        if (visual3D is Viewport2DVisual3D { Visual: { } hosted })
        {
            CollectVisualOrder(hosted, result);
        }

        for (var index = 0; index < visual3D.ChildCount; index++)
        {
            CollectVisualOrder(visual3D.ChildAt(index), result);
        }
    }

    /// <summary>Collects the entries of the three-dimensional nodes below a node for the tab order: the elements of a viewport, the elements below them and the visual that a surface hosts.</summary>
    /// <param name="parent">The visual or three-dimensional visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <param name="entries">The collected entries.</param>
    /// <param name="order">The next stable visual order.</param>
    private static void CollectLogicalSceneChildren(
        DependencyObject parent,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        List<NavigationEntry> entries,
        ref int order)
    {
        if (parent is Viewport3DVisual viewport)
        {
            for (var index = 0; index < viewport.Children.Count; index++)
            {
                CollectLogicalChild(viewport.Children[index], property, current, backwards, entries, ref order);
            }

            return;
        }

        if (parent is not Visual3D visual3D)
        {
            return;
        }

        if (visual3D is Viewport2DVisual3D { Visual: { } hosted })
        {
            CollectLogicalChild(hosted, property, current, backwards, entries, ref order);
        }

        for (var index = 0; index < visual3D.ChildCount; index++)
        {
            CollectLogicalChild(visual3D.ChildAt(index), property, current, backwards, entries, ref order);
        }
    }

    /// <summary>Collects the nodes below a node for the directional walk: the elements of a viewport and the visual that a surface hosts.</summary>
    /// <param name="parent">The visual or three-dimensional visual.</param>
    /// <param name="property">The navigation-mode property that defines the groups.</param>
    /// <param name="result">The collected elements.</param>
    private static void CollectNavigationSceneChildren(DependencyObject parent, DependencyProperty property, List<DependencyObject> result)
    {
        if (parent is Viewport3DVisual viewport)
        {
            for (var index = 0; index < viewport.Children.Count; index++)
            {
                CollectNavigationChild(viewport.Children[index], property, result);
            }

            return;
        }

        if (parent is not Visual3D visual3D)
        {
            return;
        }

        if (visual3D is Viewport2DVisual3D { Visual: { } hosted })
        {
            CollectNavigationChild(hosted, property, result);
        }

        for (var index = 0; index < visual3D.ChildCount; index++)
        {
            CollectNavigationChild(visual3D.ChildAt(index), property, result);
        }
    }
}
