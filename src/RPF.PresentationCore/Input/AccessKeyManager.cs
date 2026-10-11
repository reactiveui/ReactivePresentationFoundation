// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Input;

/// <summary>
/// Registers access keys for input elements and invokes the element an access key targets when the key is typed, as WPF does: a typed
/// character that no element handled, Enter and Escape are matched against the elements registered for them in the scope of the element
/// that received the input.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2451", Justification = "WPF declares AccessKeyManager as a sealed class with no accessible constructor, not as a static class.")]
public sealed class AccessKeyManager
{
    /// <summary>Identifies the routed event raised when an access key is pressed.</summary>
    public static readonly RoutedEvent AccessKeyPressedEvent = EventManager.RegisterRoutedEvent(
        "AccessKeyPressed",
        RoutingStrategy.Bubble,
        typeof(AccessKeyPressedEventHandler),
        typeof(AccessKeyManager));

    /// <summary>The access key manager of each UI thread.</summary>
    [ThreadStatic]
    private static AccessKeyManager? _current;

    /// <summary>The elements registered for each normalized key, held weakly as in WPF.</summary>
    private readonly Dictionary<string, List<WeakReference<IInputElement>>> _keyToElements = [with(comparer: StringComparer.Ordinal)];

    /// <summary>Initializes a new instance of the <see cref="AccessKeyManager"/> class and observes the input of its thread.</summary>
    private AccessKeyManager() => InputManager.Current.PostProcessInput += PostProcessInput;

    /// <summary>The result of offering a key to the targets that match it.</summary>
    private enum ProcessKeyResult
    {
        /// <summary>No enabled target matched.</summary>
        NoMatch,

        /// <summary>A target was invoked and other targets match the same key.</summary>
        MoreMatches,

        /// <summary>The last target that matches the key was invoked.</summary>
        LastMatch,
    }

    /// <summary>Gets the access key manager of the current thread.</summary>
    private static AccessKeyManager Current => _current ??= new();

    /// <summary>Adds a handler for the access-key event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(AccessKeyPressedEvent, handler);
    }

    /// <summary>Removes a handler for the access-key event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveAccessKeyPressedHandler(DependencyObject element, AccessKeyPressedEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(AccessKeyPressedEvent, handler);
    }

    /// <summary>Reports whether an element is registered for an access key in a scope.</summary>
    /// <param name="scope">The scope to search, or null for the scope of the active window.</param>
    /// <param name="key">The access key.</param>
    /// <returns>Whether at least one enabled, visible element registered for the key resolves to a target in the scope.</returns>
    public static bool IsKeyRegistered(object scope, string key)
    {
        key = NormalizeKey(key);
        var targets = Current.GetTargetsForScope(scope, key, null, default);
        return targets is { Count: > 0 };
    }

    /// <summary>Invokes the target of an access key in a scope.</summary>
    /// <param name="scope">The scope to search, or null for the scope of the active window.</param>
    /// <param name="key">The pressed access key.</param>
    /// <param name="isMultiple">Whether the key is known to match elsewhere as well, which makes the target only take focus.</param>
    /// <returns>Whether other targets match the same key after the one that was invoked.</returns>
    public static bool ProcessKey(object scope, string key, bool isMultiple)
    {
        key = NormalizeKey(key);
        return Current.ProcessKeyForScope(scope, key, isMultiple, userInitiated: false) == ProcessKeyResult.MoreMatches;
    }

    /// <summary>Registers an element for an access key.</summary>
    /// <param name="key">The access key, a single text element.</param>
    /// <param name="element">The element to register.</param>
    public static void Register(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        key = NormalizeKey(key);
        var manager = Current;
        lock (manager._keyToElements)
        {
            if (!manager._keyToElements.TryGetValue(key, out var elements))
            {
                elements = [with(capacity: 1)];
                manager._keyToElements[key] = elements;
            }
            else
            {
                PurgeDead(elements, null);
            }

            elements.Add(new(element));
        }
    }

    /// <summary>Removes an element's registration for an access key.</summary>
    /// <param name="key">The access key, a single text element.</param>
    /// <param name="element">The element to unregister.</param>
    public static void Unregister(string key, IInputElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        key = NormalizeKey(key);
        var manager = Current;
        lock (manager._keyToElements)
        {
            if (manager._keyToElements.TryGetValue(key, out var elements))
            {
                PurgeDead(elements, element);
                if (elements.Count == 0)
                {
                    _ = manager._keyToElements.Remove(key);
                }
            }
        }
    }

    /// <summary>Gets the key an element is targeted by, for automation, as WPF's internal accessor does.</summary>
    /// <param name="element">The element whose access key is requested.</param>
    /// <returns>The access key, or an empty string when no registered element targets the element.</returns>
    internal static string GetAccessKeyCharacter(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var manager = Current;
        List<KeyValuePair<string, IInputElement>> candidates = [];
        lock (manager._keyToElements)
        {
            foreach (var entry in manager._keyToElements)
            {
                foreach (var reference in entry.Value)
                {
                    if (reference.TryGetTarget(out var registered))
                    {
                        candidates.Add(new(entry.Key, registered));
                    }
                }
            }
        }

        foreach (var candidate in candidates)
        {
            var args = new AccessKeyPressedEventArgs();
            candidate.Value.RaiseEvent(args);
            if (ReferenceEquals(args.Target, element))
            {
                return candidate.Key;
            }
        }

        return string.Empty;
    }

    /// <summary>Normalizes a key to the upper-case form of its single text element.</summary>
    /// <param name="key">The key.</param>
    /// <returns>The normalized key.</returns>
    /// <exception cref="ArgumentException"><paramref name="key"/> is not exactly one text element.</exception>
    private static string NormalizeKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var first = StringInfo.GetNextTextElement(key);
        if (!string.Equals(key, first, StringComparison.Ordinal))
        {
            throw new ArgumentException("The access key must be a single Unicode character.", nameof(key));
        }

        return first.ToUpperInvariant();
    }

    /// <summary>Removes collected registrations and, when given, the registrations of one element.</summary>
    /// <param name="elements">The registrations of a key.</param>
    /// <param name="elementToRemove">The element to remove, or null.</param>
    private static void PurgeDead(List<WeakReference<IInputElement>> elements, IInputElement? elementToRemove)
    {
        for (var index = 0; index < elements.Count;)
        {
            if (!elements[index].TryGetTarget(out var element) || ReferenceEquals(element, elementToRemove))
            {
                elements.RemoveAt(index);
                continue;
            }

            index++;
        }
    }

    /// <summary>Copies the live registrations of a key and removes the collected ones.</summary>
    /// <param name="elements">The registrations, or null.</param>
    /// <returns>The live elements, or null when the key has no registrations.</returns>
    private static List<IInputElement>? CopyAndPurgeDead(List<WeakReference<IInputElement>>? elements)
    {
        if (elements is null)
        {
            return null;
        }

        var copy = new List<IInputElement>(elements.Count);
        for (var index = 0; index < elements.Count;)
        {
            if (!elements[index].TryGetTarget(out var element))
            {
                elements.RemoveAt(index);
                continue;
            }

            copy.Add(element);
            index++;
        }

        return copy;
    }

    /// <summary>Gets the presentation source of the window that has keyboard focus, which stands in for WPF's active window.</summary>
    /// <returns>The scope of the focused element, or null when nothing has focus.</returns>
    private static object? GetActiveSource() => Keyboard.FocusedElement is { } focused ? GetSourceForElement(focused) : null;

    /// <summary>
    /// Gets the default scope of an element: the presentation source that presents it, as in WPF. An element that no source presents
    /// (a tree that is not shown) uses the root of its visual tree instead, so access keys also work in such trees.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns>The scope, or null when the element has no visual host.</returns>
    private static object? GetSourceForElement(IInputElement element)
    {
        if (Keyboard.GetContainingVisual(element) is not { } visual)
        {
            return null;
        }

        if (PresentationSource.FromVisual(visual) is { } source)
        {
            return source;
        }

        var root = visual;
        while (root.ParentVisual is { } parent)
        {
            root = parent;
        }

        return root;
    }

    /// <summary>Reports whether an element can be the target of an access key: it and its ancestors are visible and it is enabled.</summary>
    /// <param name="element">The registered element.</param>
    /// <returns>Whether the element is targetable.</returns>
    private static bool IsTargetable(IInputElement element)
    {
        if (Keyboard.GetContainingVisual(element) is not { } visual)
        {
            return false;
        }

        UIElement? containing = null;
        for (Visual? current = visual; current is not null; current = current.ParentVisual)
        {
            if (current is UIElement uiElement)
            {
                containing ??= uiElement;
                if (uiElement.Visibility != Visibility.Visible)
                {
                    return false;
                }
            }
        }

        return containing is { IsEnabled: true };
    }

    /// <summary>Raises the access-key query on an element to find the target and scope it declares.</summary>
    /// <param name="element">The element, or null for the active window.</param>
    /// <param name="key">The key.</param>
    /// <returns>The scope and target.</returns>
    private static AccessKeyInformation GetInfoForElement(IInputElement? element, string key)
    {
        if (element is null)
        {
            return new(GetActiveSource(), null);
        }

        var args = new AccessKeyPressedEventArgs(key);
        element.RaiseEvent(args);
        return new(args.Scope ?? GetSourceForElement(element), args.Target);
    }

    /// <summary>Requires the element to receive input events.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }

    /// <summary>
    /// Invokes one of the targets of a key: the first enabled one, or the one after the target that has focus, so repeated presses cycle
    /// through the targets as in WPF.
    /// </summary>
    /// <param name="targets">The targets.</param>
    /// <param name="key">The key.</param>
    /// <param name="existsElsewhere">Whether the key is known to match elsewhere.</param>
    /// <param name="userInitiated">Whether the key comes from user input.</param>
    /// <returns>The result.</returns>
    private static ProcessKeyResult ProcessKey(List<UIElement>? targets, string key, bool existsElsewhere, bool userInitiated)
    {
        if (targets is null)
        {
            return ProcessKeyResult.NoMatch;
        }

        var oneElement = true;
        UIElement? invoke = null;
        var lastWasAccessed = false;
        var chosenIndex = 0;
        for (var index = 0; index < targets.Count; index++)
        {
            var target = targets[index];
            if (!target.IsEnabled)
            {
                continue;
            }

            if (invoke is null)
            {
                invoke = target;
                chosenIndex = index;
            }
            else
            {
                if (lastWasAccessed)
                {
                    invoke = target;
                    chosenIndex = index;
                }

                oneElement = false;
            }

            lastWasAccessed = target.HasEffectiveKeyboardFocus;
        }

        if (invoke is null)
        {
            return ProcessKeyResult.NoMatch;
        }

        var args = new AccessKeyEventArgs(key, !oneElement || existsElsewhere, userInitiated);
        try
        {
            invoke.InvokeAccessKey(args);
        }
        finally
        {
            args.ClearUserInitiated();
        }

        return chosenIndex == targets.Count - 1 ? ProcessKeyResult.LastMatch : ProcessKeyResult.MoreMatches;
    }

    /// <summary>Reports whether the default scope of a window, its presentation source, ignores keys typed without Alt, as the compatibility preference asks.</summary>
    /// <param name="scope">The scope.</param>
    /// <returns>Whether the keys of the scope are ignored.</returns>
    private static bool IsSuppressedWithoutAlt(object scope) => CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope &&
        scope is PresentationSource && (Keyboard.Modifiers & ModifierKeys.Alt) != ModifierKeys.Alt;

    /// <summary>Gets the target a registered element resolves to when it is targetable and its scope is the given scope.</summary>
    /// <param name="element">The registered element.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="key">The key.</param>
    /// <returns>The target, or null.</returns>
    private static UIElement? GetTargetInScope(IInputElement element, object scope, string key)
    {
        if ((element is DependencyObject owned && !owned.CheckAccess()) || !IsTargetable(element))
        {
            return null;
        }

        var info = GetInfoForElement(element, key);
        return ReferenceEquals(scope, info.Scope) ? info.Target : null;
    }

    /// <summary>Offers unhandled key and text input to the access keys after it has been routed.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The processed input.</param>
    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        var input = e.StagingItem.Input;
        if (input.Handled)
        {
            return;
        }

        if (ReferenceEquals(input.RoutedEvent, Keyboard.KeyDownEvent))
        {
            OnKeyDown((KeyEventArgs)input);
        }
        else if (ReferenceEquals(input.RoutedEvent, TextCompositionManager.TextInputEvent))
        {
            OnText((TextCompositionEventArgs)input);
        }
    }

    /// <summary>Offers Enter and Escape to the elements registered for them, which are the default and cancel buttons.</summary>
    /// <param name="e">The key event.</param>
    private void OnKeyDown(KeyEventArgs e)
    {
        var text = e.Key switch
        {
            Key.Enter => "\r",
            Key.Escape => "\u001B",
            _ => null,
        };
        Offer(e, text);
    }

    /// <summary>Offers typed text, or the system text of an Alt combination, to the access keys.</summary>
    /// <param name="e">The text event.</param>
    private void OnText(TextCompositionEventArgs e)
    {
        Offer(e, string.IsNullOrEmpty(e.Text) ? e.SystemText : e.Text);
    }

    /// <summary>Offers the key of an input to the access keys and handles the input when a target was invoked.</summary>
    /// <param name="e">The input.</param>
    /// <param name="text">The key, or null or empty when the input has none.</param>
    private void Offer(InputEventArgs e, string? text)
    {
        if (string.IsNullOrEmpty(text) || ProcessKeyForSender(e.OriginalSource, text, existsElsewhere: false, userInitiated: true) == ProcessKeyResult.NoMatch)
        {
            return;
        }

        e.Handled = true;
    }

    /// <summary>Offers a key to the targets in the scope of the element that received the input.</summary>
    /// <param name="sender">The element that received the input.</param>
    /// <param name="key">The key.</param>
    /// <param name="existsElsewhere">Whether the key is known to match elsewhere.</param>
    /// <param name="userInitiated">Whether the key comes from user input.</param>
    /// <returns>The result.</returns>
    private ProcessKeyResult ProcessKeyForSender(object? sender, string key, bool existsElsewhere, bool userInitiated)
    {
        key = key.ToUpperInvariant();
        var inputSender = sender as IInputElement;
        var senderInfo = GetInfoForElement(inputSender, key);
        var targets = GetTargetsForScope(senderInfo.Scope, key, inputSender, senderInfo);
        return ProcessKey(targets, key, existsElsewhere, userInitiated);
    }

    /// <summary>Offers a key to the targets in a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="key">The key.</param>
    /// <param name="existsElsewhere">Whether the key is known to match elsewhere.</param>
    /// <param name="userInitiated">Whether the key comes from user input.</param>
    /// <returns>The result.</returns>
    private ProcessKeyResult ProcessKeyForScope(object? scope, string key, bool existsElsewhere, bool userInitiated) =>
        ProcessKey(GetTargetsForScope(scope, key, null, default), key, existsElsewhere, userInitiated);

    /// <summary>Finds the targets of the elements registered for a key whose scope is the given scope.</summary>
    /// <param name="scope">The scope, or null for the active window.</param>
    /// <param name="key">The normalized key.</param>
    /// <param name="sender">The element that received the input, whose information is already known, or null.</param>
    /// <param name="senderInfo">The scope and target of the sender.</param>
    /// <returns>The targets, or null when there are none to consider.</returns>
    private List<UIElement>? GetTargetsForScope(object? scope, string key, IInputElement? sender, AccessKeyInformation senderInfo)
    {
        scope ??= GetActiveSource();
        if (scope is null || IsSuppressedWithoutAlt(scope))
        {
            return null;
        }

        List<IInputElement>? possible;
        lock (_keyToElements)
        {
            possible = CopyAndPurgeDead(_keyToElements.GetValueOrDefault(key));
        }

        if (possible is null)
        {
            return null;
        }

        List<UIElement> targets = [with(capacity: 1)];
        foreach (var element in possible)
        {
            var target = ReferenceEquals(element, sender) ? senderInfo.Target : GetTargetInScope(element, scope, key);
            if (target is not null)
            {
                targets.Add(target);
            }
        }

        return targets;
    }

    /// <summary>The scope and target an element resolves to for an access key.</summary>
    /// <param name="Scope">The scope.</param>
    /// <param name="Target">The target.</param>
    private readonly record struct AccessKeyInformation(object? Scope, UIElement? Target);
}
