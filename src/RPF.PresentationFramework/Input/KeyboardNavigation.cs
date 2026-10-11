// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Input;

/// <summary>Provides attached properties and services for keyboard focus navigation.</summary>
public sealed partial class KeyboardNavigation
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
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender, OnKeyboardCuesChanged, CoerceKeyboardCues));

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
        return Current.Navigate(source, request, Keyboard.Modifiers, firstElement: null);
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
        return Current.PredictFocusedElement(source, direction);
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

    /// <summary>Selects a logical target for the modifiers of the key that asked for it.</summary>
    /// <param name="source">The navigation origin.</param>
    /// <param name="direction">The requested logical direction.</param>
    /// <param name="wrapped">Whether the request has already crossed a boundary.</param>
    /// <param name="modifiers">The modifier keys; Control selects Ctrl+Tab navigation.</param>
    /// <returns>The selected target, or null.</returns>
    private static IInputElement? SelectLogical(DependencyObject source, FocusNavigationDirection direction, bool wrapped, ModifierKeys modifiers)
    {
        var property = (modifiers & ModifierKeys.Control) != 0 ? ControlTabNavigationProperty : TabNavigationProperty;
        return SelectLogical(source, direction, wrapped, property);
    }

    /// <summary>Selects a target in stable tab-index and visual order.</summary>
    /// <param name="source">The navigation origin.</param>
    /// <param name="direction">The requested logical direction.</param>
    /// <param name="wrapped">Whether the request has already crossed a boundary.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <returns>The selected target, or null.</returns>
    private static IInputElement? SelectLogical(DependencyObject source, FocusNavigationDirection direction, bool wrapped, DependencyProperty property)
    {
        var sourceNode = GetNavigationNode(source);
        if (sourceNode is null)
        {
            return null;
        }

        var current = source as IInputElement;
        var backwards = direction is FocusNavigationDirection.Previous or FocusNavigationDirection.Last;
        if (direction is FocusNavigationDirection.First or FocusNavigationDirection.Last)
        {
            var descendants = BuildSequence(sourceNode, property, current, backwards, includeContainer: true);
            return SequenceEdge(descendants, backwards);
        }

        var root = RootNode(sourceNode);
        var boundary = FindRestrictingAncestor(sourceNode, property);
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
        DependencyObject root,
        DependencyObject? boundary,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool wrapped,
        List<IInputElement> sequence)
    {
        var skipped = FindAncestorWithMode(GetNavigationNode(current as DependencyObject), property, KeyboardNavigationMode.None);
        return skipped is not null
            ? SelectOutsideSubtree(root, sequence, skipped, backwards)
            : SelectAdjacent(sequence, current, backwards) ?? SelectLogicalEdge(root, boundary, property, current, backwards, wrapped, sequence);
    }

    /// <summary>Finds the nearest ancestor using one exact navigation mode.</summary>
    /// <param name="start">The starting visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="mode">The requested mode.</param>
    /// <returns>The matching ancestor, or null.</returns>
    private static DependencyObject? FindAncestorWithMode(DependencyObject? start, DependencyProperty property, KeyboardNavigationMode mode)
    {
        for (var current = start; current is not null; current = GetNavigationParent(current))
        {
            if (GetEffectiveMode(current, property) == mode)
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
    private static IInputElement? SelectOutsideSubtree(DependencyObject root, List<IInputElement> sequence, DependencyObject subtree, bool backwards)
    {
        var visuals = new List<DependencyObject>();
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
            var position = visuals.IndexOf(GetNavigationNode(candidate as DependencyObject)!);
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
    private static void CollectVisualOrder(DependencyObject visual, List<DependencyObject> result)
    {
        result.Add(visual);
        if (visual is Visual twoDimensional)
        {
            foreach (var child in twoDimensional.VisualChildren)
            {
                CollectVisualOrder(child, result);
            }
        }

        CollectSceneOrder(visual, result);
    }

    /// <summary>Checks whether a visual belongs to a subtree.</summary>
    /// <param name="visual">The candidate visual.</param>
    /// <param name="ancestor">The subtree root.</param>
    /// <returns>Whether the candidate is a descendant.</returns>
    private static bool IsDescendantOf(DependencyObject visual, DependencyObject ancestor)
    {
        for (var current = GetNavigationParent(visual); current is not null; current = GetNavigationParent(current))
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
        DependencyObject root,
        DependencyObject? boundary,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool wrapped,
        List<IInputElement> sequence)
    {
        var mode = boundary is null ? GetMode(root, property) : GetMode(boundary, property);
        if (mode == KeyboardNavigationMode.Cycle || boundary is null)
        {
            Current._passedLogicalEdge = mode != KeyboardNavigationMode.Cycle;
            return backwards ? sequence[^1] : sequence[0];
        }

        if (mode != KeyboardNavigationMode.Contained)
        {
            return SelectOuterEdge(root, property, current, backwards);
        }

        var contained = SelectContainedEdge(root, property, current, backwards, wrapped);
        Current._passedLogicalEdge = contained is not null;
        return contained;
    }

    /// <summary>Selects the root fallback used by an unwrapped Contained request.</summary>
    /// <param name="root">The navigation root.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether navigation moves backwards.</param>
    /// <param name="wrapped">Whether the request already crossed a boundary.</param>
    /// <returns>The fallback target, or null.</returns>
    private static IInputElement? SelectContainedEdge(
        DependencyObject root,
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
    private static IInputElement? SelectOuterEdge(DependencyObject root, DependencyProperty property, IInputElement? current, bool backwards)
    {
        var outer = BuildSequence(root, property, current, backwards, includeContainer: true);
        var outerIndex = IndexOf(outer, current);
        var next = backwards ? outerIndex - 1 : outerIndex + 1;
        return (uint)next < (uint)outer.Count ? outer[next] : null;
    }

    /// <summary>Builds one logical navigation sequence using container boundaries.</summary>
    /// <param name="container">The sequence root.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the sequence is entered backwards.</param>
    /// <param name="includeContainer">Whether the container itself may be a target.</param>
    /// <returns>The ordered targets.</returns>
    private static List<IInputElement> BuildSequence(
        DependencyObject container,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        bool includeContainer)
    {
        var entries = new List<NavigationEntry>();
        var order = 0;
        if (includeContainer && GetCandidate(container) is { } element)
        {
            entries.Add(new(GetTabIndex(container), order, [element]));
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
        DependencyObject parent,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        List<NavigationEntry> entries,
        ref int order)
    {
        if (parent is Visual visual)
        {
            var hosted = visual is IContentHost host ? CollectHostedEntries(visual, host, property, current, backwards, entries, ref order) : null;
            foreach (var child in visual.VisualChildren)
            {
                if (hosted is null || !hosted.Contains(child))
                {
                    CollectLogicalChild(child, property, current, backwards, entries, ref order);
                }
            }
        }

        CollectLogicalSceneChildren(parent, property, current, backwards, entries, ref order);
    }

    /// <summary>Collects the stops of a content host in document order: the content elements that are tab stops, and the elements embedded in the content.</summary>
    /// <param name="parent">The visual that is the content host.</param>
    /// <param name="host">The content host.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <param name="entries">The collected entries.</param>
    /// <param name="order">The next stable visual order.</param>
    /// <returns>The embedded elements that were collected, which the walk of the visual children skips.</returns>
    private static List<Visual> CollectHostedEntries(
        Visual parent,
        IContentHost host,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        List<NavigationEntry> entries,
        ref int order)
    {
        List<Visual> embedded = [];
        foreach (var element in GetHostedElements(host))
        {
            if (element is ContentElement content)
            {
                if (IsContentStop(content))
                {
                    entries.Add(new(GetTabIndex(content), order, [content]));
                    order++;
                }
            }
            else if (element is UIElement { ParentVisual: { } owner } embeddedElement && ReferenceEquals(owner, parent))
            {
                embedded.Add(embeddedElement);
                CollectLogicalChild(embeddedElement, property, current, backwards, entries, ref order);
            }
        }

        return embedded;
    }

    /// <summary>Collects the entries of one visual child: the child as a stop, and what lies below it or in the group that it is.</summary>
    /// <param name="child">The visual child.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <param name="entries">The collected entries.</param>
    /// <param name="order">The next stable visual order.</param>
    private static void CollectLogicalChild(
        DependencyObject child,
        DependencyProperty property,
        IInputElement? current,
        bool backwards,
        List<NavigationEntry> entries,
        ref int order)
    {
        if (IsExcludedFromNavigation(child))
        {
            return;
        }

        if (child is Visual3D and not UIElement3D)
        {
            CollectLogicalEntries(child, property, current, backwards, entries, ref order);
            return;
        }

        var mode = GetEffectiveMode(child, property);
        if (mode == KeyboardNavigationMode.Continue)
        {
            if (GetCandidate(child) is { } candidate)
            {
                entries.Add(new(GetTabIndex(child), order, [candidate]));
                order++;
            }

            CollectLogicalEntries(child, property, current, backwards, entries, ref order);
            return;
        }

        var targets = GroupTargets(child, property, mode, current, backwards);
        if (targets.Count != 0)
        {
            entries.Add(new(GetTabIndex(child), order, targets));
            order++;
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
        DependencyObject group,
        DependencyProperty property,
        KeyboardNavigationMode mode,
        IInputElement? current,
        bool backwards)
    {
        var own = GetCandidate(group);
        if (mode == KeyboardNavigationMode.None)
        {
            return own is null ? [] : [own];
        }

        var inner = BuildSequence(group, property, current, backwards, includeContainer: own is not null);
        return mode != KeyboardNavigationMode.Once || inner.Count == 0
            ? inner
            : [SelectOnceTarget(group, property, inner, current, backwards)];
    }

    /// <summary>Selects the sole representative of a Once group.</summary>
    /// <param name="group">The Once group.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="inner">The eligible group targets.</param>
    /// <param name="current">The current focused element.</param>
    /// <param name="backwards">Whether the group is entered backwards.</param>
    /// <returns>The group representative.</returns>
    private static IInputElement SelectOnceTarget(DependencyObject group, DependencyProperty property, List<IInputElement> inner, IInputElement? current, bool backwards)
    {
        if (current is not null && IndexOf(inner, current) >= 0)
        {
            return current;
        }

        return TryGetRememberedTarget(group, property, inner) ?? (backwards ? inner[^1] : inner[0]);
    }

    /// <summary>Gets a still-valid remembered target for a Once group.</summary>
    /// <param name="group">The Once group.</param>
    /// <param name="property">The active navigation-mode property.</param>
    /// <param name="inner">The current eligible targets.</param>
    /// <returns>The remembered target, or null.</returns>
    private static IInputElement? TryGetRememberedTarget(DependencyObject group, DependencyProperty property, List<IInputElement> inner)
    {
        var remembered = GetActiveElement(group, property) as IInputElement;
        return IndexOf(inner, remembered) >= 0 ? remembered : null;
    }

    /// <summary>Finds the nearest restricting container.</summary>
    /// <param name="start">The starting visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The restricting container, or null.</returns>
    private static DependencyObject? FindRestrictingAncestor(DependencyObject start, DependencyProperty property)
    {
        for (var current = start; current is not null; current = GetNavigationParent(current))
        {
            if (GetMode(current, property) is KeyboardNavigationMode.Cycle or KeyboardNavigationMode.Contained)
            {
                return current;
            }
        }

        return null;
    }

    /// <summary>Finds the root of the visual tree of an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The root visual, or null when the element is not a visual.</returns>
    private static Visual? TopVisual(DependencyObject element) => ContainingVisual(element) is { } visual ? Root(visual) : null;

    /// <summary>Finds the visual root.</summary>
    /// <param name="visual">The starting visual.</param>
    /// <returns>The root visual.</returns>
    private static Visual Root(Visual visual)
    {
        while (visual.InputParentVisual is { } parent)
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
        IInputElement input => GetHostVisual(input),
        _ => null,
    };

    /// <summary>Checks whether an element is an eligible navigation stop.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether the element is eligible.</returns>
    private static bool IsCandidate(UIElement element) => GetIsTabStop(element) && Keyboard.CanFocus(element) && element is not RichTextBox { PageSelection: not null };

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
    private static bool IsWithin(IInputElement target, DependencyObject? focused)
    {
        var targetNode = GetNavigationNode(target as DependencyObject);
        for (var current = focused; current is not null; current = GetNavigationParent(current))
        {
            if (ReferenceEquals(current, targetNode))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets one validated navigation mode.</summary>
    /// <param name="element">The property owner.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The current mode.</returns>
    private static KeyboardNavigationMode GetMode(DependencyObject element, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (KeyboardNavigationMode)element.GetValue(property)!;
    }

    /// <summary>Gets the navigation mode that the tab order walk uses for a visual: a page column of a flow document viewer never closes its links off.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="property">The navigation-mode property.</param>
    /// <returns>The mode.</returns>
    private static KeyboardNavigationMode GetEffectiveMode(DependencyObject visual, DependencyProperty property) =>
        visual is RichTextBox { PageSelection: not null } ? KeyboardNavigationMode.Continue : GetMode(visual, property);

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
}
