// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Input/KeyboardNavigation.cs.
using System.Windows.Interop;

namespace System.Windows.Input;

/// <summary>Drives the navigation from the keys, and switches the keyboard cues and the focus visual.</summary>
public sealed partial class KeyboardNavigation
{
    /// <summary>The navigation service of each UI thread.</summary>
    [ThreadStatic]
    private static KeyboardNavigation? _current;

    /// <summary>Overrides whether the focus visual is shown independently of the device that was used last, or null to follow <see cref="SystemParameters.KeyboardCues"/>.</summary>
    private static bool? _alwaysShowFocusVisual;

    /// <summary>The element whose focus visual is shown, held weakly.</summary>
    private WeakReference<DependencyObject>? _focusVisualElement;

    /// <summary>Whether the last logical selection passed the end of the tab order and wrapped around.</summary>
    private bool _passedLogicalEdge;

    /// <summary>Hides the focus visual and the cues for the pointer, on every thread.</summary>
    static KeyboardNavigation() => Keyboard.PointerInputDetected += OnPointerInput;

    /// <summary>Initializes a new instance of the <see cref="KeyboardNavigation"/> class and observes the input of its thread.</summary>
    private KeyboardNavigation()
    {
        InputManager.Current.PostProcessInput += PostProcessInput;
    }

    /// <summary>Gets or sets whether the focus visual is shown whichever device was used last.</summary>
    internal static bool AlwaysShowFocusVisual
    {
        get => _alwaysShowFocusVisual ?? SystemParameters.KeyboardCues;
        set => _alwaysShowFocusVisual = value;
    }

    /// <summary>Gets the navigation service of the current thread.</summary>
    internal static KeyboardNavigation Current => _current ??= new();

    /// <summary>Registers the handlers that follow focus and keys for a class of elements, so the navigation service observes the elements of every thread that uses them.</summary>
    /// <param name="elementType">The type of the elements.</param>
    internal static void RegisterClassHandlers(Type elementType)
    {
        EventManager.RegisterClassHandler(elementType, Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnGotKeyboardFocus));
        EventManager.RegisterClassHandler(elementType, Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(OnLostKeyboardFocus));
        EventManager.RegisterClassHandler(elementType, Keyboard.PreviewKeyDownEvent, new KeyEventHandler(static (_, _) => Attach()));
    }

    /// <summary>Tells whether the keyboard is the device that produced the input last.</summary>
    /// <returns>Whether the keyboard is the most recent input device.</returns>
    internal static bool IsKeyboardMostRecentInputDevice() => Keyboard.MostRecentInputWasKeyboard;

    /// <summary>Makes the navigation service of the current thread observe the input, as soon as the first element of the thread exists.</summary>
    internal static void Attach() => _ = Current;

    /// <summary>Shows the focus visual of the element that has keyboard focus, when the keyboard is the device used last.</summary>
    internal static void ShowFocusVisual() => Current.ShowFocusVisual(Keyboard.FocusedElement as DependencyObject);

    /// <summary>Tells whether the focus visual of an element is shown.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the focus visual is shown.</returns>
    internal static bool IsFocusVisualShown(DependencyObject element) =>
        _current?._focusVisualElement is { } shown && shown.TryGetTarget(out var target) && ReferenceEquals(target, element);

    /// <summary>Tells whether an element shows the keyboard cues: when its root turned them on, or always when the system asks for it.</summary>
    /// <param name="element">The element.</param>
    /// <returns>Whether the cues are shown.</returns>
    internal static bool GetShowKeyboardCues(DependencyObject element) => SystemParameters.KeyboardCues || (bool)element.GetValue(ShowKeyboardCuesProperty)!;

    /// <summary>Shows or hides the keyboard cues, such as the underlines of the access keys, in the visual tree of an element.</summary>
    /// <param name="element">The element, or null.</param>
    /// <param name="enable">Whether the cues are shown.</param>
    internal static void EnableKeyboardCues(DependencyObject? element, bool enable)
    {
        if (element is null || ContainingVisual(element) is not { } visual)
        {
            return;
        }

        // Setting the flag again would refresh the text of every access key below the root for nothing.
        var rootVisual = PresentationSource.FromVisual(visual)?.RootVisual ?? Root(visual);
        if ((bool)rootVisual.GetValue(ShowKeyboardCuesProperty)! == enable)
        {
            return;
        }

        rootVisual.SetValue(ShowKeyboardCuesProperty, enable);
    }

    /// <summary>Shows the focus visual of an element that received keyboard focus and remembers it as the active element of its group.</summary>
    /// <param name="sender">The element that handles the event.</param>
    /// <param name="e">The event data.</param>
    internal static void OnGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OriginalSource))
        {
            return;
        }

        var element = (DependencyObject)sender;
        UpdateFocusedElement(element);
        ShowFocusVisual();
        Current.NotifyFocusChanged(sender, e);
        UpdateActiveElement(element);
    }

    /// <summary>Hides the focus visual of an element that lost keyboard focus.</summary>
    /// <param name="sender">The element that handles the event.</param>
    /// <param name="e">The event data.</param>
    internal static void OnLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!ReferenceEquals(sender, e.OriginalSource))
        {
            return;
        }

        Current.HideFocusVisual();
        if (e.NewFocus is null)
        {
            Current.NotifyFocusChanged(sender, e);
        }
    }

    /// <summary>Hides the focus visual and the keyboard cues when the pointer is used, as Windows hides them for the mouse.</summary>
    /// <param name="sender">The class that raised the event, which is not looked at.</param>
    /// <param name="e">The empty event data, which is not looked at.</param>
    internal static void OnPointerInput(object? sender, EventArgs e)
    {
        if (_current is not { } navigation)
        {
            return;
        }

        navigation.HideFocusVisual();
        EnableKeyboardCues(Keyboard.FocusedElement as DependencyObject, enable: false);
    }

    /// <summary>Hides the focus visual that is shown.</summary>
    internal void HideFocusVisual()
    {
        RemoveFocusVisualAdorner();
        if (_focusVisualElement is not { } shown)
        {
            return;
        }

        _focusVisualElement = null;
        _ = shown.TryGetTarget(out var element);
        (element as UIElement)?.InvalidateRenderOnly();
    }

    /// <summary>Moves focus for a key: Tab and Shift+Tab, with Ctrl for the control tab order, and the arrow keys.</summary>
    /// <param name="sourceElement">The element focus moves from.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <param name="fromProcessInput">Whether the key is being processed by the input manager, so a Tab that leaves the presentation source may be left unhandled.</param>
    /// <returns>Whether focus moved.</returns>
    internal bool Navigate(DependencyObject sourceElement, Key key, ModifierKeys modifiers, bool fromProcessInput = false)
    {
        var direction = key switch
        {
            Key.Tab => (modifiers & ModifierKeys.Shift) == ModifierKeys.Shift ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next,
            Key.Right => FocusNavigationDirection.Right,
            Key.Left => FocusNavigationDirection.Left,
            Key.Up => FocusNavigationDirection.Up,
            Key.Down => FocusNavigationDirection.Down,
            _ => (FocusNavigationDirection?)null,
        };
        return direction is { } value && Navigate(sourceElement, new(value), modifiers, firstElement: null, fromProcessInputTabKey: fromProcessInput && key == Key.Tab);
    }

    /// <summary>Gets the key that a key event stands for: the system key, or the key that an input method or a dead key processed.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>The key.</returns>
    private static Key GetRealKey(KeyEventArgs e) => e.Key switch
    {
        Key.System => e.SystemKey,
        Key.ImeProcessed => e.ImeProcessedKey,
        Key.DeadCharProcessed => e.DeadCharProcessedKey,
        _ => e.Key,
    };

    /// <summary>Gets the element a key navigates from: the element that received it, or the root of the source of the input when none did.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>The element, or null.</returns>
    private static DependencyObject? GetSourceElement(KeyEventArgs e) =>
        (e.OriginalSource ?? e.Source) as DependencyObject ?? e.InputSource?.RootVisual;

    /// <summary>Shows the focus visual for the keys that move focus or ask for the keyboard cues, and the cues for Alt.</summary>
    /// <param name="sourceElement">The element the key came to.</param>
    /// <param name="realKey">The key, with the system key and the processed keys resolved.</param>
    private static void ShowCues(DependencyObject sourceElement, Key realKey)
    {
        if (realKey is Key.LeftAlt or Key.RightAlt)
        {
            ShowFocusVisual();
            EnableKeyboardCues(sourceElement, enable: true);
        }
        else if (realKey is Key.Tab or Key.Right or Key.Left or Key.Up or Key.Down)
        {
            ShowFocusVisual();
        }
    }

    /// <summary>Coerces the cue flag to true while the system setting asks to always show the cues.</summary>
    /// <param name="d">The element.</param>
    /// <param name="value">The value to coerce.</param>
    /// <returns>The coerced value.</returns>
    private static object? CoerceKeyboardCues(DependencyObject d, object? value) => SystemParameters.KeyboardCues ? true : value;

    /// <summary>Moves focus to an element.</summary>
    /// <param name="target">The element.</param>
    /// <returns>Whether focus is in the element.</returns>
    private static bool FocusElement(IInputElement target)
    {
        BringContentIntoView(target);
        var focused = Keyboard.Focus(target);
        return ReferenceEquals(focused, target) || IsWithin(target, GetNavigationNode(focused as DependencyObject));
    }

    /// <summary>Finds the element a request reaches: by the tab order for the logical directions, by the geometry for the others.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <param name="modifiers">The modifier keys that are down.</param>
    /// <returns>The element, or null.</returns>
    private DependencyObject? SelectTarget(DependencyObject currentElement, TraversalRequest request, ModifierKeys modifiers)
    {
        var direction = request.FocusNavigationDirection;
        if (direction is FocusNavigationDirection.Next or FocusNavigationDirection.Previous or FocusNavigationDirection.First or FocusNavigationDirection.Last)
        {
            return SelectLogical(currentElement, direction, request.Wrapped, modifiers) as DependencyObject;
        }

        ValidateDirectional(direction);
        _navigationProperty = DirectionalNavigationProperty;
        return GetNextInDirection(currentElement, direction);
    }

    /// <summary>Navigates for the unhandled keys after the input is routed.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The processed input.</param>
    private void PostProcessInput(object sender, ProcessInputEventArgs e) => ProcessInput(e.StagingItem.Input);

    /// <summary>Navigates for an unhandled key down of Tab or an arrow key, and shows the cues for the keys that ask for them.</summary>
    /// <param name="inputEventArgs">The input.</param>
    private void ProcessInput(InputEventArgs inputEventArgs)
    {
        if (!ReferenceEquals(inputEventArgs.RoutedEvent, Keyboard.KeyDownEvent) || inputEventArgs is not KeyEventArgs { Handled: false } keyEventArgs)
        {
            return;
        }

        if (GetSourceElement(keyEventArgs) is not { } sourceElement)
        {
            return;
        }

        ShowCues(sourceElement, GetRealKey(keyEventArgs));
        keyEventArgs.Handled = Navigate(sourceElement, keyEventArgs.Key, keyEventArgs.Modifiers, fromProcessInput: true);
    }

    /// <summary>Hides the focus visual that is shown and shows the one of an element when the keyboard is the device used last or the system asks for it.</summary>
    /// <param name="element">The element, or null.</param>
    private void ShowFocusVisual(DependencyObject? element)
    {
        HideFocusVisual();
        var keyboard = IsKeyboardMostRecentInputDevice();
        if (!keyboard)
        {
            EnableKeyboardCues(element, enable: false);
        }

        if (!AlwaysShowFocusVisual && !keyboard)
        {
            return;
        }

        if (element is FrameworkElement frameworkElement)
        {
            _focusVisualElement = new(frameworkElement);
            AddFocusVisualAdorner(frameworkElement);
            frameworkElement.InvalidateRenderOnly();
        }
        else if (element is FrameworkContentElement contentElement)
        {
            _focusVisualElement = new(contentElement);
            AddFocusVisualAdorner(contentElement);
        }
    }

    /// <summary>Moves focus for a request, leaving the presentation source or wrapping around when no element is left, and handing over to the sinks that host other input.</summary>
    /// <param name="currentElement">The element focus moves from.</param>
    /// <param name="request">The request.</param>
    /// <param name="modifiers">The modifier keys that are down; Control selects the control tab order.</param>
    /// <param name="firstElement">The first sink that was tried by this request, to stop at the end of a round, or null.</param>
    /// <param name="fromProcessInputTabKey">Whether the request comes straight from a Tab key that the input manager processed, which the host may leave unhandled.</param>
    /// <returns>Whether focus moved.</returns>
    private bool Navigate(DependencyObject currentElement, TraversalRequest request, ModifierKeys modifiers, DependencyObject? firstElement, bool fromProcessInputTabKey = false)
    {
        _passedLogicalEdge = false;
        var nextTab = SelectTarget(currentElement, request, modifiers);
        if (nextTab is null)
        {
            return NavigateWithoutTarget(currentElement, request, fromProcessInputTabKey);
        }

        // The end of the tab order was passed: a host around the presentation source may take focus before the order wraps around.
        if (_passedLogicalEdge && !request.Wrapped && TryLeavePresentationSource(currentElement, request, fromProcessInputTabKey, out var left))
        {
            return left;
        }

        return nextTab is IKeyboardInputSink sink
            ? NavigateIntoSink(nextTab, sink, request, modifiers, firstElement)
            : FocusElement((IInputElement)nextTab);
    }
}
