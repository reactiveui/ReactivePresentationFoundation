// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Shows a message box with the native facility of a platform whose message box the framework does not show itself.</summary>
/// <remarks>
/// This RPF extension lets a platform host supply the message box of <see cref="MessageBox"/> where neither the Win32 nor the GTK message box applies:
/// the macOS host installs one that uses NSAlert.
/// A service that is installed takes precedence on every platform, which also lets headless hosts and tests answer message boxes.
/// The arguments have been validated.
/// </remarks>
public interface IMessageBoxService
{
    /// <summary>Shows a message box and waits until the user has answered it.</summary>
    /// <param name="owner">The window the message box belongs to, or null.</param>
    /// <param name="text">The message.</param>
    /// <param name="caption">The title.</param>
    /// <param name="button">The buttons.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The button that is chosen when the user presses Return.</param>
    /// <param name="options">The options.</param>
    /// <returns>The button the user chose.</returns>
    MessageBoxResult Show(Window? owner, string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options);
}
