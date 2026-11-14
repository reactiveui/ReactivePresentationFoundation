// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipService.cs.
using System.Globalization;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Threading;

namespace System.Windows.Controls;

#nullable disable annotations

/// <content>Watches the input of the thread: the keys that enter and leave key tip mode and the text that is matched against the key tips.</content>
public partial class KeyTipService
{
    /// <summary>The keys that leave key tip mode when they go down, because they move the focus or activate what has it.</summary>
    private static readonly HashSet<Key> ClosingKeys =
        [Key.Space, Key.Enter, Key.Left, Key.Right, Key.Up, Key.Down, Key.PageDown, Key.PageUp, Key.Home, Key.End, Key.Tab];

    /// <summary>The system keys that leave key tip mode when they go down: the ones that type a character code or change what the keys mean.</summary>
    private static readonly HashSet<Key> ClosingSystemKeys =
    [
        Key.NumLock,
        Key.NumPad0,
        Key.NumPad1,
        Key.NumPad2,
        Key.NumPad3,
        Key.NumPad4,
        Key.NumPad5,
        Key.NumPad6,
        Key.NumPad7,
        Key.NumPad8,
        Key.NumPad9,
        Key.LeftShift,
        Key.RightShift,
    ];

    /// <summary>Gets the culture whose rules compare and capitalize the key tip of an element: that of its language when it has one.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The culture of the language of the element; the current culture for an element without a language.</returns>
    internal static CultureInfo GetCultureForElement(DependencyObject element)
    {
        var culture = CultureInfo.CurrentCulture;
        if (DependencyPropertyHelper.GetValueSource(element, FrameworkElement.LanguageProperty).BaseValueSource == BaseValueSource.Default ||
            element.GetValue(FrameworkElement.LanguageProperty) is not XmlLanguage language ||
            ReferenceEquals(language, XmlLanguage.Empty))
        {
            return culture;
        }

        var current = Current;
        if (current._cultureCache?.TryGetValue(language, out var cached) == true)
        {
            return cached;
        }

        if (RibbonHelper.GetCultureInfo(element) is not { } computed)
        {
            return culture;
        }

        (current._cultureCache ??= [])[language] = computed;
        return computed;
    }

    /// <summary>
    /// Gets the key WPF reports as the system key of a key event. Windows makes Alt, F10 and every key that is pressed while Alt but not
    /// Control is held a system key, and WPF reports those as <see cref="Key.System"/> with the key in <see cref="KeyEventArgs.SystemKey"/>.
    /// A host of RPF that does not make the distinction reports the key itself, so the same keys are recognized here by what they are.
    /// </summary>
    /// <param name="e">The key event.</param>
    /// <returns>The system key; <see cref="Key.None"/> for a key that is no system key.</returns>
    private static Key GetSystemKey(KeyEventArgs e)
    {
        if (e.Key == Key.System)
        {
            return e.SystemKey;
        }

        var isSystemKey = e.Key is Key.LeftAlt or Key.RightAlt or Key.F10 || (IsAltPressed && (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control);
        return isSystemKey ? e.Key : Key.None;
    }

    /// <summary>Checks whether a key event is one of the keys that enter key tip mode: Alt or F10, without Shift and Control.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True for a key tip key.</returns>
    private static bool IsKeyTipKey(KeyEventArgs e) =>
        GetSystemKey(e) is Key.RightAlt or Key.LeftAlt or Key.F10 &&
        (Keyboard.Modifiers & ModifierKeys.Shift) != ModifierKeys.Shift &&
        (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control;

    /// <summary>Checks whether a key event is one of the keys that leave key tip mode.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True for a closing key.</returns>
    private static bool IsKeyTipClosingKey(KeyEventArgs e)
    {
        var systemKey = GetSystemKey(e);
        return systemKey == Key.None ? ClosingKeys.Contains(e.Key) : ClosingSystemKeys.Contains(systemKey);
    }

    /// <summary>Looks at input before it is routed while key tip mode is on.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The staged input.</param>
    private void PreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        if (State == KeyTipState.None)
        {
            return;
        }

        var input = e.StagingItem.Input;
        var routedEvent = input.RoutedEvent;
        if (ReferenceEquals(routedEvent, Keyboard.PreviewKeyUpEvent))
        {
            var keyArgs = (KeyEventArgs)input;
            if (IsKeyTipKey(keyArgs))
            {
                OnPreviewKeyTipKeyUp(keyArgs);
            }
        }
        else if (ReferenceEquals(routedEvent, Mouse.PreviewMouseDownEvent) || ReferenceEquals(routedEvent, Stylus.PreviewStylusDownEvent))
        {
            LeaveKeyTipMode(false);
        }
        else if (ReferenceEquals(routedEvent, TextCompositionManager.PreviewTextInputEvent))
        {
            OnPreviewTextInput((TextCompositionEventArgs)input);
        }
        else if (ReferenceEquals(routedEvent, Keyboard.PreviewKeyDownEvent))
        {
            OnPreviewKeyDown((KeyEventArgs)input);
        }
        else if (ReferenceEquals(routedEvent, Mouse.PreviewMouseWheelEvent))
        {
            input.Handled = true;
        }
    }

    /// <summary>Looks at a key that went down after it was routed: an unhandled key tip key enters key tip mode, Escape goes back one scope.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The staged input.</param>
    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        if (!ReferenceEquals(e.StagingItem.Input.RoutedEvent, Keyboard.KeyDownEvent))
        {
            return;
        }

        var keyArgs = (KeyEventArgs)e.StagingItem.Input;
        if (!keyArgs.Handled && IsKeyTipKey(keyArgs) && State == KeyTipState.None)
        {
            OnKeyTipKeyDown(keyArgs);
        }
        else if (State != KeyTipState.None && GetSystemKey(keyArgs) == Key.None && keyArgs.Key == Key.Escape)
        {
            OnEscapeKeyDown(keyArgs);
        }
    }

    /// <summary>Handles a key that goes down in key tip mode: an Alt key may become the key that keeps the mode, a closing key leaves it.</summary>
    /// <param name="keyArgs">The key event.</param>
    private void OnPreviewKeyDown(KeyEventArgs keyArgs)
    {
        var systemKey = GetSystemKey(keyArgs);
        if (_modeEnterKey == Key.None && _probableModeEnterKey == Key.None && systemKey is Key.LeftAlt or Key.RightAlt)
        {
            _probableModeEnterKey = systemKey;
        }
        else if (IsKeyTipClosingKey(keyArgs))
        {
            LeaveKeyTipMode(false);
        }
    }

    /// <summary>Tries to enter key tip mode for the tree the key went to. Alt shows the key tips after a moment, F10 only prepares them.</summary>
    /// <param name="keyArgs">The key event.</param>
    private void OnKeyTipKeyDown(KeyEventArgs keyArgs)
    {
        var systemKey = GetSystemKey(keyArgs);
        if (GetGlobalScopeForElement(keyArgs.OriginalSource as DependencyObject) is not { } globalScope ||
            !EnterKeyTipMode(globalScope, systemKey != Key.F10, true))
        {
            return;
        }

        keyArgs.Handled = true;
        _focusRibbonOnKeyTipKeyUp = true;
        if (systemKey == Key.F10)
        {
            return;
        }

        _modeEnterKey = systemKey;
    }

    /// <summary>Handles the release of a key tip key: it shows the pending key tips, or leaves a mode that the key did not enter.</summary>
    /// <param name="keyArgs">The key event.</param>
    private void OnPreviewKeyTipKeyUp(KeyEventArgs keyArgs)
    {
        var systemKey = GetSystemKey(keyArgs);
        if (State == KeyTipState.Pending && ((_modeEnterKey == Key.None && systemKey == Key.F10) || systemKey is Key.LeftAlt or Key.RightAlt))
        {
            ShowKeyTips();
        }
        else if (_modeEnterKey == Key.None)
        {
            LeaveKeyTipMode();
            keyArgs.Handled = true;
        }

        if (_modeEnterKey == systemKey)
        {
            _modeEnterKey = Key.None;
        }

        if (_probableModeEnterKey == systemKey)
        {
            _probableModeEnterKey = Key.None;
        }

        RaiseEnterFocusOnKeyUp();
    }

    /// <summary>Asks for the focus once, on the release of the key that entered key tip mode, when the key tips are showing by then.</summary>
    private void RaiseEnterFocusOnKeyUp()
    {
        if (!_focusRibbonOnKeyTipKeyUp)
        {
            return;
        }

        _focusRibbonOnKeyTipKeyUp = false;
        if (State != KeyTipState.Enabled || RibbonHelper.GetPresentationSourceFromVisual(_currentGlobalScope as Media.Visual) is not { } targetSource)
        {
            return;
        }

        RaiseKeyTipFocusEvent(targetSource, EventArgs.Empty, _keyTipEnterFocusHandlers);
    }

    /// <summary>Handles Escape in key tip mode: with Alt held it leaves the mode, otherwise it goes back to the scope before.</summary>
    /// <param name="keyArgs">The key event.</param>
    private void OnEscapeKeyDown(KeyEventArgs keyArgs)
    {
        if (IsAltPressed)
        {
            LeaveKeyTipMode();
        }
        else
        {
            PopKeyTipScope();
        }

        keyArgs.Handled = true;
    }

    /// <summary>Matches text that is typed in key tip mode against the key tips that are showing.</summary>
    /// <param name="textArgs">The text event.</param>
    private void OnPreviewTextInput(TextCompositionEventArgs textArgs)
    {
        var text = string.IsNullOrEmpty(textArgs.Text) ? textArgs.SystemText : textArgs.Text;
        if (string.IsNullOrEmpty(text) || text == " ")
        {
            return;
        }

        if (State == KeyTipState.Pending)
        {
            ShowKeyTips();
        }

        if (_currentActiveKeyTipElements.Count == 0)
        {
            return;
        }

        if (_probableModeEnterKey != Key.None && _modeEnterKey == Key.None)
        {
            // Text that is typed while an Alt key is held makes that key the mode enter key, so that its release
            // does not dismiss the key tips: several characters can be typed with Alt held.
            _modeEnterKey = _probableModeEnterKey;
            _probableModeEnterKey = Key.None;
        }

        textArgs.Handled = true;
        text = _prefixText + text;
        var activeKeyTipElements = FindKeyTipMatches(text, out var exactMatchElement);
        if (exactMatchElement is not null)
        {
            OnKeyTipExactMatch(exactMatchElement);
        }
        else
        {
            OnKeyTipPartialMatch(activeKeyTipElements, text);
        }
    }

    /// <summary>Finds the showing key tips that are, or start with, a text.</summary>
    /// <param name="text">The text that was typed so far.</param>
    /// <param name="exactMatchElement">The element whose key tip is the text; null when there is none.</param>
    /// <returns>The elements whose key tips start with the text; none when one is the text or no key tip starts with it.</returns>
    private List<DependencyObject> FindKeyTipMatches(string text, out DependencyObject exactMatchElement)
    {
        exactMatchElement = null;
        List<DependencyObject> activeKeyTipElements = [];
        foreach (var element in _currentActiveKeyTipElements)
        {
            // Key tips are compared the way the language of their element compares text, without regard to case.
            var keyTip = GetKeyTip(element);
            var comparison = GetCultureForElement(element).CompareInfo;
            if (comparison.Compare(keyTip, text, CompareOptions.IgnoreCase) == 0)
            {
                exactMatchElement = element;
                return [];
            }

            if (comparison.IsPrefix(keyTip, text, CompareOptions.IgnoreCase))
            {
                activeKeyTipElements.Add(element);
            }
        }

        return activeKeyTipElements;
    }

    /// <summary>
    /// Handles a key tip that was typed completely: the element is told, and then the key tips of the scope it names or is are shown,
    /// or key tip mode is left.
    /// </summary>
    /// <param name="exactMatchElement">The element whose key tip was typed.</param>
    private void OnKeyTipExactMatch(DependencyObject exactMatchElement)
    {
        if (!(bool)exactMatchElement.GetValue(UIElement.IsEnabledProperty))
        {
            RibbonHelper.Beep();
            return;
        }

        HideCurrentShowingKeyTips();
        _prefixText = string.Empty;
        var eventArgs = new KeyTipAccessedEventArgs { RoutedEvent = PreviewKeyTipAccessedEvent };
        var oldFocusedElement = Keyboard.FocusedElement;
        if (exactMatchElement is IInputElement inputElement)
        {
            inputElement.RaiseEvent(eventArgs);
            eventArgs.RoutedEvent = KeyTipAccessedEvent;
            inputElement.RaiseEvent(eventArgs);
        }

        // A handler may have dismissed the key tips.
        if (State == KeyTipState.None)
        {
            return;
        }

        var newScope = eventArgs.TargetKeyTipScope;
        if (newScope is not null && !GetIsKeyTipScope(newScope) && !ReferenceEquals(newScope, _currentGlobalScope))
        {
            throw new InvalidOperationException(RibbonStrings.ElementNotKeyTipScope);
        }

        if (newScope is null && GetIsKeyTipScope(exactMatchElement))
        {
            newScope = exactMatchElement;
        }

        if (newScope is null)
        {
            LeaveKeyTipMode(ReferenceEquals(oldFocusedElement, Keyboard.FocusedElement));
            return;
        }

        // The key tips of the new scope are shown once the element has done what its key tip asked for.
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => _ = ShowKeyTipsForScope(newScope, true), DispatcherPriority.Loaded);
    }

    /// <summary>Handles text that is the start of some key tips: the others are hidden. Text that starts none is refused with a beep.</summary>
    /// <param name="activeKeyTipElements">The elements whose key tips start with the text, in the order they are showing.</param>
    /// <param name="text">The text that was typed so far.</param>
    private void OnKeyTipPartialMatch(List<DependencyObject> activeKeyTipElements, string text)
    {
        if (activeKeyTipElements.Count == 0)
        {
            RibbonHelper.Beep();
            return;
        }

        var newActiveElementIndex = 0;
        foreach (var currentActiveElement in _currentActiveKeyTipElements)
        {
            if (newActiveElementIndex < activeKeyTipElements.Count && ReferenceEquals(currentActiveElement, activeKeyTipElements[newActiveElementIndex]))
            {
                newActiveElementIndex++;
            }
            else
            {
                HideKeyTipForElement(currentActiveElement);
            }
        }

        _currentActiveKeyTipElements = activeKeyTipElements;
        _prefixText = text;
    }
}
