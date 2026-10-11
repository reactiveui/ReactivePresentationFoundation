// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Input;

/// <summary>Attached handlers, key state queries and focus-acquisition events of <see cref="Keyboard"/>.</summary>
public static partial class Keyboard
{
    /// <summary>Identifies the attached bubbling event raised when an input provider acquires keyboard focus.</summary>
    public static readonly RoutedEvent KeyboardInputProviderAcquireFocusEvent = EventManager.RegisterRoutedEvent(
        "KeyboardInputProviderAcquireFocus",
        RoutingStrategy.Bubble,
        typeof(KeyboardInputProviderAcquireFocusEventHandler),
        typeof(Keyboard));

    /// <summary>Identifies the attached tunneling event raised when an input provider acquires keyboard focus.</summary>
    public static readonly RoutedEvent PreviewKeyboardInputProviderAcquireFocusEvent = EventManager.RegisterRoutedEvent(
        "PreviewKeyboardInputProviderAcquireFocus",
        RoutingStrategy.Tunnel,
        typeof(KeyboardInputProviderAcquireFocusEventHandler),
        typeof(Keyboard));

    /// <summary>Stores the keys that are currently down on each UI thread.</summary>
    [ThreadStatic]
    private static HashSet<Key> _downKeys;

    /// <summary>Stores the toggle keys that are currently toggled on each UI thread.</summary>
    [ThreadStatic]
    private static HashSet<Key> _toggledKeys;

    /// <summary>Gets or sets the default mode for restoring focus.</summary>
    public static RestoreFocusMode DefaultRestoreFocusMode
    {
        get => PrimaryDevice.DefaultRestoreFocusMode;
        set => PrimaryDevice.DefaultRestoreFocusMode = value;
    }

    /// <summary>Clears keyboard focus.</summary>
    public static void ClearFocus() => PrimaryDevice.ClearFocus();

    /// <summary>Gets whether a key is down.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is down.</returns>
    public static bool IsKeyDown(Key key) => PrimaryDevice.IsKeyDown(key);

    /// <summary>Gets whether a key is up.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is up.</returns>
    public static bool IsKeyUp(Key key) => PrimaryDevice.IsKeyUp(key);

    /// <summary>Gets whether a key is toggled.</summary>
    /// <param name="key">The key to test.</param>
    /// <returns><see langword="true"/> when the key is toggled.</returns>
    public static bool IsKeyToggled(Key key) => PrimaryDevice.IsKeyToggled(key);

    /// <summary>Gets the state of a key.</summary>
    /// <param name="key">The key to query.</param>
    /// <returns>The key state.</returns>
    public static KeyStates GetKeyStates(Key key) => PrimaryDevice.GetKeyStates(key);

    /// <summary>Adds a handler for the bubbling key press event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddKeyDownHandler(DependencyObject element, KeyEventHandler handler) => AddHandler(element, KeyDownEvent, handler);

    /// <summary>Removes a handler for the bubbling key press event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveKeyDownHandler(DependencyObject element, KeyEventHandler handler) => RemoveHandler(element, KeyDownEvent, handler);

    /// <summary>Adds a handler for the bubbling key release event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddKeyUpHandler(DependencyObject element, KeyEventHandler handler) => AddHandler(element, KeyUpEvent, handler);

    /// <summary>Removes a handler for the bubbling key release event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveKeyUpHandler(DependencyObject element, KeyEventHandler handler) => RemoveHandler(element, KeyUpEvent, handler);

    /// <summary>Adds a handler for the tunneling key press event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewKeyDownHandler(DependencyObject element, KeyEventHandler handler) => AddHandler(element, PreviewKeyDownEvent, handler);

    /// <summary>Removes a handler for the tunneling key press event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewKeyDownHandler(DependencyObject element, KeyEventHandler handler) => RemoveHandler(element, PreviewKeyDownEvent, handler);

    /// <summary>Adds a handler for the tunneling key release event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewKeyUpHandler(DependencyObject element, KeyEventHandler handler) => AddHandler(element, PreviewKeyUpEvent, handler);

    /// <summary>Removes a handler for the tunneling key release event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewKeyUpHandler(DependencyObject element, KeyEventHandler handler) => RemoveHandler(element, PreviewKeyUpEvent, handler);

    /// <summary>Adds a handler for the bubbling keyboard-focus acquisition event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => AddHandler(element, GotKeyboardFocusEvent, handler);

    /// <summary>Removes a handler for the bubbling keyboard-focus acquisition event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => RemoveHandler(element, GotKeyboardFocusEvent, handler);

    /// <summary>Adds a handler for the bubbling keyboard-focus loss event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddLostKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => AddHandler(element, LostKeyboardFocusEvent, handler);

    /// <summary>Removes a handler for the bubbling keyboard-focus loss event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveLostKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => RemoveHandler(element, LostKeyboardFocusEvent, handler);

    /// <summary>Adds a handler for the tunneling keyboard-focus acquisition event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => AddHandler(element, PreviewGotKeyboardFocusEvent, handler);

    /// <summary>Removes a handler for the tunneling keyboard-focus acquisition event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewGotKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => RemoveHandler(element, PreviewGotKeyboardFocusEvent, handler);

    /// <summary>Adds a handler for the tunneling keyboard-focus loss event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewLostKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => AddHandler(element, PreviewLostKeyboardFocusEvent, handler);

    /// <summary>Removes a handler for the tunneling keyboard-focus loss event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewLostKeyboardFocusHandler(DependencyObject element, KeyboardFocusChangedEventHandler handler) => RemoveHandler(element, PreviewLostKeyboardFocusEvent, handler);

    /// <summary>Adds a handler for the bubbling focus-acquisition notification of an input provider.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddKeyboardInputProviderAcquireFocusHandler(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler) =>
        AddHandler(element, KeyboardInputProviderAcquireFocusEvent, handler);

    /// <summary>Removes a handler for the bubbling focus-acquisition notification of an input provider.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveKeyboardInputProviderAcquireFocusHandler(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler) =>
        RemoveHandler(element, KeyboardInputProviderAcquireFocusEvent, handler);

    /// <summary>Adds a handler for the tunneling focus-acquisition notification of an input provider.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewKeyboardInputProviderAcquireFocusHandler(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler) =>
        AddHandler(element, PreviewKeyboardInputProviderAcquireFocusEvent, handler);

    /// <summary>Removes a handler for the tunneling focus-acquisition notification of an input provider.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewKeyboardInputProviderAcquireFocusHandler(DependencyObject element, KeyboardInputProviderAcquireFocusEventHandler handler) =>
        RemoveHandler(element, PreviewKeyboardInputProviderAcquireFocusEvent, handler);

    /// <summary>Returns the tracked state of a key.</summary>
    /// <param name="key">The key to query.</param>
    /// <returns>The key state.</returns>
    internal static KeyStates GetTrackedKeyStates(Key key)
    {
        var states = KeyStates.None;
        if (_downKeys?.Contains(key) == true)
        {
            states |= KeyStates.Down;
        }

        if (_toggledKeys?.Contains(key) == true)
        {
            states |= KeyStates.Toggled;
        }

        return states;
    }

    /// <summary>Tracks the transition of a key before its routed events are delivered.</summary>
    /// <param name="args">The key event data.</param>
    internal static void RecordKey(KeyEventArgs args)
    {
        var routed = args.RoutedEvent;
        if (ReferenceEquals(routed, PreviewKeyUpEvent))
        {
            _ = _downKeys?.Remove(ResolveKey(args));
            return;
        }

        if (!ReferenceEquals(routed, PreviewKeyDownEvent))
        {
            return;
        }

        var key = ResolveKey(args);
        _downKeys ??= [];
        if (!_downKeys.Add(key) || key is not (Key.CapsLock or Key.NumLock or Key.Scroll))
        {
            return;
        }

        ToggleKey(key);
    }

    /// <summary>Resolves the physical key that a key event describes.</summary>
    /// <param name="args">The key event data.</param>
    /// <returns>The system, IME-processed or plain key.</returns>
    private static Key ResolveKey(KeyEventArgs args)
    {
        if (args.SystemKey != Key.None)
        {
            return args.SystemKey;
        }

        return args.ImeProcessedKey != Key.None ? args.ImeProcessedKey : args.Key;
    }

    /// <summary>Flips the toggle state of a key.</summary>
    /// <param name="key">The toggle key.</param>
    private static void ToggleKey(Key key)
    {
        _toggledKeys ??= [];
        if (_toggledKeys.Remove(key))
        {
            return;
        }

        _ = _toggledKeys.Add(key);
    }

    /// <summary>Adds a handler for a routed event on an input element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(routedEvent, handler);
    }

    /// <summary>Removes a handler for a routed event on an input element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(routedEvent, handler);
    }

    /// <summary>Requires the element to receive input events.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }
}
