// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>Enters menu mode of the main menus when Alt or F10 is pressed, as the keyboard navigation of WPF does.</summary>
internal static class MenuModeKeyboard
{
    /// <summary>The main menus of this thread, the one registered last first in the order of use.</summary>
    [ThreadStatic]
    private static List<WeakReference<Menu>>? _menus;

    /// <summary>Whether the input manager of this thread is observed.</summary>
    [ThreadStatic]
    private static bool _observing;

    /// <summary>Whether Alt was pressed and no other key since.</summary>
    [ThreadStatic]
    private static bool _altPressedAlone;

    /// <summary>Starts to offer Alt and F10 to a main menu.</summary>
    /// <param name="menu">The menu.</param>
    internal static void Register(Menu menu)
    {
        Unregister(menu);
        (_menus ??= []).Add(new(menu));
        if (_observing)
        {
            return;
        }

        _observing = true;
        InputManager.Current.PostProcessInput += OnPostProcessInput;
    }

    /// <summary>Stops offering Alt and F10 to a menu.</summary>
    /// <param name="menu">The menu.</param>
    internal static void Unregister(Menu menu)
    {
        if (_menus is not { } menus)
        {
            return;
        }

        for (var index = menus.Count - 1; index >= 0; index--)
        {
            if (!menus[index].TryGetTarget(out var registered) || ReferenceEquals(registered, menu))
            {
                menus.RemoveAt(index);
            }
        }
    }

    /// <summary>Follows the keyboard input that is routed, to find Alt or F10 pressed on their own.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The processed input.</param>
    private static void OnPostProcessInput(object sender, ProcessInputEventArgs e)
    {
        if (e.StagingItem.Input is not KeyEventArgs key)
        {
            return;
        }

        var isDown = ReferenceEquals(key.RoutedEvent, Keyboard.KeyDownEvent);
        if (!isDown && !ReferenceEquals(key.RoutedEvent, Keyboard.KeyUpEvent))
        {
            return;
        }

        var code = key.Key == Key.System ? key.SystemKey : key.Key;
        var isAlt = code is Key.LeftAlt or Key.RightAlt;
        if (isDown)
        {
            OnKeyDown(key, code, isAlt);
            return;
        }

        var enter = isAlt && _altPressedAlone && !key.Handled;
        _altPressedAlone = false;
        EnterMenuModeWhen(enter, key);
    }

    /// <summary>Follows a key that went down.</summary>
    /// <param name="key">The key event.</param>
    /// <param name="code">The key.</param>
    /// <param name="isAlt">Whether the key is an Alt key.</param>
    private static void OnKeyDown(KeyEventArgs key, Key code, bool isAlt)
    {
        if (isAlt)
        {
            // A repeat of Alt, or Alt consumed by a menu that is in menu mode, does not change whether it is pressed on its own.
            _altPressedAlone = key.IsRepeat ? _altPressedAlone : !key.Handled;
            return;
        }

        _altPressedAlone = false;
        EnterMenuModeWhen(code == Key.F10 && !key.Handled, key);
    }

    /// <summary>Offers menu mode to the main menus when a condition holds.</summary>
    /// <param name="condition">Whether to offer it.</param>
    /// <param name="key">The key event that asks for it.</param>
    private static void EnterMenuModeWhen(bool condition, KeyEventArgs key)
    {
        if (!condition)
        {
            return;
        }

        EnterMenuMode(key);
    }

    /// <summary>Offers menu mode to the main menus, the one used last first, until one takes it.</summary>
    /// <param name="key">The key event that asks for it.</param>
    private static void EnterMenuMode(KeyEventArgs key)
    {
        if (_menus is not { } menus)
        {
            return;
        }

        KeyboardNavigation.EnableKeyboardCues(key.Source as DependencyObject, enable: true);
        var source = key.Source is Visual visual ? PresentationSource.FromVisual(visual) : null;
        for (var index = menus.Count - 1; index >= 0; index--)
        {
            if (menus[index].TryGetTarget(out var menu) && menu.OnEnterMenuMode(source, EventArgs.Empty))
            {
                key.Handled = true;
                return;
            }
        }
    }
}
