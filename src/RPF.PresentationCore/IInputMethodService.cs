// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Shows the configuration and word registration dialogs of the native input method for <see cref="System.Windows.Input.InputMethod"/>.</summary>
/// <remarks>An RPF addition: WPF talks to the Text Services Framework directly.</remarks>
public interface IInputMethodService
{
    /// <summary>Gets a value indicating whether the current input method can show its configuration dialog.</summary>
    bool CanShowConfigurationUI { get; }

    /// <summary>Gets a value indicating whether the current input method can show its word registration dialog.</summary>
    bool CanShowRegisterWordUI { get; }

    /// <summary>Shows the configuration dialog of the current input method.</summary>
    /// <param name="element">The element whose window owns the dialog, or null for the window that has the keyboard focus.</param>
    void ShowConfigureUI(System.Windows.UIElement? element);

    /// <summary>Shows the word registration dialog of the current input method.</summary>
    /// <param name="element">The element whose window owns the dialog, or null for the window that has the keyboard focus.</param>
    /// <param name="registeredText">The text to register.</param>
    void ShowRegisterWordUI(System.Windows.UIElement? element, string registeredText);
}
