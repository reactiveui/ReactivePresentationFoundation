// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls;

/// <summary>The Enter and Escape access keys of default and cancel buttons, ported from WPF.</summary>
public partial class Button
{
    /// <summary>The access key of the Enter key.</summary>
    private const string EnterKey = "\r";

    /// <summary>The access key of the Escape key.</summary>
    private const string EscapeKey = "\u001B";

    /// <summary>The handler that follows focus while the button is a default button.</summary>
    private EventHandler? _focusChangedHandler;

    /// <summary>Registers the button for Enter and follows focus to update <see cref="IsDefaulted"/>.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The change.</param>
    private static void OnIsDefaultChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var button = (Button)d;
        button._focusChangedHandler ??= button.OnFocusChanged;
        if ((bool)e.NewValue)
        {
            AccessKeyManager.Register(EnterKey, button);
            Keyboard.FocusChanged += button._focusChangedHandler;
            button.UpdateIsDefaulted(Keyboard.FocusedElement);
            return;
        }

        AccessKeyManager.Unregister(EnterKey, button);
        Keyboard.FocusChanged -= button._focusChangedHandler;
        button.UpdateIsDefaulted(null);
    }

    /// <summary>Registers the button for Escape.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The change.</param>
    private static void OnIsCancelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var button = (Button)d;
        if (!(bool)e.NewValue)
        {
            AccessKeyManager.Unregister(EscapeKey, button);
            return;
        }

        AccessKeyManager.Register(EscapeKey, button);
    }

    /// <summary>Updates <see cref="IsDefaulted"/> when the enabled state of a default button changes.</summary>
    /// <param name="d">The button.</param>
    /// <param name="e">The change.</param>
    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var button = (Button)d;
        if (!button.IsDefault)
        {
            return;
        }

        button.UpdateIsDefaulted(Keyboard.FocusedElement);
    }

    /// <summary>Executes the dialog cancel command of the window that contains the button.</summary>
    private void ExecuteDialogCancel()
    {
        if (!Window.DialogCancelCommand.CanExecute(null, this))
        {
            return;
        }

        Window.DialogCancelCommand.Execute(null, this);
    }

    /// <summary>Updates <see cref="IsDefaulted"/> after keyboard focus moved.</summary>
    /// <param name="sender">The keyboard.</param>
    /// <param name="e">The event data.</param>
    private void OnFocusChanged(object? sender, EventArgs e) => UpdateIsDefaulted(Keyboard.FocusedElement);

    /// <summary>
    /// Makes the button defaulted when it is an enabled default button and the focused element is in the same access key scope and does
    /// not accept Enter itself, as WPF does.
    /// </summary>
    /// <param name="focus">The focused element, or null.</param>
    private void UpdateIsDefaulted(IInputElement? focus)
    {
        if (!IsDefault || focus is null || !IsEnabled)
        {
            SetValue(IsDefaultedPropertyKey, false);
            return;
        }

        var isDefaulted = false;
        try
        {
            var query = new AccessKeyPressedEventArgs();
            focus.RaiseEvent(query);
            var focusScope = query.Scope;
            query = new();
            RaiseEvent(query);
            var thisScope = query.Scope;
            isDefaulted = ReferenceEquals(thisScope, focusScope) &&
                (focus is not DependencyObject focusObject || !(bool)focusObject.GetValue(KeyboardNavigation.AcceptsReturnProperty));
        }
        finally
        {
            SetValue(IsDefaultedPropertyKey, isDefaulted);
        }
    }
}
