// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace System.Windows.Input;

/// <summary>Moves focus in a direction by the geometry of the arranged elements, as WPF does for the arrow keys.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>Identifies the margin that deflates the bounds of an element when its neighbors are searched.</summary>
    internal static readonly DependencyProperty DirectionalNavigationMarginProperty = DependencyProperty.RegisterAttached(
        "DirectionalNavigationMargin",
        typeof(Thickness),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(default(Thickness)));

    /// <summary>The marker of a baseline or a band that is not set.</summary>
    private const double BaselineDefault = double.NaN;

    /// <summary>The factor that gives the middle of an extent.</summary>
    private const double Middle = 0.5;

    /// <summary>Records the elements that were searched in each container, to stop a search that returns to a container it left.</summary>
    private readonly HashSet<(DependencyObject Container, DependencyObject? Element)> _searched = [];

    /// <summary>The column that vertical moves keep, or <see cref="BaselineDefault"/>.</summary>
    private double _verticalBaseline = BaselineDefault;

    /// <summary>The row that horizontal moves keep, or <see cref="BaselineDefault"/>.</summary>
    private double _horizontalBaseline = BaselineDefault;

    /// <summary>The navigation-mode property that the search in progress reads.</summary>
    private DependencyProperty _navigationProperty = DirectionalNavigationProperty;

    /// <summary>Gets the bounds of an element in the coordinates of the root of its visual tree.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The bounds, or the empty rectangle when the element is not arranged.</returns>
    internal static Rect GetRectangle(DependencyObject element)
    {
        if (element is ContentElement content)
        {
            return GetContentRectangle(content);
        }

        if (element is UIElement3D element3D)
        {
            return GetSceneRectangle(element3D);
        }

        if (element is not UIElement uiElement)
        {
            return Rect.Empty;
        }

        if (!uiElement.IsArrangeValid)
        {
            uiElement.UpdateLayout();
        }

        var deflate = (Thickness)uiElement.GetValue(DirectionalNavigationMarginProperty)!;
        var size = uiElement.RenderSize;
        var x = -deflate.Left;
        var y = -deflate.Top;
        var width = size.Width + deflate.Left + deflate.Right;
        var height = size.Height + deflate.Top + deflate.Bottom;
        if (width < 0)
        {
            x = size.Width * Middle;
            width = 0;
        }

        if (height < 0)
        {
            y = size.Height * Middle;
            height = 0;
        }

        return uiElement.TransformToAncestor(Root(uiElement)).TransformBounds(new(x, y, width, height));
    }

    /// <summary>Predicts the element that an arrow key moves focus to, without moving it.</summary>
    /// <param name="sourceElement">The element focus moves from.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The element, or null.</returns>
    internal DependencyObject? PredictFocusedElement(DependencyObject sourceElement, FocusNavigationDirection direction) =>
        PredictFocusedElement(sourceElement, direction, treeViewNavigation: false, considerDescendants: true);

    /// <summary>Predicts the element that an arrow key moves focus to, without moving it.</summary>
    /// <param name="sourceElement">The element focus moves from.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <param name="considerDescendants">Whether the descendants of the source element are candidates.</param>
    /// <returns>The element, or null.</returns>
    internal DependencyObject? PredictFocusedElement(DependencyObject sourceElement, FocusNavigationDirection direction, bool treeViewNavigation, bool considerDescendants)
    {
        _navigationProperty = DirectionalNavigationProperty;
        _verticalBaseline = BaselineDefault;
        _horizontalBaseline = BaselineDefault;
        return GetNextInDirection(sourceElement, direction, treeViewNavigation, considerDescendants);
    }

    /// <summary>Gets the rectangle that stands for an element; a tree view item surrounds its children, so it is limited to its header.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The rectangle.</returns>
    private static Rect GetRepresentativeRectangle(DependencyObject element)
    {
        var rect = GetRectangle(element);
        if (rect.IsEmpty || element is not TreeViewItem { ItemsHostPanel: { IsVisible: true } itemsHost } item)
        {
            return rect;
        }

        var itemsHostRect = GetRectangle(itemsHost);
        if (itemsHostRect.IsEmpty)
        {
            return rect;
        }

        var before = itemsHostRect.Top - rect.Top;
        var after = rect.Bottom - itemsHostRect.Bottom;
        var placeBefore = HeaderPlacement(item.HeaderElement, item, itemsHostRect) ?? ScrollDoubleUtil.GreaterThanOrClose(before, after);
        if (placeBefore)
        {
            rect.Height = Math.Min(Math.Max(before, 0), rect.Height);
            return rect;
        }

        var height = Math.Min(Math.Max(after, 0), rect.Height);
        rect.Y = rect.Bottom - height;
        rect.Height = height;
        return rect;
    }

    /// <summary>Tells on which side of its children a tree view item shows its header.</summary>
    /// <param name="header">The header element of the item.</param>
    /// <param name="item">The item.</param>
    /// <param name="itemsHostRect">The rectangle of the children.</param>
    /// <returns>True for before, false for after, null when the header does not tell.</returns>
    private static bool? HeaderPlacement(FrameworkElement? header, TreeViewItem item, Rect itemsHostRect)
    {
        if (header is not { IsVisible: true } || ReferenceEquals(header, item))
        {
            return null;
        }

        var headerRect = GetRectangle(header);
        if (headerRect.IsEmpty)
        {
            return null;
        }

        if (ScrollDoubleUtil.LessThan(headerRect.Top, itemsHostRect.Top))
        {
            return true;
        }

        return ScrollDoubleUtil.GreaterThan(headerRect.Bottom, itemsHostRect.Bottom) ? false : null;
    }

    /// <summary>Gets the distance between two points.</summary>
    /// <param name="p1">The first point.</param>
    /// <param name="p2">The second point.</param>
    /// <returns>The distance.</returns>
    private static double GetDistance(Point p1, Point p2)
    {
        var deltaX = p1.X - p2.X;
        var deltaY = p1.Y - p2.Y;
        return Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
    }

    /// <summary>Gets the distance across the direction of a move, from the source to the target.</summary>
    /// <param name="sourceRect">The bounds of the source.</param>
    /// <param name="targetRect">The bounds of the target.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The distance.</returns>
    private static double GetPerpDistance(Rect sourceRect, Rect targetRect, FocusNavigationDirection direction) => direction switch
    {
        FocusNavigationDirection.Right => targetRect.Left - sourceRect.Left,
        FocusNavigationDirection.Left => sourceRect.Right - targetRect.Right,
        FocusNavigationDirection.Up => sourceRect.Bottom - targetRect.Bottom,
        FocusNavigationDirection.Down => targetRect.Top - sourceRect.Top,
        _ => throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection)),
    };

    /// <summary>Tells whether the target lies beyond the source in the direction of a move.</summary>
    /// <param name="fromRect">The bounds of the source.</param>
    /// <param name="toRect">The bounds of the target.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the target is in the direction.</returns>
    private static bool IsInDirection(Rect fromRect, Rect toRect, FocusNavigationDirection direction) => direction switch
    {
        FocusNavigationDirection.Right => ScrollDoubleUtil.LessThanOrClose(fromRect.Right, toRect.Left),
        FocusNavigationDirection.Left => ScrollDoubleUtil.GreaterThanOrClose(fromRect.Left, toRect.Right),
        FocusNavigationDirection.Up => ScrollDoubleUtil.GreaterThanOrClose(fromRect.Top, toRect.Bottom),
        FocusNavigationDirection.Down => ScrollDoubleUtil.LessThanOrClose(fromRect.Bottom, toRect.Top),
        _ => throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection)),
    };

    /// <summary>Tells whether an element is an ancestor of another one, in the tree the navigation walks.</summary>
    /// <param name="sourceElement">The candidate ancestor.</param>
    /// <param name="targetElement">The element.</param>
    /// <returns>Whether the source is the target or an ancestor of it.</returns>
    private static bool IsAncestorOfEx(DependencyObject sourceElement, DependencyObject targetElement)
    {
        for (DependencyObject? current = targetElement; current is not null; current = GetParent(current))
        {
            if (ReferenceEquals(current, sourceElement))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the nearest ancestor that takes part in the navigation: a visible element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The ancestor, or null.</returns>
    private static DependencyObject? GetParent(DependencyObject element)
    {
        if (element is ContentElement content)
        {
            return FindContentHost(content) as Visual;
        }

        if (element is not (Visual or Visual3D))
        {
            return null;
        }

        for (var parent = GetNavigationParent(element); parent is not null; parent = GetNavigationParent(parent))
        {
            if (IsInNavigationTree(parent))
            {
                return parent;
            }
        }

        return null;
    }

    /// <summary>Tells whether a visual takes part in the navigation: a visible element.</summary>
    /// <param name="visual">The visual.</param>
    /// <returns>Whether the visual takes part.</returns>
    private static bool IsInNavigationTree(DependencyObject visual) => visual is UIElement { Visibility: Visibility.Visible } or UIElement3D { Visibility: Visibility.Visible };

    /// <summary>Gets the nearest ancestor of an element that is a group for one navigation-mode property, or the root.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="includeCurrent">Whether the element itself can be the group.</param>
    /// <returns>The group, or the root of the tree.</returns>
    private static DependencyObject GetGroupParent(DependencyObject element, DependencyProperty property, bool includeCurrent = false)
    {
        var result = element;
        DependencyObject? current = includeCurrent ? element : GetParent(element);
        while (current is not null)
        {
            if (GetMode(current, property) != KeyboardNavigationMode.Continue)
            {
                return current;
            }

            result = current;
            current = GetParent(current);
        }

        return result;
    }

    /// <summary>Collects the elements of a subtree in the order of the walk, without entering the groups in it.</summary>
    /// <param name="parent">The visual whose children are walked.</param>
    /// <param name="property">The navigation-mode property that defines the groups.</param>
    /// <param name="result">The collected elements.</param>
    private static void CollectNavigationTree(DependencyObject parent, DependencyProperty property, List<DependencyObject> result)
    {
        if (parent is Visual visual)
        {
            CollectContentElements(visual, result);
            foreach (var child in visual.VisualChildren)
            {
                CollectNavigationChild(child, property, result);
            }
        }

        CollectNavigationSceneChildren(parent, property, result);
    }

    /// <summary>Collects one child of a visual for the walk: an element is a stop that is entered only when it continues the group, other visuals are walked through.</summary>
    /// <param name="child">The visual child, or the root of a visual that a surface hosts.</param>
    /// <param name="property">The navigation-mode property that defines the groups.</param>
    /// <param name="result">The collected elements.</param>
    private static void CollectNavigationChild(DependencyObject child, DependencyProperty property, List<DependencyObject> result)
    {
        if (IsInNavigationTree(child))
        {
            result.Add(child);
            if (GetMode(child, property) == KeyboardNavigationMode.Continue)
            {
                CollectNavigationTree(child, property, result);
            }
        }
        else if (child is not (UIElement or UIElement3D))
        {
            CollectNavigationTree(child, property, result);
        }
    }

    /// <summary>Tells whether an element is a stop of the directional navigation, or an item of a tree view.</summary>
    /// <param name="element">The element.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <returns>Whether the element is a stop.</returns>
    private static bool IsElementEligible(DependencyObject element, bool treeViewNavigation) =>
        treeViewNavigation
            ? element is TreeViewItem and UIElement treeItem && IsFocusable(treeItem)
            : GetCandidate(element) is not null || (element is ContentElement content && IsContentStop(content));

    /// <summary>Tells whether an element can take focus.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is focusable, enabled and visible.</returns>
    private static bool IsFocusable(UIElement element) => element.Focusable && element.IsEnabled && element.Visibility == Visibility.Visible;

    /// <summary>Tells whether an element is a stop or a group.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <returns>Whether the element is a stop or a group.</returns>
    private static bool IsGroupElementEligible(DependencyObject element, DependencyProperty property, bool treeViewNavigation) =>
        treeViewNavigation
            ? element is TreeViewItem && element is UIElement uiElement && IsFocusable(uiElement)
            : GetCandidate(element) is not null || (element is ContentElement content && IsContentStop(content)) || GetMode(element, property) != KeyboardNavigationMode.Continue;

    /// <summary>Extends a band to the baseline, when one is kept.</summary>
    /// <param name="startRange">The start of the band.</param>
    /// <param name="endRange">The end of the band.</param>
    /// <param name="baseline">The baseline, or <see cref="BaselineDefault"/>.</param>
    /// <returns>The start and the end of the extended band.</returns>
    private static (double Start, double End) Widen(double startRange, double endRange, double baseline) =>
        double.IsNaN(baseline) ? (startRange, endRange) : (Math.Min(startRange, baseline), Math.Max(endRange, baseline));

    /// <summary>Tells whether the near edge of the target is beyond the near edge of the source in the direction of a move.</summary>
    /// <param name="sourceElement">The source, or null when a container is searched.</param>
    /// <param name="targetElement">The target.</param>
    /// <param name="sourceRect">The bounds of the source.</param>
    /// <param name="targetRect">The bounds of the target.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the target is beyond the source.</returns>
    private static bool IsBeyondSource(DependencyObject? sourceElement, DependencyObject targetElement, Rect sourceRect, Rect targetRect, FocusNavigationDirection direction)
    {
        if (sourceElement is null)
        {
            return true;
        }

        var (target, source) = direction switch
        {
            FocusNavigationDirection.Right => (targetRect.Left, sourceRect.Left),
            FocusNavigationDirection.Down => (targetRect.Top, sourceRect.Top),
            FocusNavigationDirection.Left => (sourceRect.Right, targetRect.Right),
            _ => (sourceRect.Bottom, targetRect.Bottom),
        };
        return ScrollDoubleUtil.GreaterThan(target, source) || (ScrollDoubleUtil.AreClose(target, source) && IsAncestorOfEx(sourceElement, targetElement));
    }

    /// <summary>Finds the element a move in a direction reaches and arms the baselines that keep the column or row of a series of moves.</summary>
    /// <param name="sourceElement">The element focus moves from.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? GetNextInDirection(DependencyObject sourceElement, FocusNavigationDirection direction) =>
        GetNextInDirection(sourceElement, direction, treeViewNavigation: false, considerDescendants: true);

    /// <summary>Finds the element a move in a direction reaches and arms the baselines that keep the column or row of a series of moves.</summary>
    /// <param name="sourceElement">The element focus moves from.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="treeViewNavigation">Whether only the items of a tree view are candidates.</param>
    /// <param name="considerDescendants">Whether the descendants of the source element are candidates.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? GetNextInDirection(DependencyObject sourceElement, FocusNavigationDirection direction, bool treeViewNavigation, bool considerDescendants)
    {
        _searched.Clear();
        var target = MoveNext(sourceElement, null, direction, BaselineDefault, BaselineDefault, treeViewNavigation, considerDescendants);
        if (target is not null)
        {
            WatchBaselines(sourceElement, target);
        }

        _searched.Clear();
        return target;
    }

    /// <summary>Resets the baselines when focus leaves the element a move reached or its layout changes.</summary>
    /// <param name="sourceElement">The element the move started from.</param>
    /// <param name="target">The element the move reached.</param>
    private void WatchBaselines(DependencyObject sourceElement, DependencyObject target)
    {
        (sourceElement as UIElement)?.RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnTargetLostFocus));
        if (target is not UIElement targetElement)
        {
            return;
        }

        targetElement.LayoutUpdated += OnTargetLayoutUpdated;
        targetElement.AddHandler(Keyboard.PreviewLostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnTargetLostFocus), handledEventsToo: true);
    }

    /// <summary>Resets the baselines and stops to watch the layout of the element.</summary>
    /// <param name="sender">The element whose layout was updated.</param>
    /// <param name="e">The empty event data of the layout update.</param>
    private void OnTargetLayoutUpdated(object? sender, EventArgs e)
    {
        (sender as UIElement)?.LayoutUpdated -= OnTargetLayoutUpdated;
        _verticalBaseline = BaselineDefault;
        _horizontalBaseline = BaselineDefault;
    }

    /// <summary>Resets the baselines and stops to watch the focus of the element.</summary>
    /// <param name="sender">The element that loses focus.</param>
    /// <param name="e">The data of the focus change.</param>
    private void OnTargetLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _verticalBaseline = BaselineDefault;
        _horizontalBaseline = BaselineDefault;
        (sender as UIElement)?.RemoveHandler(Keyboard.PreviewLostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnTargetLostFocus));
    }

    /// <summary>Gets the element that a group last gave focus to, and the one it gave focus to, and so on.</summary>
    /// <param name="element">The group.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <returns>The last stop of the chain, or null.</returns>
    private DependencyObject? GetActiveElementChain(DependencyObject element, bool treeViewNavigation)
    {
        DependencyObject? validActiveElement = null;
        for (var active = GetActiveElement(element, _navigationProperty); active is not null; active = GetActiveElement(active, _navigationProperty))
        {
            if (IsElementEligible(active, treeViewNavigation))
            {
                validActiveElement = active;
            }
        }

        return validActiveElement;
    }

    /// <summary>Remembers that a container was searched from an element, and tells whether that already happened.</summary>
    /// <param name="element">The element the search starts from, or null.</param>
    /// <param name="container">The container.</param>
    /// <returns>Whether the container was already searched from the element.</returns>
    private bool IsEndlessLoop(DependencyObject? element, DependencyObject container) => !_searched.Add((container, element));

    /// <summary>Keeps the row or column of a series of moves, and drops the one of the other axis.</summary>
    /// <param name="value">The row or column of the source.</param>
    /// <param name="horizontalDirection">Whether the move is horizontal.</param>
    private void ResetBaseLines(double value, bool horizontalDirection)
    {
        if (horizontalDirection)
        {
            _verticalBaseline = BaselineDefault;
            _horizontalBaseline = double.IsNaN(_horizontalBaseline) ? value : _horizontalBaseline;
            return;
        }

        _horizontalBaseline = BaselineDefault;
        _verticalBaseline = double.IsNaN(_verticalBaseline) ? value : _verticalBaseline;
    }

    /// <summary>Gets the distance from the source to the target along the direction, from the baseline when one is kept.</summary>
    /// <param name="sourceRect">The bounds of the source.</param>
    /// <param name="targetRect">The bounds of the target.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The distance.</returns>
    private double GetDistance(Rect sourceRect, Rect targetRect, FocusNavigationDirection direction)
    {
        var (startPoint, endPoint) = direction switch
        {
            FocusNavigationDirection.Right => (OnHorizontalBaseline(sourceRect.TopLeft), targetRect.TopLeft),
            FocusNavigationDirection.Left => (OnHorizontalBaseline(sourceRect.TopRight), targetRect.TopRight),
            FocusNavigationDirection.Up => (OnVerticalBaseline(sourceRect.BottomLeft), targetRect.BottomLeft),
            FocusNavigationDirection.Down => (OnVerticalBaseline(sourceRect.TopLeft), targetRect.TopLeft),
            _ => throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection)),
        };
        return GetDistance(startPoint, endPoint);
    }

    /// <summary>Moves a corner onto the row that horizontal moves keep, when a row is kept.</summary>
    /// <param name="corner">The corner of the source.</param>
    /// <returns>The corner on the kept row.</returns>
    private Point OnHorizontalBaseline(Point corner) => double.IsNaN(_horizontalBaseline) ? corner : new(corner.X, _horizontalBaseline);

    /// <summary>Moves a corner onto the column that vertical moves keep, when a column is kept.</summary>
    /// <param name="corner">The corner of the source.</param>
    /// <returns>The corner in the kept column.</returns>
    private Point OnVerticalBaseline(Point corner) => double.IsNaN(_verticalBaseline) ? corner : new(_verticalBaseline, corner.Y);

    /// <summary>Tells whether the target lies in the band that the source sweeps in the direction of a move.</summary>
    /// <param name="sourceElement">The source, or null when a container is searched.</param>
    /// <param name="targetElement">The target.</param>
    /// <param name="sourceRect">The bounds of the source.</param>
    /// <param name="targetRect">The bounds of the target.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="startRange">The start of the band.</param>
    /// <param name="endRange">The end of the band.</param>
    /// <returns>Whether the target is in range.</returns>
    private bool IsInRange(
        DependencyObject? sourceElement,
        DependencyObject targetElement,
        Rect sourceRect,
        Rect targetRect,
        FocusNavigationDirection direction,
        double startRange,
        double endRange)
    {
        if (direction is FocusNavigationDirection.Right or FocusNavigationDirection.Left)
        {
            var (start, end) = Widen(startRange, endRange, _horizontalBaseline);
            return ScrollDoubleUtil.GreaterThan(targetRect.Bottom, start) && ScrollDoubleUtil.LessThan(targetRect.Top, end) &&
                IsBeyondSource(sourceElement, targetElement, sourceRect, targetRect, direction);
        }

        if (direction is not (FocusNavigationDirection.Up or FocusNavigationDirection.Down))
        {
            throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection));
        }

        var (columnStart, columnEnd) = Widen(startRange, endRange, _verticalBaseline);
        return ScrollDoubleUtil.GreaterThan(targetRect.Right, columnStart) && ScrollDoubleUtil.LessThan(targetRect.Left, columnEnd) &&
            IsBeyondSource(sourceElement, targetElement, sourceRect, targetRect, direction);
    }

    /// <summary>Finds the best element of a container in the direction of a move.</summary>
    /// <param name="search">The source of the move, its bounds, direction and band.</param>
    /// <param name="container">The container.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? FindNextInDirection(in DirectionalSearch search, DependencyObject container)
    {
        DependencyObject? result = null;
        var resultRect = Rect.Empty;
        var resultScore = 0D;
        var tree = new List<DependencyObject>();
        if (container is Visual or Visual3D)
        {
            CollectNavigationTree(container, _navigationProperty, tree);
        }

        foreach (var current in tree)
        {
            if (!IsSearched(search, current))
            {
                continue;
            }

            var currentRect = GetRepresentativeRectangle(current);
            if (currentRect.IsEmpty || !TryScore(search, current, currentRect, out var score))
            {
                continue;
            }

            if (result is not null && !IsBetter(score, resultScore, search.SourceRect, resultRect, currentRect, search.Direction))
            {
                continue;
            }

            result = current;
            resultRect = currentRect;
            resultScore = score;
        }

        return result;
    }

    /// <summary>Tells whether an element of the tree is a candidate of the search: not the source, a stop or group, and not a descendant of the source unless those count.</summary>
    /// <param name="search">The source of the move.</param>
    /// <param name="current">The element.</param>
    /// <returns>Whether the element is searched.</returns>
    private bool IsSearched(in DirectionalSearch search, DependencyObject current) =>
        !ReferenceEquals(current, search.Source) &&
        IsGroupElementEligible(current, _navigationProperty, search.TreeViewNavigation) &&
        (search.ConsiderDescendants || search.Source is null || !IsAncestorOfEx(search.Source, current));

    /// <summary>Scores a candidate: the perpendicular distance when it is in the band of the source, the distance between corners when it is only in the direction.</summary>
    /// <param name="search">The source of the move.</param>
    /// <param name="current">The candidate.</param>
    /// <param name="currentRect">The bounds of the candidate.</param>
    /// <param name="score">The score; the smaller the better.</param>
    /// <returns>Whether the candidate is in the band or in the direction.</returns>
    private bool TryScore(in DirectionalSearch search, DependencyObject current, Rect currentRect, out double score)
    {
        var isInRange = IsInRange(search.Source, current, search.SourceRect, currentRect, search.Direction, search.StartRange, search.EndRange);
        score = 0;
        if (search.Source is not null && !isInRange && !IsInDirection(search.SourceRect, currentRect, search.Direction))
        {
            return false;
        }

        score = isInRange ? GetPerpDistance(search.SourceRect, currentRect, search.Direction) : GetDistance(search.SourceRect, currentRect, search.Direction);
        return !double.IsNaN(score);
    }

    /// <summary>Tells whether a candidate beats the best one so far: a smaller score, or the same score and a shorter distance.</summary>
    /// <param name="score">The score of the candidate.</param>
    /// <param name="resultScore">The score of the best candidate.</param>
    /// <param name="sourceRect">The bounds the move starts from.</param>
    /// <param name="resultRect">The bounds of the best candidate.</param>
    /// <param name="currentRect">The bounds of the candidate.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>Whether the candidate is better.</returns>
    private bool IsBetter(double score, double resultScore, Rect sourceRect, Rect resultRect, Rect currentRect, FocusNavigationDirection direction) =>
        ScrollDoubleUtil.LessThan(score, resultScore) ||
        (ScrollDoubleUtil.AreClose(score, resultScore) && GetDistance(sourceRect, resultRect, direction) > GetDistance(sourceRect, currentRect, direction));

    /// <summary>Finds the element a move in a direction reaches, from an element or from the edge of a container, leaving or wrapping in the container as its mode says.</summary>
    /// <param name="sourceElement">The element focus moves from, or null to search the container from its edge.</param>
    /// <param name="container">The container, or null for the group of the source.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="startRange">The start of the band the move sweeps, or <see cref="BaselineDefault"/>.</param>
    /// <param name="endRange">The end of the band the move sweeps, or <see cref="BaselineDefault"/>.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <param name="considerDescendants">Whether the descendants of the source are candidates.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? MoveNext(
        DependencyObject? sourceElement,
        DependencyObject? container,
        FocusNavigationDirection direction,
        double startRange,
        double endRange,
        bool treeViewNavigation,
        bool considerDescendants)
    {
        container ??= GetGroupParent(sourceElement!, _navigationProperty);
        if (ReferenceEquals(container, sourceElement) || IsEndlessLoop(sourceElement, container))
        {
            return null;
        }

        var mode = GetMode(container, _navigationProperty);
        var searchInsideContainer = sourceElement is null;
        if (mode == KeyboardNavigationMode.None && searchInsideContainer)
        {
            return null;
        }

        var sourceRect = searchInsideContainer ? GetRectangle(container) : GetRepresentativeRectangle(sourceElement!);
        (startRange, endRange) = PrepareRange(sourceRect, direction, startRange, endRange);
        if (mode == KeyboardNavigationMode.Once && !searchInsideContainer)
        {
            return MoveNext(container, null, direction, startRange, endRange, treeViewNavigation, considerDescendants: true);
        }

        var search = new DirectionalSearch(sourceElement, sourceRect, direction, startRange, endRange, treeViewNavigation, considerDescendants);
        var result = FindNextInDirection(search, container);
        return result is null
            ? MoveNextWithoutResult(container, mode, direction, startRange, endRange, treeViewNavigation)
            : MoveIntoResult(result, direction, startRange, endRange, treeViewNavigation);
    }

    /// <summary>Resets the baselines for the direction of a move and gives the band the move sweeps, which is the one of the source unless the caller kept one.</summary>
    /// <param name="sourceRect">The bounds the move starts from.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="startRange">The start of the band the caller kept, or <see cref="BaselineDefault"/>.</param>
    /// <param name="endRange">The end of the band the caller kept, or <see cref="BaselineDefault"/>.</param>
    /// <returns>The start and the end of the band.</returns>
    private (double Start, double End) PrepareRange(Rect sourceRect, FocusNavigationDirection direction, double startRange, double endRange)
    {
        var horizontalDirection = direction is FocusNavigationDirection.Right or FocusNavigationDirection.Left;
        ResetBaseLines(horizontalDirection ? sourceRect.Top : sourceRect.Left, horizontalDirection);
        if (!double.IsNaN(startRange) && !double.IsNaN(endRange))
        {
            return (startRange, endRange);
        }

        return horizontalDirection ? (sourceRect.Top, sourceRect.Bottom) : (sourceRect.Left, sourceRect.Right);
    }

    /// <summary>Resolves the best element that a container search found: a stop is the result, a group gives its remembered element, or the best element inside it, or the one behind it.</summary>
    /// <param name="result">The element the search found.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="startRange">The start of the band the move sweeps.</param>
    /// <param name="endRange">The end of the band the move sweeps.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? MoveIntoResult(DependencyObject result, FocusNavigationDirection direction, double startRange, double endRange, bool treeViewNavigation) =>
        IsElementEligible(result, treeViewNavigation)
            ? result
            : GetActiveElementChain(result, treeViewNavigation) ??
                MoveNext(null, result, direction, startRange, endRange, treeViewNavigation, considerDescendants: true) ??
                MoveNext(result, null, direction, startRange, endRange, treeViewNavigation, considerDescendants: true);

    /// <summary>Continues a move that found nothing in a container: a cycling container wraps, a contained one stops, the others look outside.</summary>
    /// <param name="container">The container.</param>
    /// <param name="mode">The navigation mode of the container.</param>
    /// <param name="direction">The direction.</param>
    /// <param name="startRange">The start of the band the move sweeps.</param>
    /// <param name="endRange">The end of the band the move sweeps.</param>
    /// <param name="treeViewNavigation">Whether only tree view items are stops.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? MoveNextWithoutResult(
        DependencyObject container,
        KeyboardNavigationMode mode,
        FocusNavigationDirection direction,
        double startRange,
        double endRange,
        bool treeViewNavigation) => mode switch
    {
        KeyboardNavigationMode.Cycle => MoveNext(null, container, direction, startRange, endRange, treeViewNavigation, considerDescendants: true),
        KeyboardNavigationMode.Contained => null,
        _ => MoveNext(container, null, direction, startRange, endRange, treeViewNavigation, considerDescendants: true),
    };

    /// <summary>Holds what a search of one container needs: the source of the move, its bounds, the direction and the band it sweeps.</summary>
    /// <param name="Source">The element focus moves from, or null when the container is searched from its edge.</param>
    /// <param name="SourceRect">The bounds the move starts from.</param>
    /// <param name="Direction">The direction.</param>
    /// <param name="StartRange">The start of the band the move sweeps.</param>
    /// <param name="EndRange">The end of the band the move sweeps.</param>
    /// <param name="TreeViewNavigation">Whether only tree view items are stops.</param>
    /// <param name="ConsiderDescendants">Whether the descendants of the source are candidates.</param>
    private readonly record struct DirectionalSearch(
        DependencyObject? Source,
        Rect SourceRect,
        FocusNavigationDirection Direction,
        double StartRange,
        double EndRange,
        bool TreeViewNavigation,
        bool ConsiderDescendants);
}
