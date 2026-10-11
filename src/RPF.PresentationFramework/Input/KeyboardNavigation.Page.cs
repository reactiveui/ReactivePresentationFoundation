// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace System.Windows.Input;

/// <summary>Finds the element that a page move reaches: the one at the edge of the viewport.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Tells where an element lies in relation to a viewport along the axis of a direction.</summary>
    /// <param name="viewport">The element whose bounds are the viewport.</param>
    /// <param name="element">The element.</param>
    /// <param name="axis">The direction that gives the axis.</param>
    /// <param name="elementRect">Receives the bounds of the element in the coordinates of the viewport.</param>
    /// <returns>The position of the element.</returns>
    internal static ElementViewportPosition GetElementViewportPosition(FrameworkElement? viewport, UIElement? element, FocusNavigationDirection axis, out Rect elementRect)
    {
        elementRect = Rect.Empty;
        if (viewport is null || element is null || !viewport.IsAncestorOf(element))
        {
            return ElementViewportPosition.None;
        }

        var viewportBounds = new Rect(default, viewport.RenderSize);
        elementRect = element.TransformToAncestor(viewport).TransformBounds(new(default, element.RenderSize));
        return Classify(viewportBounds, elementRect, axis);
    }

    /// <summary>Predicts the element at the edge of a viewport in a direction, which is where a page move of an items control puts focus.</summary>
    /// <param name="sourceElement">The element the move starts from.</param>
    /// <param name="direction">The direction of the page move.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <param name="viewportBoundsElement">The element whose bounds are the viewport.</param>
    /// <param name="container">The container that is searched, or null for the group of the source.</param>
    /// <returns>The element, or null.</returns>
    internal DependencyObject? PredictFocusedElementAtViewportEdge(
        DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        FrameworkElement viewportBoundsElement,
        DependencyObject? container)
    {
        _searched.Clear();
        try
        {
            return PredictAtViewportEdge(sourceElement, direction, treeViewNavigation, viewportBoundsElement, container);
        }
        finally
        {
            _searched.Clear();
        }
    }

    /// <summary>Classifies the bounds of an element against the bounds of a viewport along an axis.</summary>
    /// <param name="viewportBounds">The bounds of the viewport.</param>
    /// <param name="elementRect">The bounds of the element in the coordinates of the viewport.</param>
    /// <param name="axis">The direction that gives the axis.</param>
    /// <returns>The position of the element.</returns>
    private static ElementViewportPosition Classify(Rect viewportBounds, Rect elementRect, FocusNavigationDirection axis)
    {
        var northSouth = axis is FocusNavigationDirection.Up or FocusNavigationDirection.Down;
        var eastWest = axis is FocusNavigationDirection.Left or FocusNavigationDirection.Right;
        if (IsContainedAlong(viewportBounds, elementRect, northSouth, eastWest))
        {
            return ElementViewportPosition.CompletelyInViewport;
        }

        if (IntersectsViewport(viewportBounds, elementRect))
        {
            return ElementViewportPosition.PartiallyInViewport;
        }

        if ((northSouth && ScrollDoubleUtil.LessThanOrClose(elementRect.Bottom, viewportBounds.Top)) || (eastWest && ScrollDoubleUtil.LessThanOrClose(elementRect.Right, viewportBounds.Left)))
        {
            return ElementViewportPosition.BeforeViewport;
        }

        return IsAfterAlong(viewportBounds, elementRect, northSouth, eastWest) ? ElementViewportPosition.AfterViewport : ElementViewportPosition.None;
    }

    /// <summary>Tells whether an element is inside the viewport along the axis.</summary>
    /// <param name="viewportBounds">The bounds of the viewport.</param>
    /// <param name="elementRect">The bounds of the element.</param>
    /// <param name="northSouth">Whether the axis is vertical.</param>
    /// <param name="eastWest">Whether the axis is horizontal.</param>
    /// <returns>Whether the element is contained along the axis.</returns>
    private static bool IsContainedAlong(Rect viewportBounds, Rect elementRect, bool northSouth, bool eastWest) =>
        (northSouth && ScrollDoubleUtil.LessThanOrClose(viewportBounds.Top, elementRect.Top) && ScrollDoubleUtil.LessThanOrClose(elementRect.Bottom, viewportBounds.Bottom)) ||
        (eastWest && ScrollDoubleUtil.LessThanOrClose(viewportBounds.Left, elementRect.Left) && ScrollDoubleUtil.LessThanOrClose(elementRect.Right, viewportBounds.Right));

    /// <summary>Tells whether an element is after the viewport along the axis.</summary>
    /// <param name="viewportBounds">The bounds of the viewport.</param>
    /// <param name="elementRect">The bounds of the element.</param>
    /// <param name="northSouth">Whether the axis is vertical.</param>
    /// <param name="eastWest">Whether the axis is horizontal.</param>
    /// <returns>Whether the element starts at or after the end of the viewport.</returns>
    private static bool IsAfterAlong(Rect viewportBounds, Rect elementRect, bool northSouth, bool eastWest) =>
        (northSouth && ScrollDoubleUtil.LessThanOrClose(viewportBounds.Bottom, elementRect.Top)) || (eastWest && ScrollDoubleUtil.LessThanOrClose(viewportBounds.Right, elementRect.Left));

    /// <summary>Tells whether an element overlaps the viewport by more than an edge.</summary>
    /// <param name="viewportRect">The bounds of the viewport.</param>
    /// <param name="elementRect">The bounds of the element in the coordinates of the viewport.</param>
    /// <returns>Whether the interiors of the two rectangles overlap.</returns>
    private static bool IntersectsViewport(Rect viewportRect, Rect elementRect) =>
        !viewportRect.IsEmpty && !elementRect.IsEmpty &&
        ScrollDoubleUtil.GreaterThan(elementRect.Right, viewportRect.Left) && ScrollDoubleUtil.LessThan(elementRect.Left, viewportRect.Right) &&
        ScrollDoubleUtil.GreaterThan(elementRect.Bottom, viewportRect.Top) && ScrollDoubleUtil.LessThan(elementRect.Top, viewportRect.Bottom);

    /// <summary>Gets how close two ranges are along an axis, which is the length they share when one does not contain the other.</summary>
    /// <param name="rangeStart1">The start of the first range.</param>
    /// <param name="rangeEnd1">The end of the first range.</param>
    /// <param name="rangeStart2">The start of the second range.</param>
    /// <param name="rangeEnd2">The end of the second range.</param>
    /// <returns>The score; the higher the closer.</returns>
    private static double ComputeRangeScore(double rangeStart1, double rangeEnd1, double rangeStart2, double rangeEnd2)
    {
        if (ScrollDoubleUtil.GreaterThan(rangeStart1, rangeStart2))
        {
            (rangeStart1, rangeStart2) = (rangeStart2, rangeStart1);
            (rangeEnd1, rangeEnd2) = (rangeEnd2, rangeEnd1);
        }

        return ScrollDoubleUtil.LessThan(rangeEnd1, rangeEnd2) ? rangeEnd1 - rangeStart2 : rangeEnd2 - rangeStart2;
    }

    /// <summary>Gets the score that ranks the candidates of a page move: the edge of the candidate that is nearest to the edge of the viewport.</summary>
    /// <param name="rect">The bounds of the candidate.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The score; the higher the nearer to the edge.</returns>
    private static double GetEdgeScore(Rect rect, FocusNavigationDirection direction) => direction switch
    {
        FocusNavigationDirection.Up => -rect.Top,
        FocusNavigationDirection.Down => rect.Bottom,
        FocusNavigationDirection.Left => -rect.Left,
        FocusNavigationDirection.Right => rect.Right,
        _ => double.NegativeInfinity,
    };

    /// <summary>Gets the score of a candidate for the range of the source along the axis across the direction.</summary>
    /// <param name="sourceRect">The bounds of the source.</param>
    /// <param name="rect">The bounds of the candidate.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The score; the higher the closer.</returns>
    private static double GetRangeScore(Rect sourceRect, Rect rect, FocusNavigationDirection direction) => direction switch
    {
        FocusNavigationDirection.Up or FocusNavigationDirection.Down => ComputeRangeScore(sourceRect.Left, sourceRect.Right, rect.Left, rect.Right),
        FocusNavigationDirection.Left or FocusNavigationDirection.Right => ComputeRangeScore(sourceRect.Top, sourceRect.Bottom, rect.Top, rect.Bottom),
        _ => double.NegativeInfinity,
    };

    /// <summary>Gets the bounds of the source of a page move in the viewport, or the empty bounds at the origin when it is not in the viewport.</summary>
    /// <param name="viewport">The element whose bounds are the viewport.</param>
    /// <param name="sourceElement">The source.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="treeViewNavigation">Whether the items are items of a tree view.</param>
    /// <returns>The bounds.</returns>
    private static Rect GetViewportRect(FrameworkElement viewport, DependencyObject sourceElement, FocusNavigationDirection direction, bool treeViewNavigation)
    {
        var position = GetViewportPosition(viewport, sourceElement, direction, treeViewNavigation, out var rect);
        return position == ElementViewportPosition.None ? new(0, 0, 0, 0) : rect;
    }

    /// <summary>Tells where an element or the header of a tree view item lies in relation to the viewport.</summary>
    /// <param name="viewport">The element whose bounds are the viewport.</param>
    /// <param name="element">The element.</param>
    /// <param name="direction">The direction that gives the axis.</param>
    /// <param name="treeViewNavigation">Whether the items are items of a tree view, whose header stands for the item.</param>
    /// <param name="rect">Receives the bounds in the coordinates of the viewport.</param>
    /// <returns>The position.</returns>
    private static ElementViewportPosition GetViewportPosition(FrameworkElement viewport, DependencyObject element, FocusNavigationDirection direction, bool treeViewNavigation, out Rect rect)
    {
        var rectElement = treeViewNavigation && element is TreeViewItem { HeaderElement: { } header } ? (UIElement)header : element as UIElement;
        return GetElementViewportPosition(viewport, rectElement, direction, out rect);
    }

    /// <summary>Searches a container for the element at the edge of the viewport, entering the groups that it finds.</summary>
    /// <param name="sourceElement">The element the move starts from.</param>
    /// <param name="direction">The direction of the page move.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <param name="viewportBoundsElement">The element whose bounds are the viewport.</param>
    /// <param name="container">The container, or null for the group of the source.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? PredictAtViewportEdge(
        DependencyObject sourceElement,
        FocusNavigationDirection direction,
        bool treeViewNavigation,
        FrameworkElement viewportBoundsElement,
        DependencyObject? container)
    {
        _navigationProperty = DirectionalNavigationProperty;
        _verticalBaseline = BaselineDefault;
        _horizontalBaseline = BaselineDefault;
        container ??= GetGroupParent(sourceElement, _navigationProperty);
        if (ReferenceEquals(container, sourceElement) || IsEndlessLoop(sourceElement, container))
        {
            return null;
        }

        var result = FindElementAtViewportEdge(sourceElement, viewportBoundsElement, container, direction, treeViewNavigation);
        if (result is null)
        {
            return null;
        }

        // A result that is a group is searched for a stop inside it, and behind it when it has none.
        return IsElementEligible(result, treeViewNavigation)
            ? result
            : PredictAtViewportEdge(sourceElement, direction, treeViewNavigation, viewportBoundsElement, result) ??
                PredictAtViewportEdge(result, direction, treeViewNavigation, viewportBoundsElement, null);
    }

    /// <summary>Finds the candidate of a container that is nearest to the edge of the viewport in a direction, preferring candidates that are completely in the viewport.</summary>
    /// <param name="sourceElement">The element the move starts from.</param>
    /// <param name="viewportBoundsElement">The element whose bounds are the viewport.</param>
    /// <param name="container">The container.</param>
    /// <param name="direction">The direction of the page move.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? FindElementAtViewportEdge(
        DependencyObject sourceElement,
        FrameworkElement viewportBoundsElement,
        DependencyObject container,
        FocusNavigationDirection direction,
        bool treeViewNavigation)
    {
        var sourceRect = GetViewportRect(viewportBoundsElement, sourceElement, direction, treeViewNavigation);
        var tree = new List<DependencyObject>();
        if (container is Visual containerVisual)
        {
            CollectNavigationTree(containerVisual, _navigationProperty, tree);
        }

        Candidate full = default;
        Candidate partial = default;
        foreach (var current in tree)
        {
            if (!IsGroupElementEligible(current, _navigationProperty, treeViewNavigation))
            {
                continue;
            }

            var position = GetViewportPosition(viewportBoundsElement, current, direction, treeViewNavigation, out var rect);
            if (position == ElementViewportPosition.CompletelyInViewport)
            {
                full = full.Better(current, rect, sourceRect, direction);
            }
            else if (position == ElementViewportPosition.PartiallyInViewport)
            {
                partial = partial.Better(current, rect, sourceRect, direction);
            }
        }

        return full.Element ?? partial.Element;
    }

    /// <summary>The best candidate of a search of the edge of a viewport, and the scores that ranked it.</summary>
    /// <param name="Element">The candidate, or null.</param>
    /// <param name="EdgeScore">The score of the edge.</param>
    /// <param name="RangeScore">The score of the range.</param>
    private readonly record struct Candidate(DependencyObject? Element, double EdgeScore, double RangeScore)
    {
        /// <summary>Gets the better of this candidate and another one: the nearer to the edge, and when equal the closer to the range of the source.</summary>
        /// <param name="element">The other candidate.</param>
        /// <param name="rect">The bounds of the other candidate.</param>
        /// <param name="sourceRect">The bounds of the source.</param>
        /// <param name="direction">The direction.</param>
        /// <returns>The better candidate.</returns>
        internal Candidate Better(DependencyObject element, Rect rect, Rect sourceRect, FocusNavigationDirection direction)
        {
            var edge = GetEdgeScore(rect, direction);
            var range = GetRangeScore(sourceRect, rect, direction);
            return Element is null || ScrollDoubleUtil.GreaterThan(edge, EdgeScore) || (ScrollDoubleUtil.AreClose(edge, EdgeScore) && ScrollDoubleUtil.GreaterThan(range, RangeScore))
                ? new(element, edge, range)
                : this;
        }
    }
}
