// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>
/// Describes how a message box is shown as an NSAlert: the style, the texts, the buttons in the order they are added, and which buttons answer
/// Return and Escape. It uses no AppKit type, so it is tested on every platform.
/// </summary>
internal sealed class MacMessageBoxPlan
{
    /// <summary>The value an alert returns for its first button; the following buttons return the next values.</summary>
    internal const long FirstButtonResponse = 1000;

    /// <summary>The key equivalent that answers a button with the Return key.</summary>
    internal const string ReturnKey = "\r";

    /// <summary>The key equivalent that answers a button with the Escape key.</summary>
    internal const string EscapeKey = "\u001b";

    /// <summary>Initializes a new instance of the <see cref="MacMessageBoxPlan"/> class.</summary>
    /// <param name="style">The style of the alert.</param>
    /// <param name="messageText">The bold text of the alert.</param>
    /// <param name="informativeText">The text under it.</param>
    /// <param name="buttons">The results of the buttons in the order they are added to the alert.</param>
    /// <param name="defaultIndex">The index of the button that answers Return.</param>
    /// <param name="escapeIndex">The index of the button that answers Escape.</param>
    /// <param name="closeResult">The result when the alert is closed without a button.</param>
    private MacMessageBoxPlan(MacAlertStyle style, string messageText, string informativeText, MessageBoxResult[] buttons, int defaultIndex, int escapeIndex, MessageBoxResult closeResult)
    {
        Style = style;
        MessageText = messageText;
        InformativeText = informativeText;
        Buttons = buttons;
        DefaultIndex = defaultIndex;
        EscapeIndex = escapeIndex;
        CloseResult = closeResult;
    }

    /// <summary>Gets the style of the alert.</summary>
    internal MacAlertStyle Style { get; }

    /// <summary>Gets the bold text of the alert: the caption of the message box, or its text when it has no caption.</summary>
    internal string MessageText { get; }

    /// <summary>Gets the text under the bold text: the text of the message box when it has a caption.</summary>
    internal string InformativeText { get; }

    /// <summary>Gets the results of the buttons in the order they are added to the alert; the first button is the rightmost.</summary>
    internal MessageBoxResult[] Buttons { get; }

    /// <summary>Gets the index in <see cref="Buttons"/> of the button that answers Return.</summary>
    internal int DefaultIndex { get; }

    /// <summary>Gets the index in <see cref="Buttons"/> of the button that answers Escape.</summary>
    internal int EscapeIndex { get; }

    /// <summary>Gets the result when the alert is closed without a button, which is what Windows reports for the close box.</summary>
    internal MessageBoxResult CloseResult { get; }

    /// <summary>Gets how the texts are aligned: to the right edge for <see cref="MessageBoxOptions.RightAlign"/>, otherwise as the alert does.</summary>
    internal MacAlertTextAlignment TextAlignment { get; init; }

    /// <summary>Gets a value indicating whether the texts are written from right to left, which <see cref="MessageBoxOptions.RtlReading"/> asks for.</summary>
    internal bool IsRightToLeft { get; init; }

    /// <summary>Plans the alert of a message box.</summary>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The requested default result; a result outside the set selects the first button in reading order.</param>
    /// <param name="caption">The caption.</param>
    /// <param name="text">The text.</param>
    /// <param name="options">
    /// The options. Only <see cref="MessageBoxOptions.RightAlign"/> and <see cref="MessageBoxOptions.RtlReading"/> change an alert:
    /// <see cref="MessageBoxOptions.DefaultDesktopOnly"/> and <see cref="MessageBoxOptions.ServiceNotification"/> name Windows window stations and desktops,
    /// and an alert always shows on the desktop of the user.
    /// </param>
    /// <returns>The plan.</returns>
    internal static MacMessageBoxPlan Create(
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        string caption,
        string text,
        MessageBoxOptions options = MessageBoxOptions.None)
    {
        // The buttons read from left to right as on Windows, and an alert puts its first button on the right.
        var reading = ReadingOrder(button);
        var buttons = new MessageBoxResult[reading.Length];
        for (var i = 0; i < reading.Length; i++)
        {
            buttons[i] = reading[reading.Length - 1 - i];
        }

        var readingDefault = Math.Max(0, Array.IndexOf(reading, defaultResult));
        var close = CloseResultOf(button);
        var hasCaption = !string.IsNullOrEmpty(caption);
        return new(
            StyleOf(icon),
            hasCaption ? caption : text,
            hasCaption ? text : string.Empty,
            buttons,
            reading.Length - 1 - readingDefault,
            Array.IndexOf(buttons, close),
            close)
        {
            TextAlignment = (options & MessageBoxOptions.RightAlign) != 0 ? MacAlertTextAlignment.Right : MacAlertTextAlignment.Natural,
            IsRightToLeft = (options & MessageBoxOptions.RtlReading) != 0,
        };
    }

    /// <summary>Gets the title of a button.</summary>
    /// <param name="result">The result the button returns.</param>
    /// <returns>The title.</returns>
    internal static string TitleOf(MessageBoxResult result) => result switch
    {
        MessageBoxResult.Cancel => "Cancel",
        MessageBoxResult.Abort => "Abort",
        MessageBoxResult.Retry => "Retry",
        MessageBoxResult.Ignore => "Ignore",
        MessageBoxResult.Yes => "Yes",
        MessageBoxResult.No => "No",
        MessageBoxResult.TryAgain => "Try Again",
        MessageBoxResult.Continue => "Continue",
        _ => "OK",
    };

    /// <summary>Gets the key equivalent of a button.</summary>
    /// <param name="index">The index of the button in <see cref="Buttons"/>.</param>
    /// <returns>Return for the default button, Escape for the button that closes the box, otherwise none.</returns>
    internal string KeyEquivalentOf(int index)
    {
        if (index == DefaultIndex)
        {
            return ReturnKey;
        }

        return index == EscapeIndex ? EscapeKey : string.Empty;
    }

    /// <summary>Gets the result of the answer of an alert.</summary>
    /// <param name="response">The value the alert returned: that of the first button plus the index of the button.</param>
    /// <returns>The result of the button, or the result of closing the box when the value names no button.</returns>
    internal MessageBoxResult ResultOf(long response)
    {
        var index = response - FirstButtonResponse;
        return index >= 0 && index < Buttons.Length ? Buttons[index] : CloseResult;
    }

    /// <summary>Gets the buttons of a set in reading order, from left to right.</summary>
    /// <param name="button">The button set.</param>
    /// <returns>The results the buttons return.</returns>
    private static MessageBoxResult[] ReadingOrder(MessageBoxButton button) => button switch
    {
        MessageBoxButton.OKCancel => [MessageBoxResult.OK, MessageBoxResult.Cancel],
        MessageBoxButton.AbortRetryIgnore => [MessageBoxResult.Abort, MessageBoxResult.Retry, MessageBoxResult.Ignore],
        MessageBoxButton.YesNoCancel => [MessageBoxResult.Yes, MessageBoxResult.No, MessageBoxResult.Cancel],
        MessageBoxButton.YesNo => [MessageBoxResult.Yes, MessageBoxResult.No],
        MessageBoxButton.RetryCancel => [MessageBoxResult.Retry, MessageBoxResult.Cancel],
        MessageBoxButton.CancelTryContinue => [MessageBoxResult.Cancel, MessageBoxResult.TryAgain, MessageBoxResult.Continue],
        _ => [MessageBoxResult.OK],
    };

    /// <summary>Gets the result Windows reports when the box is closed without choosing a button.</summary>
    /// <param name="button">The button set.</param>
    /// <returns>The result.</returns>
    private static MessageBoxResult CloseResultOf(MessageBoxButton button) => button switch
    {
        MessageBoxButton.OK => MessageBoxResult.OK,
        MessageBoxButton.AbortRetryIgnore => MessageBoxResult.Ignore,
        MessageBoxButton.YesNo => MessageBoxResult.No,
        _ => MessageBoxResult.Cancel,
    };

    /// <summary>Gets the alert style of an icon. An alert has no question or empty icon, so those show the information style.</summary>
    /// <param name="icon">The icon.</param>
    /// <returns>The style.</returns>
    private static MacAlertStyle StyleOf(MessageBoxImage icon) => icon switch
    {
        MessageBoxImage.Error => MacAlertStyle.Critical,
        MessageBoxImage.Warning => MacAlertStyle.Warning,
        _ => MacAlertStyle.Informational,
    };
}
