// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Provides attached properties and services for keyboard focus navigation.</summary>
public sealed class KeyboardNavigation
{
    /// <summary>Identifies the attached tab-order property.</summary>
    public static readonly DependencyProperty TabIndexProperty = DependencyProperty.RegisterAttached(
        "TabIndex",
        typeof(int),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(int.MaxValue));

    /// <summary>Identifies whether an element participates as a tab stop.</summary>
    public static readonly DependencyProperty IsTabStopProperty = DependencyProperty.RegisterAttached(
        "IsTabStop",
        typeof(bool),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(true));

    /// <summary>Identifies ordinary Tab navigation behavior for a container.</summary>
    public static readonly DependencyProperty TabNavigationProperty = DependencyProperty.RegisterAttached(
        "TabNavigation",
        typeof(KeyboardNavigationMode),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
        IsNavigationMode);

    /// <summary>Identifies Ctrl+Tab navigation behavior for a container.</summary>
    public static readonly DependencyProperty ControlTabNavigationProperty = DependencyProperty.RegisterAttached(
        "ControlTabNavigation",
        typeof(KeyboardNavigationMode),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
        IsNavigationMode);

    /// <summary>Identifies directional navigation behavior for a container.</summary>
    public static readonly DependencyProperty DirectionalNavigationProperty = DependencyProperty.RegisterAttached(
        "DirectionalNavigation",
        typeof(KeyboardNavigationMode),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(KeyboardNavigationMode.Continue),
        IsNavigationMode);

    /// <summary>Identifies whether Enter is accepted as an activation key by an element.</summary>
    public static readonly DependencyProperty AcceptsReturnProperty = DependencyProperty.RegisterAttached(
        "AcceptsReturn",
        typeof(bool),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(false));

    /// <summary>Identifies the inherited visibility of mnemonic underline cues.</summary>
    internal static readonly DependencyProperty ShowKeyboardCuesProperty = DependencyProperty.RegisterAttached(
        "ShowKeyboardCues",
        typeof(bool),
        typeof(KeyboardNavigation),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender, OnKeyboardCuesChanged));

    /// <summary>Divides dimensions into center coordinates.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Stores the process-local navigation service.</summary>
    private static readonly KeyboardNavigation Current = new();

    /// <summary>Remembers the most recently traversed target of Once containers without retaining containers.</summary>
    private readonly Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, ActiveElement> _activeElements = new();

    /// <summary>Initializes a new instance of the <see cref="KeyboardNavigation"/> class.</summary>
    private KeyboardNavigation()
    {
    }

    /// <summary>Gets the tab-order value assigned to an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The tab-order value.</returns>
    public static int GetTabIndex(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(TabIndexProperty)!;
    }

    /// <summary>Sets the tab-order value assigned to an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="index">The tab-order value.</param>
    public static void SetTabIndex(DependencyObject element, int index)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TabIndexProperty, index);
    }

    /// <summary>Gets whether an element participates as a tab stop.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the element is a tab stop.</returns>
    public static bool GetIsTabStop(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsTabStopProperty)!;
    }

    /// <summary>Sets whether an element participates as a tab stop.</summary>
    /// <param name="element">The element.</param>
    /// <param name="isTabStop">Whether the element is a tab stop.</param>
    public static void SetIsTabStop(DependencyObject element, bool isTabStop)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsTabStopProperty, isTabStop);
    }

    /// <summary>Gets ordinary Tab navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <returns>The navigation mode.</returns>
    public static KeyboardNavigationMode GetTabNavigation(DependencyObject element) => GetMode(element, TabNavigationProperty);

    /// <summary>Sets ordinary Tab navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="mode">The navigation mode.</param>
    public static void SetTabNavigation(DependencyObject element, KeyboardNavigationMode mode) => SetMode(element, TabNavigationProperty, mode);

    /// <summary>Gets Ctrl+Tab navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <returns>The navigation mode.</returns>
    public static KeyboardNavigationMode GetControlTabNavigation(DependencyObject element) => GetMode(element, ControlTabNavigationProperty);

    /// <summary>Sets Ctrl+Tab navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="mode">The navigation mode.</param>
    public static void SetControlTabNavigation(DependencyObject element, KeyboardNavigationMode mode) => SetMode(element, ControlTabNavigationProperty, mode);

    /// <summary>Gets directional navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <returns>The navigation mode.</returns>
    public static KeyboardNavigationMode GetDirectionalNavigation(DependencyObject element) => GetMode(element, DirectionalNavigationProperty);

    /// <summary>Sets directional navigation behavior for a container.</summary>
    /// <param name="element">The container.</param>
    /// <param name="mode">The navigation mode.</param>
    public static void SetDirectionalNavigation(DependencyObject element, KeyboardNavigationMode mode) => SetMode(element, DirectionalNavigationProperty, mode);

    /// <summary>Gets whether an element accepts Enter.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether Enter is accepted.</returns>
    public static bool GetAcceptsReturn(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(AcceptsReturnProperty);
    }

    /// <summary>Sets whether an element accepts Enter.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">Whether Enter is accepted.</param>
    public static void SetAcceptsReturn(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(AcceptsReturnProperty, value);
    }

    /// <summary>Moves focus from a framework input element.</summary>
    /// <param name="source">The element that initiated navigation.</param>
    /// <param name="request">The traversal request.</param>
    /// <returns>Whether focus reached the selected target.</returns>
    internal static bool Navigate(DependencyObject source, TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(request);
        source.VerifyAccess();
        var target = Select(source, request.FocusNavigationDirection, request.Wrapped);
        if (target is null)
        {
            return false;
        }

        var focused = Keyboard.Focus(target);
        return ReferenceEquals(focused, target) || IsWithin(target, Keyboard.GetContainingVisual(focused));
    }

    /// <summary>Predicts a directional focus target without modifying focus.</summary>
    /// <param name="source">The element that initiated navigation.</param>
    /// <param name="direction">The directional request.</param>
    /// <returns>The predicted target.</returns>
    internal static DependencyObject? Predict(DependencyObject source, FocusNavigationDirection direction)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.VerifyAccess();
        ValidateDirectional(direction);
        return SelectDirectional(source, direction);
    }

    /// <summary>Refreshes the retained text geometry when inherited keyboard cues change.</summary>
    /// <param name="owner">The element receiving the cue setting.</param>
    /// <param name="args">The changed cue value.</param>
    private static void OnKeyboardCuesChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
    {
        if (owner is AccessText accessText)
        {
            accessText.TextBlock.OnInlineContentChanged(textChanged: false);
        }
        else if (owner is Documents.TextElement textElement)
        {
            Documents.TextElement.NotifyTextBlockChanged(textElement, textChanged: false);
        }
    }

    /// <summary>Selects a target for the requested navigation operation.</summary>
    /// <param name="source">The navigation origin.</param>
    /// <param name="direction">The requested direction.</param>
    /// <param name="wrapped">Whether the request has already crossed a boundary.</param>
    /// <returns>The selected target, or null.</returns>
    private static IInputElement? Select(DependencyObject source, FocusNavigationDirection direction, bool wrapped) => direction switch
    {
        FocusNavigationDirection.Next or FocusNavigationDirection.Previous or FocusNavigationDirection.First or FocusNavigationDirection.Last =>
            SelectLogical(source, direction, wrapped),
        FocusNavigationDirection.Left or FocusNavigationDirection.Right or FocusNavigationDirection.Up or FocusNavigationDirection.Down =>
            SelectDirectional(source, direction),
        _ => throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection)),
    };

    /// <summary>Selects a target in stable tab-index and visual order.</summary>
    /// <param name="source">The navigation origin.</param>
    /// <param name="direction">The requested logical direction.</param>
    /// <param name="wrapped">Whether the request has already crossed a boundary.</param>
    /// <returns>The selected target, or null.</returns>
    private static IInputElement? SelectLogical(DependencyObject source, FocusNavigationDirection direction, bool wrapped)
    {
        var sourceVisual = ContainingVisual(source);
        if (sourceVisual is null)
        {
            return null;
        }

        var current = source as IInputElement;
        var backwards = direction is FocusNavigationDirection.Previous or FocusNavigationDirection.Last;
        var property = (Keyboard.Modifiers & ModifierKeys.Control) != 0 ? ControlTabNavigationProperty : TabNavigationProperty;
        RememberOnceAncestors(current, property);

        if (direction is FocusNavigationDirection.First or FocusNavigationDirection.Last)
        {
            var descendants = BuildSequence(sourceVisual, property, current, backwards, includeContainer: true);
            return SequenceEdge(descendants, backwards);
        }

        var root = Root(sourceVisual);
        var boundary = FindRestrictingAncestor(sourceVisual, property);
        var container = boundary ?? root;
        var sequence = BuildSequence(container, property, current, backwards, includeContainer: true);
        return sequence.Count == 0 ? null : SelectLogicalContinuation(root, boundary, property, current, backwards, wrapped, sequence);
    }

    /// <summary>Selects a logical continuation after first/last requests have been handled.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="boundary">The restricting boundary, when present.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <param name="wrapped">Whether the request already crossed a boundary.</param>
    /// <param name="sequence">The boundary sequence.</param>
    /// <returns>The continuation target, or null.</returns>
    private static IInputElement? SelectLogicalContinuation(
        Visual root,
        Visual? boundary,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool wrapped,
        List<IInputElement> sequence)
    {
        var skipped = FindAncestorWithMode(Keyboard.GetContainingVisual(current), property, KeyboardNavigationMode.None);
        return skipped is not null
            ? SelectOutsideSubtree(root, sequence, skipped, backwards)
            : SelectAdjacent(sequence, current, backwards) ?? SelectLogicalEdge(root, boundary, property, current, backwards, wrapped, sequence);
    }

    /// <summary>Finds the nearest ancestor using one exact navigation mode.</summary>
    /// <param name="start">The starting visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="mode">The requested mode.</param>
    /// <returns>The matching ancestor, or null.</returns>
    private static Visual? FindAncestorWithMode(Visual? start, DependencyProperty property, KeyboardNavigationMode mode)
    {
        for (var current = start; current is not null; current = current.ParentVisual)
        {
            if (GetMode(current, property) == mode)
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Selects the nearest target outside an excluded subtree.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="sequence">The root target sequence.</param>
    /// <param name="subtree">The excluded subtree.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <returns>The adjacent outer target, or null.</returns>
    private static IInputElement? SelectOutsideSubtree(Visual root, List<IInputElement> sequence, Visual subtree, bool backwards)
    {
        var visuals = new List<Visual>();
        CollectVisualOrder(root, visuals);
        var start = visuals.IndexOf(subtree);
        var end = start;
        while (end + 1 < visuals.Count && IsDescendantOf(visuals[end + 1], subtree))
        {
            end++;
        }

        IInputElement? selected = null;
        var best = backwards ? -1 : int.MaxValue;
        foreach (var candidate in sequence)
        {
            var position = visuals.IndexOf(Keyboard.GetContainingVisual(candidate)!);
            if (backwards ? position < start && position > best : position > end && position < best)
            {
                best = position;
                selected = candidate;
            }
        }

        return selected;
    }

    /// <summary>Collects visuals in depth-first display order.</summary>
    /// <param name="visual">The current visual.</param>
    /// <param name="result">The collected order.</param>
    private static void CollectVisualOrder(Visual visual, List<Visual> result)
    {
        result.Add(visual);
        foreach (var child in visual.VisualChildren)
        {
            CollectVisualOrder(child, result);
        }
    }

    /// <summary>Checks whether a visual belongs to a subtree.</summary>
    /// <param name="visual">The candidate visual.</param>
    /// <param name="ancestor">The subtree root.</param>
    /// <returns>Whether the candidate is a descendant.</returns>
    private static bool IsDescendantOf(Visual visual, Visual ancestor)
    {
        for (var current = visual.ParentVisual; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Selects a neighboring target without crossing a sequence edge.</summary>
    /// <param name="sequence">The ordered targets.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <returns>The adjacent target, or null at an edge.</returns>
    private static IInputElement? SelectAdjacent(List<IInputElement> sequence, IInputElement? current, bool backwards)
    {
        var index = IndexOf(sequence, current);
        if (index < 0)
        {
            return backwards ? sequence[^1] : sequence[0];
        }

        var next = backwards ? index - 1 : index + 1;
        return (uint)next < (uint)sequence.Count ? sequence[next] : null;
    }

    /// <summary>Selects the requested edge of a possibly empty sequence.</summary>
    /// <param name="sequence">The ordered targets.</param>
    /// <param name="backwards">Whether to select the trailing edge.</param>
    /// <returns>The selected edge, or null.</returns>
    private static IInputElement? SequenceEdge(List<IInputElement> sequence, bool backwards) => sequence.Count switch
    {
        0 => null,
        _ when backwards => sequence[^1],
        _ => sequence[0],
    };

    /// <summary>Selects the behavior applied at a logical sequence edge.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="boundary">The restricting boundary, when present.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <param name="wrapped">Whether the request has already wrapped.</param>
    /// <param name="sequence">The boundary sequence.</param>
    /// <returns>The edge target, or null.</returns>
    private static IInputElement? SelectLogicalEdge(
        Visual root,
        Visual? boundary,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool wrapped,
        List<IInputElement> sequence)
    {
        var mode = boundary is null ? GetMode(root, property) : GetMode(boundary, property);
        if (mode == KeyboardNavigationMode.Cycle || boundary is null)
        {
            return backwards ? sequence[^1] : sequence[0];
        }

        return mode == KeyboardNavigationMode.Contained
            ? SelectContainedEdge(root, property, current, backwards, wrapped)
            : SelectOuterEdge(root, property, current, backwards);
    }

    /// <summary>Selects the root fallback used by an unwrapped Contained request.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <param name="wrapped">Whether the request already crossed a boundary.</param>
    /// <returns>The fallback target, or null.</returns>
    private static IInputElement? SelectContainedEdge(
        Visual root,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool wrapped)
    {
        var rootSequence = wrapped ? [] : BuildSequence(root, property, current, backwards, includeContainer: true);
        if (rootSequence.Count == 0)
        {
            return null;
        }

        return backwards ? rootSequence[^1] : rootSequence[0];
    }

    /// <summary>Selects the next target after an ordinary local boundary.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <returns>The outer target, or null.</returns>
    private static IInputElement? SelectOuterEdge(Visual root, DependencyProperty property, IInputElement? current, bool backwards)
    {
        var outer = BuildSequence(root, property, current, backwards, includeContainer: true);
        var outerIndex = IndexOf(outer, current);
        var next = backwards ? outerIndex - 1 : outerIndex + 1;
        return (uint)next < (uint)outer.Count ? outer[next] : null;
    }

    /// <summary>Selects a target from arranged geometry.</summary>
    /// <param name="source">The navigation origin.</param>
    /// <param name="direction">The requested directional movement.</param>
    /// <returns>The selected element, or null.</returns>
    private static UIElement? SelectDirectional(DependencyObject source, FocusNavigationDirection direction)
    {
        ValidateDirectional(direction);
        var sourceVisual = ContainingVisual(source);
        if (sourceVisual is null)
        {
            return null;
        }

        if (sourceVisual is not UIElement current)
        {
            return null;
        }

        if (IsInsideContainerWithoutDirectionalNavigation(sourceVisual))
        {
            return null;
        }

        var root = Root(sourceVisual);
        var boundary = FindRestrictingAncestor(sourceVisual, DirectionalNavigationProperty);
        var container = boundary ?? root;
        var candidates = new List<UIElement>();
        CollectDirectional(container, candidates, includeContainer: true);
        var selected = FindDirectionalCandidate(candidates, current, direction);
        return selected is not null || GetMode(container, DirectionalNavigationProperty) != KeyboardNavigationMode.Cycle
            ? selected
            : SelectDirectionalWrap(candidates, current, direction);
    }

    /// <summary>Finds the best candidate in the requested half-plane.</summary>
    /// <param name="candidates">The eligible candidates.</param>
    /// <param name="current">The current element.</param>
    /// <param name="direction">The requested direction.</param>
    /// <returns>The best candidate, or null.</returns>
    private static UIElement? FindDirectionalCandidate(List<UIElement> candidates, UIElement current, FocusNavigationDirection direction)
    {
        var origin = AbsoluteBounds(current);
        UIElement? selected = null;
        var best = (Primary: double.PositiveInfinity, Perpendicular: double.PositiveInfinity, Distance: double.PositiveInfinity, Order: int.MaxValue);
        for (var order = 0; order < candidates.Count; order++)
        {
            var candidate = candidates[order];
            if (ReferenceEquals(candidate, current))
            {
                continue;
            }

            var bounds = AbsoluteBounds(candidate);
            if (!TryDirectionalScore(origin, bounds, direction, out var primary, out var perpendicular, out var distance))
            {
                continue;
            }

            var score = (primary, perpendicular, distance, order);
            if (score.CompareTo(best) < 0)
            {
                best = score;
                selected = candidate;
            }
        }

        return selected;
    }

    /// <summary>Builds one logical navigation sequence using container boundaries.</summary>
    /// <param name="container">The sequence root.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the sequence is entered backwards.</param>
    /// <param name="includeContainer">Whether the container itself may be a target.</param>
    /// <returns>The ordered targets.</returns>
    private static List<IInputElement> BuildSequence(
        Visual container,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool includeContainer)
    {
        var entries = new List<NavigationEntry>();
        var order = 0;
        if (includeContainer && container is UIElement element && IsCandidate(element))
        {
            entries.Add(new(GetTabIndex(element), order, [element]));
            order++;
        }

        CollectLogicalEntries(container, property, current, backwards, entries, ref order);
        entries.Sort(static (left, right) => left.Index != right.Index ? left.Index.CompareTo(right.Index) : left.Order.CompareTo(right.Order));
        var result = new List<IInputElement>();
        foreach (var entry in entries)
        {
            result.AddRange(entry.Targets);
        }

        return result;
    }

    /// <summary>Collects logical entries while preserving local container boundaries.</summary>
    /// <param name="parent">The current visual parent.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <param name="entries">The collected entries.</param>
    /// <param name="order">The next stable visual order.</param>
    private static void CollectLogicalEntries(
        Visual parent,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        List<NavigationEntry> entries,
        ref int order)
    {
        foreach (var child in parent.VisualChildren)
        {
            if (child is UIElement { Visibility: not Visibility.Visible } or UIElement { IsEnabled: false })
            {
                continue;
            }

            var mode = GetMode(child, property);
            if (mode == KeyboardNavigationMode.Continue)
            {
                if (child is UIElement candidate && IsCandidate(candidate))
                {
                    entries.Add(new(GetTabIndex(candidate), order, [candidate]));
                    order++;
                }

                CollectLogicalEntries(child, property, current, backwards, entries, ref order);
                continue;
            }

            var targets = GroupTargets(child, property, mode, current, backwards);
            if (targets.Count != 0)
            {
                entries.Add(new(GetTabIndex(child), order, targets));
                order++;
            }
        }
    }

    /// <summary>Builds targets belonging to one navigation group.</summary>
    /// <param name="group">The group container.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="mode">The group mode.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <returns>The targets representing the group.</returns>
    private static List<IInputElement> GroupTargets(
        Visual group,
        DependencyProperty property,
        KeyboardNavigationMode mode,
        IInputElement? current,
        bool backwards)
    {
        var own = group is UIElement element && IsCandidate(element) ? element : null;
        if (mode == KeyboardNavigationMode.None)
        {
            return own is null ? [] : [own];
        }

        var inner = BuildSequence(group, property, current, backwards, includeContainer: own is not null);
        return mode != KeyboardNavigationMode.Once || inner.Count == 0
            ? inner
            : [SelectOnceTarget(group, inner, current, backwards)];
    }

    /// <summary>Selects the sole representative of a Once group.</summary>
    /// <param name="group">The Once group.</param>
    /// <param name="inner">The eligible group targets.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <returns>The group representative.</returns>
    private static IInputElement SelectOnceTarget(Visual group, List<IInputElement> inner, IInputElement? current, bool backwards)
    {
        if (current is not null && IndexOf(inner, current) >= 0)
        {
            return current;
        }

        return TryGetRememberedTarget(group, inner) ?? (backwards ? inner[^1] : inner[0]);
    }

    /// <summary>Gets a still-valid remembered target for a Once group.</summary>
    /// <param name="group">The Once group.</param>
    /// <param name="inner">The current eligible targets.</param>
    /// <returns>The remembered target, or null.</returns>
    private static IInputElement? TryGetRememberedTarget(Visual group, List<IInputElement> inner)
    {
        if (!Current._activeElements.TryGetValue(group, out var active) || !active.Target.TryGetTarget(out var remembered))
        {
            return null;
        }

        return IndexOf(inner, remembered) >= 0 ? remembered : null;
    }

    /// <summary>Remembers a target when traversal leaves a Once container.</summary>
    /// <param name="current">The focused element.</param>
    /// <param name="property">The active navigation-mode property.</param>
    private static void RememberOnceAncestors(IInputElement? current, DependencyProperty property)
    {
        for (var visual = Keyboard.GetContainingVisual(current); visual is not null; visual = visual.ParentVisual)
        {
            if (GetMode(visual, property) != KeyboardNavigationMode.Once || current is null)
            {
                continue;
            }

            Current._activeElements.GetValue(visual, static _ => new()).Target.SetTarget(current);
        }
    }

    /// <summary>Collects eligible directional targets in visual order.</summary>
    /// <param name="parent">The current visual.</param>
    /// <param name="targets">The collected targets.</param>
    /// <param name="includeContainer">Whether the current visual may be a target.</param>
    private static void CollectDirectional(Visual parent, List<UIElement> targets, bool includeContainer)
    {
        if (parent is UIElement element)
        {
            if (element.Visibility != Visibility.Visible || !element.IsEnabled)
            {
                return;
            }

            if (includeContainer && IsCandidate(element))
            {
                targets.Add(element);
            }

            if (GetDirectionalNavigation(element) == KeyboardNavigationMode.None)
            {
                return;
            }
        }

        foreach (var child in parent.VisualChildren)
        {
            CollectDirectional(child, targets, includeContainer: true);
        }
    }

    /// <summary>Determines whether a container above a visual has <see cref="KeyboardNavigationMode.None"/> as its directional navigation, which forbids navigating inside it.</summary>
    /// <param name="start">The visual that starts the navigation.</param>
    /// <returns>Whether an ancestor of the visual forbids directional navigation.</returns>
    private static bool IsInsideContainerWithoutDirectionalNavigation(Visual start)
    {
        for (var current = start.ParentVisual; current is not null; current = current.ParentVisual)
        {
            if (GetMode(current, DirectionalNavigationProperty) == KeyboardNavigationMode.None)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the nearest restricting container.</summary>
    /// <param name="start">The starting visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The restricting container, or null.</returns>
    private static Visual? FindRestrictingAncestor(Visual start, DependencyProperty property)
    {
        for (var current = start; current is not null; current = current.ParentVisual)
        {
            if (GetMode(current, property) is KeyboardNavigationMode.Cycle or KeyboardNavigationMode.Contained)
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Finds the visual root.</summary>
    /// <param name="visual">The starting visual.</param>
    /// <returns>The root visual.</returns>
    private static Visual Root(Visual visual)
    {
        while (visual.ParentVisual is { } parent)
        {
            visual = parent;
        }

        return visual;
    }

    /// <summary>Resolves the visual used for navigation.</summary>
    /// <param name="source">The navigation source.</param>
    /// <returns>The associated visual, or null.</returns>
    private static Visual? ContainingVisual(DependencyObject source) => source switch
    {
        Visual visual => visual,
        IInputElement input => Keyboard.GetContainingVisual(input),
        _ => null,
    };

    /// <summary>Checks whether an element is an eligible navigation stop.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether the element is eligible.</returns>
    private static bool IsCandidate(UIElement element) => GetIsTabStop(element) && Keyboard.CanFocus(element);

    /// <summary>Finds an input element by reference identity.</summary>
    /// <param name="targets">The targets.</param>
    /// <param name="target">The target to find.</param>
    /// <returns>The matching index, or -1.</returns>
    private static int IndexOf(List<IInputElement> targets, IInputElement? target)
    {
        for (var index = 0; index < targets.Count; index++)
        {
            if (ReferenceEquals(targets[index], target))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Checks whether the current keyboard focus lies within a target.</summary>
    /// <param name="target">The selected target.</param>
    /// <param name="focused">The current focused visual.</param>
    /// <returns>Whether focus lies within the target.</returns>
    private static bool IsWithin(IInputElement target, Visual? focused)
    {
        var targetVisual = Keyboard.GetContainingVisual(target);
        for (var current = focused; current is not null; current = current.ParentVisual)
        {
            if (ReferenceEquals(current, targetVisual))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets absolute arranged bounds in root coordinates.</summary>
    /// <param name="element">The arranged element.</param>
    /// <returns>The root-relative bounds.</returns>
    private static Rect AbsoluteBounds(UIElement element)
    {
        var x = element.Bounds.X;
        var y = element.Bounds.Y;
        for (var parent = element.ParentVisual; parent is not null; parent = parent.ParentVisual)
        {
            x += parent.Bounds.X;
            y += parent.Bounds.Y;
        }

        return new(x, y, element.Bounds.Width, element.Bounds.Height);
    }

    /// <summary>Calculates deterministic directional ranking values.</summary>
    /// <param name="origin">The origin bounds.</param>
    /// <param name="candidate">The candidate bounds.</param>
    /// <param name="direction">The requested direction.</param>
    /// <param name="primary">The primary-axis distance.</param>
    /// <param name="perpendicular">The perpendicular-axis distance.</param>
    /// <param name="distance">The squared center distance.</param>
    /// <returns>Whether the candidate is in the requested direction.</returns>
    private static bool TryDirectionalScore(
        Rect origin,
        Rect candidate,
        FocusNavigationDirection direction,
        out double primary,
        out double perpendicular,
        out double distance)
    {
        var originX = origin.X + (origin.Width / CenterDivisor);
        var originY = origin.Y + (origin.Height / CenterDivisor);
        var candidateX = candidate.X + (candidate.Width / CenterDivisor);
        var candidateY = candidate.Y + (candidate.Height / CenterDivisor);
        var dx = candidateX - originX;
        var dy = candidateY - originY;
        var horizontal = direction is FocusNavigationDirection.Left or FocusNavigationDirection.Right;
        primary = direction switch
        {
            FocusNavigationDirection.Left => -dx,
            FocusNavigationDirection.Right => dx,
            FocusNavigationDirection.Up => -dy,
            _ => dy,
        };
        perpendicular = Math.Abs(horizontal ? dy : dx);
        distance = (dx * dx) + (dy * dy);
        return primary > 0 && double.IsFinite(primary) && double.IsFinite(perpendicular) && double.IsFinite(distance);
    }

    /// <summary>Selects the opposite extreme for a directional Cycle container.</summary>
    /// <param name="candidates">The available candidates.</param>
    /// <param name="current">The current element.</param>
    /// <param name="direction">The requested direction.</param>
    /// <returns>The wrapped target, or null.</returns>
    private static UIElement? SelectDirectionalWrap(List<UIElement> candidates, UIElement current, FocusNavigationDirection direction)
    {
        UIElement? result = null;
        var preferMaximum = PrefersMaximumWrap(direction);
        var best = preferMaximum ? double.NegativeInfinity : double.PositiveInfinity;
        foreach (var candidate in candidates)
        {
            if (ReferenceEquals(candidate, current))
            {
                continue;
            }

            var bounds = AbsoluteBounds(candidate);
            var value = DirectionalCenter(bounds, direction);
            if (IsBetterWrap(value, best, preferMaximum))
            {
                best = value;
                result = candidate;
            }
        }

        return result;
    }

    /// <summary>Gets the center coordinate on the active navigation axis.</summary>
    /// <param name="bounds">The candidate bounds.</param>
    /// <param name="direction">The requested direction.</param>
    /// <returns>The active-axis center.</returns>
    private static double DirectionalCenter(Rect bounds, FocusNavigationDirection direction) =>
        direction is FocusNavigationDirection.Left or FocusNavigationDirection.Right
            ? bounds.X + (bounds.Width / CenterDivisor)
            : bounds.Y + (bounds.Height / CenterDivisor);

    /// <summary>Checks whether wrapping seeks the greatest coordinate.</summary>
    /// <param name="direction">The requested direction.</param>
    /// <returns>Whether the greatest coordinate is preferred.</returns>
    private static bool PrefersMaximumWrap(FocusNavigationDirection direction) =>
        direction is FocusNavigationDirection.Left or FocusNavigationDirection.Up;

    /// <summary>Checks whether a wrapped coordinate is preferable.</summary>
    /// <param name="value">The candidate coordinate.</param>
    /// <param name="best">The current best coordinate.</param>
    /// <param name="preferMaximum">Whether the greatest coordinate wins.</param>
    /// <returns>Whether the candidate wins.</returns>
    private static bool IsBetterWrap(double value, double best, bool preferMaximum) => preferMaximum ? value > best : value < best;

    /// <summary>Gets one validated navigation mode.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The current mode.</returns>
    private static KeyboardNavigationMode GetMode(DependencyObject element, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (KeyboardNavigationMode)element.GetValue(property)!;
    }

    /// <summary>Sets one validated navigation mode.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="mode">The requested mode.</param>
    private static void SetMode(DependencyObject element, DependencyProperty property, KeyboardNavigationMode mode)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(property, mode);
    }

    /// <summary>Checks navigation-mode dependency-property values.</summary>
    /// <param name="value">The candidate value.</param>
    /// <returns>Whether the value is a defined mode.</returns>
    private static bool IsNavigationMode(object? value) => value is KeyboardNavigationMode mode && mode is >= KeyboardNavigationMode.Continue and <= KeyboardNavigationMode.Local;

    /// <summary>Rejects logical directions for directional prediction.</summary>
    /// <param name="direction">The candidate direction.</param>
    private static void ValidateDirectional(FocusNavigationDirection direction)
    {
        _ = direction is FocusNavigationDirection.Left or FocusNavigationDirection.Right or FocusNavigationDirection.Up or FocusNavigationDirection.Down
            ? direction
            : throw new InvalidEnumArgumentException(nameof(direction), (int)direction, typeof(FocusNavigationDirection));
    }

    /// <summary>Groups targets under one ordering key.</summary>
    /// <param name="index">The tab-order key.</param>
    /// <param name="order">The stable visual order.</param>
    /// <param name="targets">The represented targets.</param>
    private sealed class NavigationEntry(int index, int order, List<IInputElement> targets)
    {
        /// <summary>Gets the tab-order key.</summary>
        internal int Index { get; } = index;

        /// <summary>Gets the stable visual order.</summary>
        internal int Order { get; } = order;

        /// <summary>Gets the targets represented by the entry.</summary>
        internal List<IInputElement> Targets { get; } = targets;
    }

    /// <summary>Stores one weak active-descendant reference.</summary>
    private sealed class ActiveElement
    {
        /// <summary>Initializes a new instance of the <see cref="ActiveElement"/> class.</summary>
        internal ActiveElement()
        {
        }

        /// <summary>Gets the weak active target.</summary>
        internal WeakReference<IInputElement> Target { get; } = new(null!);
    }
}
