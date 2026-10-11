// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Shows a message box as a Cocoa alert while continuing the RPF dispatcher.</summary>
internal static class MacMessageBox
{
    /// <summary>The event-pump interval in milliseconds.</summary>
    private const int PumpInterval = 10;

    /// <summary>Limits managed work performed by one native modal timer tick.</summary>
    private const int ModalOperationBurst = 32;

    /// <summary>Shows the alert of a message box and waits until the user has answered it.</summary>
    /// <param name="owner">The Cocoa window the alert is a sheet of, or null for an alert that blocks the application.</param>
    /// <param name="text">The message.</param>
    /// <param name="caption">The title.</param>
    /// <param name="button">The button set.</param>
    /// <param name="icon">The icon.</param>
    /// <param name="defaultResult">The button that answers Return.</param>
    /// <param name="options">The options; right alignment and right-to-left reading reach the texts of the alert, the others have no meaning on macOS.</param>
    /// <returns>The button the user chose.</returns>
    /// <exception cref="InvalidOperationException">The call is not made on the main thread.</exception>
    internal static MessageBoxResult Show(
        NSWindow? owner,
        string text,
        string caption,
        MessageBoxButton button,
        MessageBoxImage icon,
        MessageBoxResult defaultResult,
        MessageBoxOptions options)
    {
        if (!NSThread.IsMain)
        {
            throw new InvalidOperationException("A macOS message box must be shown on the main thread.");
        }

        var plan = MacMessageBoxPlan.Create(button, icon, defaultResult, caption, text, options);
        using var alert = new NSAlert
        {
            AlertStyle = plan.Style switch
            {
                MacAlertStyle.Critical => NSAlertStyle.Critical,
                MacAlertStyle.Warning => NSAlertStyle.Warning,
                _ => NSAlertStyle.Informational,
            },
            MessageText = plan.MessageText,
            InformativeText = plan.InformativeText,
        };
        foreach (var result in plan.Buttons)
        {
            _ = alert.AddButton(MacMessageBoxPlan.TitleOf(result));
        }

        var buttons = alert.Buttons;
        for (var i = 0; i < buttons.Length; i++)
        {
            buttons[i].KeyEquivalent = plan.KeyEquivalentOf(i);
        }

        ApplyTextOptions(alert, plan);

        var response = owner is null ? RunApplicationModal(alert) : RunSheet(alert, owner);
        return response is { } value ? plan.ResultOf(value) : plan.CloseResult;
    }

    /// <summary>Aligns the texts of an alert to the right edge and sets their writing direction, as the options of the message box ask.</summary>
    /// <param name="alert">The alert.</param>
    /// <param name="plan">The plan of the alert.</param>
    private static void ApplyTextOptions(NSAlert alert, MacMessageBoxPlan plan)
    {
        if (plan.TextAlignment == MacAlertTextAlignment.Natural && !plan.IsRightToLeft)
        {
            return;
        }

        ApplyTextOptions(alert.Window.ContentView, plan);
    }

    /// <summary>Applies the alignment and the writing direction to the text fields of a view and of its subviews that show the texts of the alert.</summary>
    /// <param name="view">The view.</param>
    /// <param name="plan">The plan of the alert.</param>
    private static void ApplyTextOptions(NSView? view, MacMessageBoxPlan plan)
    {
        if (view is null)
        {
            return;
        }

        if (view is NSTextField field && IsAlertText(field, plan))
        {
            field.BaseWritingDirection = plan.IsRightToLeft ? NSWritingDirection.RightToLeft : NSWritingDirection.Natural;
            field.Alignment = plan.TextAlignment == MacAlertTextAlignment.Right ? NSTextAlignment.Right : NSTextAlignment.Natural;
            return;
        }

        var subviews = view.Subviews;
        for (var i = 0; i < subviews.Length; i++)
        {
            ApplyTextOptions(subviews[i], plan);
        }
    }

    /// <summary>Checks whether a text field shows the bold text or the informative text of the alert.</summary>
    /// <param name="field">The text field.</param>
    /// <param name="plan">The plan of the alert.</param>
    /// <returns>True when the field shows one of the texts.</returns>
    private static bool IsAlertText(NSTextField field, MacMessageBoxPlan plan) =>
        field.StringValue == plan.MessageText || (plan.InformativeText.Length > 0 && field.StringValue == plan.InformativeText);

    /// <summary>Runs an alert in AppKit's application-modal event loop, servicing managed dispatcher work from a timer.</summary>
    /// <param name="alert">The alert.</param>
    /// <returns>The value the alert returned; null when the dispatcher stopped.</returns>
    private static long? RunApplicationModal(NSAlert alert)
    {
        if (PresentationRuntime.IsDispatcherStopping)
        {
            return null;
        }

        var application = NSApplication.SharedApplication;
        var window = alert.Window;
        var pump = new FolderDialogModalPump(
            () => application.ModalWindow?.Handle == window.Handle,
            static () => PresentationRuntime.PumpNativeModalDispatcher(ModalOperationBurst, CancellationToken.None),
            application.AbortModal,
            CancellationToken.None,
            static () => PresentationRuntime.IsDispatcherStopping);
        using var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PumpInterval), _ => pump.Tick());
        NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
        long response;
        try
        {
            response = alert.RunModal();
        }
        finally
        {
            timer.Invalidate();
        }

        pump.ThrowIfFailed();
        return response;
    }

    /// <summary>Shows an alert as a sheet of its owner and runs a dispatcher frame until the user has answered it.</summary>
    /// <param name="alert">The alert.</param>
    /// <param name="owner">The window that holds the sheet.</param>
    /// <returns>The value the alert returned; null when the dispatcher stopped.</returns>
    private static long? RunSheet(NSAlert alert, NSWindow owner)
    {
        using var sheetFrame = new FolderDialogSheetFrame();
        var frame = sheetFrame.Frame;
        long? response = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PumpInterval) };
        timer.Tick += static (_, _) => MacWindow.PumpEvents();
        try
        {
            if (!sheetFrame.TryBegin(() => alert.BeginSheetForResponse(owner, Answer), CancellationToken.None))
            {
                return null;
            }

            sheetFrame.Run(timer);
            return response;
        }
        finally
        {
            timer.Stop();
        }

        void Answer(IntPtr answer)
        {
            response = (long)answer;
            frame.Continue = false;
        }
    }
}
