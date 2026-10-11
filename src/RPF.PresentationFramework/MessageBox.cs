// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Interop;
using Microsoft.Win32;

namespace System.Windows;

/// <summary>Displays a message box that has a message and returns a result.</summary>
[SuppressMessage("Major Code Smell", "SST2451:Type cannot be constructed", Justification = "WPF declares MessageBox with a private constructor; the API must match.")]
public sealed class MessageBox
{
    /// <summary>Initializes a new instance of the <see cref="MessageBox"/> class.</summary>
    private MessageBox()
    {
    }

    /// <summary>Displays a message box that has a message, title bar caption, button, icon, default result and options.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <param name="defaultResult">The result the default button returns.</param>
    /// <param name="options">The options for the message box.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options) =>
        ShowCore(null, messageBoxText, caption, button, icon, defaultResult, options);

    /// <summary>Displays a message box that has a message, title bar caption, button, icon and default result.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <param name="defaultResult">The result the default button returns.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult) =>
        ShowCore(null, messageBoxText, caption, button, icon, defaultResult, MessageBoxOptions.None);

    /// <summary>Displays a message box that has a message, title bar caption, button and icon.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon) =>
        ShowCore(null, messageBoxText, caption, button, icon, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box that has a message, title bar caption and button.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button) =>
        ShowCore(null, messageBoxText, caption, button, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box that has a message and title bar caption.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText, string caption) =>
        ShowCore(null, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box that has a message.</summary>
    /// <param name="messageBoxText">The text to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(string messageBoxText) =>
        ShowCore(null, messageBoxText, string.Empty, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box in front of the specified window with a message, title bar caption, button, icon, default result and options.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <param name="defaultResult">The result the default button returns.</param>
    /// <param name="options">The options for the message box.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(
        Window owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options) =>
        ShowCore(RequireOwner(owner), messageBoxText, caption, button, icon, defaultResult, options);

    /// <summary>Displays a message box in front of the specified window with a message, title bar caption, button, icon and default result.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <param name="defaultResult">The result the default button returns.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult) =>
        ShowCore(RequireOwner(owner), messageBoxText, caption, button, icon, defaultResult, MessageBoxOptions.None);

    /// <summary>Displays a message box in front of the specified window with a message, title bar caption, button and icon.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon) =>
        ShowCore(RequireOwner(owner), messageBoxText, caption, button, icon, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box in front of the specified window with a message, title bar caption and button.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button) =>
        ShowCore(RequireOwner(owner), messageBoxText, caption, button, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box in front of the specified window with a message and title bar caption.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption) =>
        ShowCore(RequireOwner(owner), messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Displays a message box in front of the specified window with a message.</summary>
    /// <param name="owner">The window that owns the message box.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <returns>The button the user clicked.</returns>
    public static MessageBoxResult Show(Window owner, string messageBoxText) =>
        ShowCore(RequireOwner(owner), messageBoxText, string.Empty, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None);

    /// <summary>Rejects a missing owner the way <see cref="WindowInteropHelper"/> does.</summary>
    /// <param name="owner">The owner window.</param>
    /// <returns>The owner.</returns>
    private static Window RequireOwner(Window owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return owner;
    }

    /// <summary>Validates the arguments and shows the message box through the platform presenter.</summary>
    /// <param name="owner">The optional owner window.</param>
    /// <param name="messageBoxText">The text to display.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The buttons to display.</param>
    /// <param name="icon">The icon to display.</param>
    /// <param name="defaultResult">The result the default button returns.</param>
    /// <param name="options">The options for the message box.</param>
    /// <returns>The button the user clicked.</returns>
    private static MessageBoxResult ShowCore(
        Window? owner,
        string messageBoxText,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options)
    {
        MessageBoxPresenter.Validate(button, icon, defaultResult, options);
        if (owner is not null && (options & (MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly)) != 0)
        {
            throw new ArgumentException("A message box with the ServiceNotification or DefaultDesktopOnly option cannot have an owner window.");
        }

        return MessageBoxPresenter.Present(owner, messageBoxText, caption, button, icon, defaultResult, options);
    }
}
