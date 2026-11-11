// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Coordinates logical focus independently for each focus scope.</summary>
public static class FocusManager
{
    /// <summary>Identifies the bubbling logical-focus acquisition event.</summary>
    public static readonly RoutedEvent GotFocusEvent = EventManager.RegisterRoutedEvent(
        "GotFocus",
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(FocusManager));

    /// <summary>Identifies the bubbling logical-focus loss event.</summary>
    public static readonly RoutedEvent LostFocusEvent = EventManager.RegisterRoutedEvent(
        "LostFocus",
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(FocusManager));

    /// <summary>Identifies the element remembered by one logical focus scope.</summary>
    public static readonly DependencyProperty FocusedElementProperty = DependencyProperty.RegisterAttached(
        "FocusedElement",
        typeof(IInputElement),
        typeof(FocusManager),
        new(null, OnFocusedElementChanged));

    /// <summary>Identifies whether an object starts an independent logical focus scope.</summary>
    public static readonly DependencyProperty IsFocusScopeProperty = DependencyProperty.RegisterAttached(
        "IsFocusScope",
        typeof(bool),
        typeof(FocusManager),
        new(false));

    /// <summary>Tracks callback-owned scope changes without retaining completed scopes.</summary>
    [ThreadStatic]
    private static HashSet<DependencyObject>? _changingScopes;

    /// <summary>Tracks the active ancestry root when no explicit focus scope exists.</summary>
    [ThreadStatic]
    private static DependencyObject? _implicitFocusScope;

    /// <summary>Adds a handler for logical focus acquisition.</summary>
    /// <param name="element">The routed-event owner.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddGotFocusHandler(DependencyObject element, RoutedEventHandler handler) => AddHandler(element, GotFocusEvent, handler);

    /// <summary>Removes a handler for logical focus acquisition.</summary>
    /// <param name="element">The routed-event owner.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveGotFocusHandler(DependencyObject element, RoutedEventHandler handler) => RemoveHandler(element, GotFocusEvent, handler);

    /// <summary>Adds a handler for logical focus loss.</summary>
    /// <param name="element">The routed-event owner.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddLostFocusHandler(DependencyObject element, RoutedEventHandler handler) => AddHandler(element, LostFocusEvent, handler);

    /// <summary>Removes a handler for logical focus loss.</summary>
    /// <param name="element">The routed-event owner.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveLostFocusHandler(DependencyObject element, RoutedEventHandler handler) => RemoveHandler(element, LostFocusEvent, handler);

    /// <summary>Gets the element remembered by one focus scope.</summary>
    /// <param name="element">The scope object.</param>
    /// <returns>The remembered element, or null.</returns>
#nullable disable annotations
    public static IInputElement GetFocusedElement(DependencyObject element)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        return (IInputElement?)element.GetValue(FocusedElementProperty)!;
    }

    /// <summary>Sets the element remembered by one focus scope.</summary>
    /// <param name="element">The scope object.</param>
    /// <param name="value">The element to remember, or null.</param>
#nullable disable annotations
    public static void SetFocusedElement(DependencyObject element, IInputElement value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FocusedElementProperty, value);
    }

    /// <summary>Gets whether an object starts an independent focus scope.</summary>
    /// <param name="element">The object to inspect.</param>
    /// <returns>Whether the object is a focus scope.</returns>
    public static bool GetIsFocusScope(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsFocusScopeProperty)!;
    }

    /// <summary>Sets whether an object starts an independent focus scope.</summary>
    /// <param name="element">The object to update.</param>
    /// <param name="value">Whether the object is a focus scope.</param>
    public static void SetIsFocusScope(DependencyObject element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsFocusScopeProperty, value);
    }

    /// <summary>Finds the nearest explicit logical focus scope, or the ancestry root as an implicit scope.</summary>
    /// <param name="element">The element whose scope is required.</param>
    /// <returns>The nearest scope.</returns>
    public static DependencyObject GetFocusScope(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.VerifyAccess();
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        var current = element;
        while (true)
        {
            current.VerifyAccess();
            if (!visited.Add(current))
            {
                throw new InvalidOperationException("The logical focus ancestry contains a cycle.");
            }

            if (GetIsFocusScope(current))
            {
                return current;
            }

            var parent = GetParent(current);
            if (parent is null)
            {
                return current;
            }

            current = parent;
        }
    }

    /// <summary>Synchronizes the nearest scope after a keyboard-focus request survives all callbacks.</summary>
    /// <param name="element">The acquired keyboard-focus target.</param>
    internal static void SynchronizeKeyboardFocus(IInputElement element)
    {
        var target = (DependencyObject)element;
        var scope = GetFocusScope(target);
        if (!GetIsFocusScope(scope))
        {
            if (!ReferenceEquals(_implicitFocusScope, scope) && _implicitFocusScope is { } previous)
            {
                SetFocusedElement(previous, null!);
            }

            _implicitFocusScope = scope;
        }

        if (ReferenceEquals(GetFocusedElement(scope), element))
        {
            return;
        }

        SetFocusedElement(scope, element);
    }

    /// <summary>Resolves the valid remembered descendant used when a focus scope itself is requested.</summary>
    /// <param name="element">The requested input element.</param>
    /// <returns>The remembered target, or the original element.</returns>
    internal static IInputElement ResolveFocusTarget(IInputElement element)
    {
        if (element is not DependencyObject dependencyObject || !GetIsFocusScope(dependencyObject))
        {
            return element;
        }

        var remembered = GetFocusedElement(dependencyObject);
        return remembered is not null && !ReferenceEquals(remembered, element) && IsRestorable(dependencyObject, remembered)
            ? remembered
            : element;
    }

    /// <summary>Records a logical target when keyboard focus cannot be acquired and the scope is still empty.</summary>
    /// <param name="element">The requested target.</param>
    internal static void RememberUnacquiredFocus(IInputElement element)
    {
        var scope = GetFocusScope((DependencyObject)element);
        if (GetFocusedElement(scope) is not null)
        {
            return;
        }

        SetFocusedElement(scope, element);
    }

    /// <summary>Clears logical focus whose target became ineligible for keyboard focus.</summary>
    /// <param name="element">The invalidated keyboard-focus target.</param>
    internal static void ClearInvalidatedFocus(IInputElement element)
    {
        if (_implicitFocusScope is { } implicitScope && ReferenceEquals(GetFocusedElement(implicitScope), element))
        {
            SetFocusedElement(implicitScope, null!);
            _implicitFocusScope = null;
            return;
        }

        var scope = GetFocusScope((DependencyObject)element);
        if (!ReferenceEquals(GetFocusedElement(scope), element))
        {
            return;
        }

        SetFocusedElement(scope, null!);
    }

    /// <summary>Publishes logical state and follows compatible explicit logical selection with keyboard focus.</summary>
    /// <param name="scope">The changed scope.</param>
    /// <param name="args">The effective property change.</param>
    private static void OnFocusedElementChanged(DependencyObject scope, DependencyPropertyChangedEventArgs args)
    {
        scope.VerifyAccess();
        var changing = _changingScopes ??= [with(comparer: ReferenceEqualityComparer.Instance)];
        if (!changing.Add(scope))
        {
            return;
        }

        try
        {
            var previous = args.OldValue as IInputElement;
            var current = args.NewValue as IInputElement;
            SetLogicalFocus(previous, false);
            if (!ReferenceEquals(scope.GetValue(FocusedElementProperty), current))
            {
                return;
            }

            SetLogicalFocus(current, true);
            if (current is null || !ReferenceEquals(scope.GetValue(FocusedElementProperty), current))
            {
                return;
            }

            var keyboardBefore = Keyboard.FocusedElement;
            if (ReferenceEquals(keyboardBefore, current) || !Keyboard.CanFocus(current) || !SharesRoot(keyboardBefore, current))
            {
                return;
            }

            _ = Keyboard.Focus(current);
        }
        finally
        {
            _ = changing.Remove(scope);
        }
    }

    /// <summary>Publishes the shared read-only logical-focus state.</summary>
    /// <param name="element">The affected input element.</param>
    /// <param name="focused">The new logical-focus state.</param>
    private static void SetLogicalFocus(IInputElement? element, bool focused)
    {
        if (element is UIElement visual)
        {
            visual.UpdateLogicalFocused(focused);
        }
        else if (element is ContentElement content)
        {
            content.UpdateLogicalFocused(focused);
        }
        else if (element is UIElement3D visual3D)
        {
            visual3D.UpdateLogicalFocused(focused);
        }
    }

    /// <summary>Checks remembered-target ancestry and keyboard eligibility.</summary>
    /// <param name="scope">The scope attempting restoration.</param>
    /// <param name="element">The remembered target.</param>
    /// <returns>Whether the target remains eligible below the scope.</returns>
    private static bool IsRestorable(DependencyObject scope, IInputElement element)
    {
        if (!Keyboard.CanFocus(element))
        {
            return false;
        }

        var current = (DependencyObject)element;
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        while (visited.Add(current))
        {
            if (ReferenceEquals(current, scope))
            {
                return true;
            }

            var parent = GetParent(current);
            if (parent is null)
            {
                break;
            }

            current = parent;
        }

        return false;
    }

    /// <summary>Checks actual root compatibility for keyboard focus follow-up.</summary>
    /// <param name="first">The existing keyboard-focus target.</param>
    /// <param name="second">The requested logical-focus target.</param>
    /// <returns>Whether both targets share a root, or no keyboard target exists.</returns>
    private static bool SharesRoot(IInputElement? first, IInputElement second) => first is null ||
        ReferenceEquals(Root((DependencyObject)first), Root((DependencyObject)second));

    /// <summary>Finds one element's actual logical-first root.</summary>
    /// <param name="element">The starting object.</param>
    /// <returns>The final reachable object.</returns>
    private static DependencyObject Root(DependencyObject element)
    {
        var current = element;
        var visited = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        while (visited.Add(current) && GetParent(current) is { } parent)
        {
            current = parent;
        }

        return current;
    }

    /// <summary>Reads content ownership first, then framework logical or visual ancestry.</summary>
    /// <param name="element">The current object.</param>
    /// <returns>The next ancestor, or null.</returns>
    private static DependencyObject? GetParent(DependencyObject element) => element switch
    {
        ContentElement content => ContentOperations.GetParent(content) ?? Media.Visual.GetParentContext(element),
        UIElement3D visual3D => visual3D.GetUIParentCore(),
        _ => Media.Visual.GetParentContext(element),
    };

    /// <summary>Adds one attached routed-event handler to a supported input element.</summary>
    /// <param name="element">The target object.</param>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, RoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is IInputElement input)
        {
            input.AddHandler(routedEvent, handler);
            return;
        }

        throw new ArgumentException("Logical focus handlers require an input element.", nameof(element));
    }

    /// <summary>Removes one attached routed-event handler from a supported input element.</summary>
    /// <param name="element">The target object.</param>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, RoutedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(handler);
        if (element is IInputElement input)
        {
            input.RemoveHandler(routedEvent, handler);
            return;
        }

        throw new ArgumentException("Logical focus handlers require an input element.", nameof(element));
    }
}
