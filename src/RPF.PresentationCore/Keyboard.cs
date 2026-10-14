// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Tracks keyboard focus on the current UI thread.</summary>
public static class Keyboard
{
    /// <summary>Stores the focused element for each UI thread.</summary>
    [ThreadStatic]
    private static UIElement? _focusedElement;

    /// <summary>Distinguishes a focus request from requests made by its callbacks.</summary>
    [ThreadStatic]
    private static ulong _focusGeneration;

    /// <summary>Blocks a removed subtree only during its active detach callbacks.</summary>
    [ThreadStatic]
    private static DetachedFocusScope? _detachedFocusScope;

    /// <summary>Stores the most recent modifiers delivered on each UI thread.</summary>
    [ThreadStatic]
    private static ModifierKeys _modifiers;

    /// <summary>Gets the element with keyboard focus.</summary>
    public static UIElement? FocusedElement => _focusedElement;

    /// <summary>Gets the modifiers held during the latest keyboard input.</summary>
    public static ModifierKeys Modifiers => _modifiers;

    /// <summary>Moves keyboard focus to an element, or clears focus.</summary>
    /// <param name="element">The new focused element.</param>
    /// <returns>The focused element after the request.</returns>
    public static UIElement? Focus(UIElement? element)
    {
        element?.VerifyAccess();
        _focusedElement?.VerifyAccess();
        if (element is not null && !CanFocus(element))
        {
            return _focusedElement;
        }

        if (ReferenceEquals(_focusedElement, element))
        {
            return _focusedElement;
        }

        var previous = _focusedElement;
        var generation = ++_focusGeneration;
        _focusedElement = element;
        Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        NotifyFocus(previous, false, generation, ref failure);
        CompleteFocusRequest(element, generation, ref failure);
        ClearIneligibleFocus(ref failure);
        failure?.Throw();
        return _focusedElement;
    }

    /// <summary>Updates the modifiers before delivering input.</summary>
    /// <param name="modifiers">The current input modifiers.</param>
    internal static void UpdateModifiers(ModifierKeys modifiers) => _modifiers = modifiers;

    /// <summary>Checks focus eligibility through enabled visual ancestors.</summary>
    /// <param name="element">The candidate element.</param>
    /// <returns>Whether it can receive keyboard focus.</returns>
    internal static bool CanFocus(UIElement element)
    {
        if (!element.Focusable)
        {
            return false;
        }

        for (Media.Visual? current = element; current is not null; current = current.VisualParent)
        {
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }

            if (IsDetachedFocusSuppressed(current))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Prevents detach callbacks from restoring focus to a still-removed subtree.</summary>
    /// <param name="root">The root that has just lost its visual parent.</param>
    /// <returns>The scope that restores the previous detach context on disposal.</returns>
    internal static IDisposable BeginDetachedFocusCancellation(UIElement root)
    {
        root.VerifyAccess();
        var scope = new DetachedFocusScope(root, _detachedFocusScope);
        _detachedFocusScope = scope;
        return scope;
    }

    /// <summary>Checks whether an ancestor remains removed within an active cleanup scope.</summary>
    /// <param name="element">The candidate ancestor.</param>
    /// <returns>Whether detach cleanup currently excludes this ancestor.</returns>
    private static bool IsDetachedFocusSuppressed(Media.Visual element)
    {
        for (var scope = _detachedFocusScope; scope is not null; scope = scope.Previous)
        {
            if (ReferenceEquals(scope.Root, element) && scope.Root.VisualParent is null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Updates the element and delivers a focus notification.</summary>
    /// <param name="element">The affected element.</param>
    /// <param name="focused">The new focus state.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <param name="failure">The first callback failure, preserved through cleanup.</param>
    private static void NotifyFocus(UIElement? element, bool focused, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (element is null)
        {
            return;
        }

        if (element.IsKeyboardFocused == focused || !IsCurrentNotification(element, focused, generation))
        {
            return;
        }

        try
        {
            element.SetValue(UIElement.IsKeyboardFocusedProperty, focused);
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }

        if (!CanContinueNotification(element, focused, generation))
        {
            return;
        }

        try
        {
            element.RaiseEvent(new(focused ? UIElement.GotKeyboardFocusEvent : UIElement.LostKeyboardFocusEvent));
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }

        if (!CanContinueNotification(element, focused, generation))
        {
            return;
        }

        try
        {
            element.InvalidateVisual();
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }
    }

    /// <summary>Acquires the requested focus only when loss callbacks preserved the request.</summary>
    /// <param name="element">The requested focus target.</param>
    /// <param name="generation">The request that owns the transition.</param>
    /// <param name="failure">The first callback failure.</param>
    private static void CompleteFocusRequest(UIElement? element, ulong generation, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (_focusGeneration != generation || !ReferenceEquals(_focusedElement, element))
        {
            return;
        }

        if (element is not null && !CanFocus(element))
        {
            return;
        }

        NotifyFocus(element, true, generation, ref failure);
    }

    /// <summary>Clears a still-current target invalidated by any focus callback.</summary>
    /// <param name="failure">The first callback failure, retained through cleanup.</param>
    private static void ClearIneligibleFocus(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        var current = _focusedElement;
        if (current is null || CanFocus(current) || !ReferenceEquals(_focusedElement, current))
        {
            return;
        }

        try
        {
            _ = Focus(null);
        }
        catch (Exception exception)
        {
            PreserveFailure(exception, ref failure);
        }
    }

    /// <summary>Rechecks both the selected target and its committed property after callbacks.</summary>
    /// <param name="element">The element receiving focus notification.</param>
    /// <param name="focused">Whether it is acquiring focus.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <returns>Whether another notification phase is still valid.</returns>
    private static bool CanContinueNotification(UIElement element, bool focused, ulong generation) =>
        IsCurrentNotification(element, focused, generation) && element.IsKeyboardFocused == focused && (!focused || CanFocus(element));

    /// <summary>Keeps the first exception while allowing later state cleanup to finish.</summary>
    /// <param name="exception">The most recent callback failure.</param>
    /// <param name="failure">The first captured callback failure.</param>
    private static void PreserveFailure(Exception exception, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure) =>
        failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);

    /// <summary>Checks that callbacks have not replaced or reversed this transition.</summary>
    /// <param name="element">The element receiving the notification.</param>
    /// <param name="focused">Whether the element is acquiring focus.</param>
    /// <param name="generation">The request that owns the notification.</param>
    /// <returns>Whether this request still owns the element's focus change.</returns>
    private static bool IsCurrentNotification(UIElement element, bool focused, ulong generation) =>
        _focusGeneration == generation && ReferenceEquals(_focusedElement, element) == focused;

    /// <summary>Retains one removed subtree while its synchronous cleanup callbacks run.</summary>
    /// <param name="root">The subtree being detached.</param>
    /// <param name="previous">The enclosing detach cleanup, if any.</param>
    private sealed class DetachedFocusScope(UIElement root, DetachedFocusScope? previous) : IDisposable
    {
        /// <summary>Gets the removed subtree.</summary>
        internal UIElement Root { get; } = root;

        /// <summary>Gets the enclosing cleanup scope.</summary>
        internal DetachedFocusScope? Previous { get; } = previous;

        /// <inheritdoc/>
        public void Dispose()
        {
            if (!ReferenceEquals(_detachedFocusScope, this))
            {
                return;
            }

            _detachedFocusScope = Previous;
        }
    }
}
