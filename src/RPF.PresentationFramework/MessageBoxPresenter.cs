// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Interop;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Validates message box arguments and shows them with the native facility of the current platform.</summary>
internal static class MessageBoxPresenter
{
    /// <summary>The Win32 option bits added per default button position.</summary>
    private const int DefaultButtonStep = 0x00000100;

    /// <summary>The GTK message type for informational messages.</summary>
    private const int GtkInfo = 0;

    /// <summary>The GTK message type for warnings.</summary>
    private const int GtkWarning = 1;

    /// <summary>The GTK message type for questions.</summary>
    private const int GtkQuestion = 2;

    /// <summary>The GTK message type for errors.</summary>
    private const int GtkError = 3;

    /// <summary>The GTK message type that shows no icon.</summary>
    private const int GtkOther = 4;

    /// <summary>The GTK right-to-left text direction.</summary>
    private const int GtkRightToLeft = 2;

    /// <summary>The GTK flag that makes a dialog modal.</summary>
    private const int GtkModal = 1;

    /// <summary>The bits of <see cref="MessageBoxOptions"/> that are accepted.</summary>
    private const MessageBoxOptions KnownOptions = MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly | MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading;

    /// <summary>Rejects values that are not defined for the message box enumerations.</summary>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The default result.</param>
    /// <param name="options">The options.</param>
    internal static void Validate(MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        if (button is < MessageBoxButton.OK or > MessageBoxButton.CancelTryContinue)
        {
            throw new InvalidEnumArgumentException(nameof(button), (int)button, typeof(MessageBoxButton));
        }

        if (!Enum.IsDefined(icon))
        {
            throw new InvalidEnumArgumentException(nameof(icon), (int)icon, typeof(MessageBoxImage));
        }

        if (!Enum.IsDefined(defaultResult))
        {
            throw new InvalidEnumArgumentException(nameof(defaultResult), (int)defaultResult, typeof(MessageBoxResult));
        }

        if ((options & ~KnownOptions) == 0)
        {
            return;
        }

        throw new InvalidEnumArgumentException(nameof(options), (int)options, typeof(MessageBoxOptions));
    }

    /// <summary>Shows a validated message box on Windows, Linux, or through the message box service of the host.</summary>
    /// <param name="owner">The optional owner window.</param>
    /// <param name="text">The message text.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The default result.</param>
    /// <param name="options">The options.</param>
    /// <returns>The button the user chose.</returns>
    internal static MessageBoxResult Present(Window? owner, string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        text ??= string.Empty;
        caption ??= string.Empty;
        if (PresentationRuntime.MessageBoxService is { } hosted)
        {
            return hosted.Show(owner, text, caption, button, icon, defaultResult, options);
        }

        if (OperatingSystem.IsWindows())
        {
            return PresentWindows(owner, text, caption, button, icon, defaultResult, options);
        }

        if (OperatingSystem.IsLinux())
        {
            return PresentGtk(text, caption, button, icon, defaultResult, options);
        }

        throw new PlatformNotSupportedException("Message boxes are supported on Windows and Linux, and on platforms whose host installs a message box service.");
    }

    /// <summary>Maps a Win32 button identifier to a result, as WPF does.</summary>
    /// <param name="value">The Win32 identifier.</param>
    /// <returns>The result.</returns>
    internal static MessageBoxResult FromWin32(int value) =>
        value is >= (int)MessageBoxResult.OK and <= (int)MessageBoxResult.Ignore or (int)MessageBoxResult.Yes or (int)MessageBoxResult.TryAgain or (int)MessageBoxResult.Continue
            ? (MessageBoxResult)value
            : MessageBoxResult.No;

    /// <summary>Gets the buttons of a set in display order.</summary>
    /// <param name="button">The button set.</param>
    /// <returns>The results the buttons return.</returns>
    internal static MessageBoxResult[] ButtonsOf(MessageBoxButton button) => button switch
    {
        MessageBoxButton.OKCancel => [MessageBoxResult.OK, MessageBoxResult.Cancel],
        MessageBoxButton.AbortRetryIgnore => [MessageBoxResult.Abort, MessageBoxResult.Retry, MessageBoxResult.Ignore],
        MessageBoxButton.YesNoCancel => [MessageBoxResult.Yes, MessageBoxResult.No, MessageBoxResult.Cancel],
        MessageBoxButton.YesNo => [MessageBoxResult.Yes, MessageBoxResult.No],
        MessageBoxButton.RetryCancel => [MessageBoxResult.Retry, MessageBoxResult.Cancel],
        MessageBoxButton.CancelTryContinue => [MessageBoxResult.Cancel, MessageBoxResult.TryAgain, MessageBoxResult.Continue],
        _ => [MessageBoxResult.OK],
    };

    /// <summary>Gets the zero-based index of the default button; a result outside the set selects the first button.</summary>
    /// <param name="button">The button set.</param>
    /// <param name="defaultResult">The requested default result.</param>
    /// <returns>The default button index.</returns>
    internal static int DefaultIndex(MessageBoxButton button, MessageBoxResult defaultResult)
    {
        var index = Array.IndexOf(ButtonsOf(button), defaultResult);
        return index < 0 ? 0 : index;
    }

    /// <summary>Gets the result reported when the user closes the box without choosing a button.</summary>
    /// <param name="button">The button set.</param>
    /// <returns>The result Windows reports for the close box.</returns>
    internal static MessageBoxResult CloseResult(MessageBoxButton button) => button switch
    {
        MessageBoxButton.OK => MessageBoxResult.OK,
        MessageBoxButton.AbortRetryIgnore => MessageBoxResult.Ignore,
        MessageBoxButton.YesNo => MessageBoxResult.No,
        _ => MessageBoxResult.Cancel,
    };

    /// <summary>Gets the display text of a button, with a mnemonic.</summary>
    /// <param name="result">The result the button returns.</param>
    /// <returns>The label.</returns>
    private static string Label(MessageBoxResult result) => result switch
    {
        MessageBoxResult.Cancel => "_Cancel",
        MessageBoxResult.Abort => "_Abort",
        MessageBoxResult.Retry => "_Retry",
        MessageBoxResult.Ignore => "_Ignore",
        MessageBoxResult.Yes => "_Yes",
        MessageBoxResult.No => "_No",
        MessageBoxResult.TryAgain => "_Try Again",
        MessageBoxResult.Continue => "_Continue",
        _ => "_OK",
    };

    /// <summary>Gets the GTK message type for an icon.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>The GTK type.</returns>
    private static int GtkType(MessageBoxImage icon) => icon switch
    {
        MessageBoxImage.Error => GtkError,
        MessageBoxImage.Question => GtkQuestion,
        MessageBoxImage.Warning => GtkWarning,
        MessageBoxImage.Information => GtkInfo,
        _ => GtkOther,
    };

    /// <summary>Shows the message box with the Win32 message box.</summary>
    /// <param name="owner">The optional owner window.</param>
    /// <param name="text">The message text.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The default result.</param>
    /// <param name="options">The options.</param>
    /// <returns>The button the user chose.</returns>
    private static MessageBoxResult PresentWindows(Window? owner, string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        nint handle = 0;
        if ((options & (MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly)) == 0)
        {
            handle = owner is null ? NativeMethods.GetActiveWindow() : new WindowInteropHelper(owner).Handle;
        }

        var defaultButton = DefaultIndex(button, defaultResult) * DefaultButtonStep;
        return FromWin32(NativeMethods.ShowMessageBox(handle, text, caption, (int)button | (int)icon | defaultButton | (int)options));
    }

    /// <summary>Shows the message box on the shared GTK dispatcher while pumping the caller.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The default result.</param>
    /// <param name="options">The options.</param>
    /// <returns>The button the user chose.</returns>
    private static MessageBoxResult PresentGtk(string text, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
        => GtkSharedDispatcher.Invoke(cancellationToken => PresentGtkCore(text, caption, button, icon, defaultResult, options, cancellationToken));

    /// <summary>Owns the native message dialog entirely on the GTK dispatcher.</summary>
    /// <param name="text">The message text.</param>
    /// <param name="caption">The title bar caption.</param>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The default result.</param>
    /// <param name="options">The options.</param>
    /// <param name="cancellationToken">Cancels the dialog when its caller shuts down.</param>
    /// <returns>The button the user chose, or the close result after cancellation.</returns>
    private static MessageBoxResult PresentGtkCore(
        string text,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options,
        CancellationToken cancellationToken)
    {
        using var lifetime = new GtkDialogOwnerLifetime(null, cancellationToken);
        if (lifetime.IsCancelled)
        {
            return CloseResult(button);
        }

        var buttons = ButtonsOf(button);
        var dialog = NativeMethods.CreateMessage(0, GtkModal, GtkType(icon), 0, "%s", text);
        try
        {
            NativeMethods.SetTitle(dialog, caption);
            if ((options & MessageBoxOptions.RtlReading) != 0)
            {
                NativeMethods.SetDirection(dialog, GtkRightToLeft);
            }

            foreach (var result in buttons)
            {
                _ = NativeMethods.AddButton(dialog, Label(result), (int)result);
            }

            NativeMethods.DefaultResponse(dialog, (int)buttons[DefaultIndex(button, defaultResult)]);
            var response = GtkDialogLoop.Run(dialog, lifetime: lifetime);
            return Array.IndexOf(buttons, (MessageBoxResult)response) >= 0 ? (MessageBoxResult)response : CloseResult(button);
        }
        finally
        {
            NativeMethods.Destroy(dialog);
        }
    }
}
