// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using AppKit;
using Foundation;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Exercises the AppKit backends on the process main thread without posting OS input.</summary>
[NotInParallel]
public sealed class NativeDialogTests
{
    /// <summary>Uses the real monitor list and current cursor for popup placement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PopupGeometryUsesAppKitScreenAndCursor()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var screens = NSScreen.Screens;
            var first = screens[0].Frame;
            var visible = screens[0].VisibleFrame;
            var monitors = MacWindow.GetMonitors();
            var available = MacWindow.TryGetCursorSize(out var size, out var hotSpot);
            var cursor = NSCursor.CurrentCursor;
            var image = cursor.Image.Size;
            var expected = new Rect(visible.X, first.Height - visible.Y - visible.Height, visible.Width, visible.Height);
            return (Count: monitors.Length, ScreenCount: screens.Length, monitors[0].WorkArea, expected, available, size, hotSpot,
                Image: new Size(image.Width, image.Height), Hot: new Point(cursor.HotSpot.X, cursor.HotSpot.Y));
        });

        await Assert.That(result.Count).IsEqualTo(result.ScreenCount);
        await Assert.That(result.WorkArea).IsEqualTo(result.expected);
        await Assert.That(result.available).IsTrue();
        await Assert.That(result.size).IsEqualTo(result.Image);
        await Assert.That(result.size.Width).IsGreaterThan(0);
        await Assert.That(result.hotSpot).IsEqualTo(result.Hot);
    }

    /// <summary>AppKit orders the three alert responses from Cancel to Yes.</summary>
    /// <param name="index">The zero-based native button index.</param>
    /// <param name="expected">The managed button.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, MessageBoxResult.Cancel)]
    [Arguments(1, MessageBoxResult.No)]
    [Arguments(2, MessageBoxResult.Yes)]
    public async Task AlertReturnsManagedButton(int index, MessageBoxResult expected)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            const int FirstAlertResponse = 1000;
            using var timer = RespondToModalWindow(FirstAlertResponse + index);
            return MacMessageBox.Show(null, "Body", "Title", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No, MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
        });
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Cancels the real print panel without submitting a job or changing the request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrintPanelCanCancelWithoutSubmitting()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var request = new PrintDialogRequest { UserPageRangeEnabled = true };
            using var timer = RespondToModalWindow(0);
            var outcome = new MacPrintDialogService().Show(null, request);
            return (outcome, request.PrintQueue, request.PrintTicket);
        });
        await Assert.That(result.outcome).IsEqualTo(PrintDialogOutcome.Cancel);
        await Assert.That(result.PrintQueue).IsNull();
        await Assert.That(result.PrintTicket).IsNull();
    }

    /// <summary>A veto of the delegate query leaves the process running.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationCanCancelLogoff()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var application = new Application();
            PresentationRuntime.ActivateApplication(application);
            ReasonSessionEnding? reason = null;
            void Cancel(object _, SessionEndingCancelEventArgs args)
            {
                reason = args.ReasonSessionEnding;
                args.Cancel = true;
            }

            using var handler = new MacApplicationDelegate();
            application.SessionEnding += Cancel;
            try
            {
                var response = handler.ApplicationShouldTerminate(NSApplication.SharedApplication);
                return (response, reason);
            }
            finally
            {
                application.SessionEnding -= Cancel;
            }
        });
        await Assert.That(result.response).IsEqualTo(NSApplicationTerminateReply.Cancel);
        await Assert.That(result.reason).IsEqualTo(ReasonSessionEnding.Logoff);
    }

    /// <summary>Stops only the test application's current modal session.</summary>
    /// <param name="response">The simulated AppKit response.</param>
    /// <returns>The timer owned by the calling test.</returns>
    private static NSTimer RespondToModalWindow(int response)
    {
        const int PollMilliseconds = 100;
        var timer = NSTimer.CreateRepeatingTimer(TimeSpan.FromMilliseconds(PollMilliseconds), tick =>
        {
            var app = NSApplication.SharedApplication;
            if (app.ModalWindow is not null)
            {
                tick.Invalidate();
                app.StopModalWithCode(response);
            }
        });
        NSRunLoop.Main.AddTimer(timer, NSRunLoopMode.ModalPanel);
        return timer;
    }
}
