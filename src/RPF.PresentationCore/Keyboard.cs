// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

/// <summary>Tracks keyboard focus on the current UI thread.</summary>
public static class Keyboard
{
    /// <summary>Identifies the attached keyboard press event.</summary>
#nullable disable annotations
    public static readonly RoutedEvent KeyDownEvent = EventManager.RegisterRoutedEvent("KeyDown", RoutingStrategy.Bubble, typeof(KeyEventHandler), typeof(Keyboard));

    /// <summary>Identifies the attached keyboard release event.</summary>
    public static readonly RoutedEvent KeyUpEvent = EventManager.RegisterRoutedEvent("KeyUp", RoutingStrategy.Bubble, typeof(KeyEventHandler), typeof(Keyboard));
#nullable restore annotations

    /// <summary>Stores the focused element for each UI thread.</summary>
    [ThreadStatic]
    private static UIElement? _focusedElement;

    /// <summary>Distinguishes a focus request from requests made by its callbacks.</summary>
    [ThreadStatic]
    private static ulong _focusGeneration;

    /// <summary>Blocks a removed subtree only during its active detach callbacks.</summary>
    [ThreadStatic]
    private static List<ScopeFrame>? _detachedFocusFrames;

    /// <summary>Distinguishes reused stack positions from previously disposed scope copies.</summary>
    [ThreadStatic]
    private static ulong _detachedScopeGeneration;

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
    internal static DetachedFocusScope BeginDetachedFocusCancellation(UIElement root)
    {
        root.VerifyAccess();
        var frames = _detachedFocusFrames ??= [];
        var depth = frames.Count;
        var generation = ++_detachedScopeGeneration;
        frames.Add(new(root, generation));
        return new(depth, generation, Environment.CurrentManagedThreadId);
    }

    /// <summary>Checks whether an ancestor remains removed within an active cleanup scope.</summary>
    /// <param name="element">The candidate ancestor.</param>
    /// <returns>Whether detach cleanup currently excludes this ancestor.</returns>
    private static bool IsDetachedFocusSuppressed(Media.Visual element)
    {
        var frames = _detachedFocusFrames;
        if (frames is null)
        {
            return false;
        }

        for (var index = frames.Count - 1; index >= 0; index--)
        {
            var root = frames[index].Root;
            if (ReferenceEquals(root, element) && root.VisualParent is null)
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

    /// <summary>Identifies one cleanup frame without allocating or retaining its visual root.</summary>
    internal readonly record struct DetachedFocusScope : IDisposable
    {
        /// <summary>The insertion stamp distinguishing reused stack positions.</summary>
        private readonly ulong _generation;

        /// <summary>The position of this scope's frame.</summary>
        private readonly int _depth;

        /// <summary>The managed thread that owns this scope's frame stack.</summary>
        private readonly int _ownerThread;

        /// <summary>Initializes a new instance of the <see cref="DetachedFocusScope"/> struct.</summary>
        /// <param name="depth">The position of this scope's frame.</param>
        /// <param name="generation">The unique stamp assigned to this stack insertion.</param>
        /// <param name="ownerThread">The thread whose frame stack owns this token.</param>
        internal DetachedFocusScope(int depth, ulong generation, int ownerThread)
        {
            _generation = generation;
            _depth = depth;
            _ownerThread = ownerThread;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_ownerThread != Environment.CurrentManagedThreadId)
            {
                return;
            }

            var frames = _detachedFocusFrames;
            if (frames is null || frames.Count != _depth + 1)
            {
                return;
            }

            if (frames[_depth].Generation != _generation)
            {
                return;
            }

            // List clears the removed slot because ScopeFrame contains a root
            // reference. Keeping capacity warm cannot retain a removed subtree.
            frames.RemoveAt(_depth);
        }
    }

    /// <summary>Retains a removed subtree only while its cleanup frame is active.</summary>
    /// <param name="Root">The root whose focus is temporarily excluded while removed.</param>
    /// <param name="Generation">The insertion stamp distinguishing reused stack positions.</param>
    private readonly record struct ScopeFrame(UIElement Root, ulong Generation);
}
