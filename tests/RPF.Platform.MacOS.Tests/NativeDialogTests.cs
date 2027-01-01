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

    /// <summary>Uses the AppKit English dictionary to check and suggest a word.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnglishDictionarySuggestsCorrection()
    {
        const string Word = "spelling";
        var result = await AppKitThread.RunAsync(static () =>
        {
            const string Language = "en-US";
            const string Misspelled = "speling";
            using var checker = new MacSpellCheckBackend(new MacNativeSpellChecker());
            var supported = checker.CanCheck(Language);
            var correct = checker.IsCorrect(Language, Word);
            var incorrect = checker.IsCorrect(Language, Misspelled);
            var suggestions = checker.Suggest(Language, Misspelled);
            return (supported, correct, incorrect, suggestions);
        });

        await Assert.That(result.supported).IsTrue();
        await Assert.That(result.correct).IsTrue();
        await Assert.That(result.incorrect).IsFalse();
        await Assert.That(result.suggestions).Contains(Word);
    }

    /// <summary>Accepts the native print panel and verifies the ticket returned to the caller without submitting a job.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AcceptedPrintPanelReturnsTicket()
    {
        const int Copies = 2;
        var result = await AppKitThread.RunAsync(static () =>
        {
            var ticket = new System.Printing.PrintTicket { CopyCount = Copies };
            var request = new PrintDialogRequest { PrintTicket = ticket };
            using var timer = RespondToModalWindow(1);
            var outcome = new MacPrintDialogService().Show(null, request);
            return (outcome, Original: ticket.CopyCount, Returned: request.PrintTicket?.CopyCount, Reused: ReferenceEquals(ticket, request.PrintTicket));
        });

        await Assert.That(result.outcome).IsEqualTo(PrintDialogOutcome.Print);
        await Assert.That(result.Reused).IsFalse();
        await Assert.That(result.Original).IsEqualTo(Copies);
        await Assert.That(result.Returned).IsEqualTo(Copies);
    }

    /// <summary>Captures the public dialog's accepted ticket for the isolated print job test.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureAcceptedPrintTicket()
    {
        const int Copies = 2;
        var path = Environment.GetEnvironmentVariable("RPF_ACCEPTED_PRINT_TICKET");
        if (string.IsNullOrEmpty(path))
        {
            Skip.Test("Requires a temporary output path for the paired print job test.");
            return;
        }

        var result = await AppKitThread.RunAsync(() =>
        {
            var service = PresentationRuntime.PrintDialogService;
            try
            {
                PresentationRuntime.PrintDialogService = new MacPrintDialogService();
                var original = new System.Printing.PrintTicket { CopyCount = Copies };
                var dialog = new System.Windows.Controls.PrintDialog { PrintTicket = original };
                using var timer = RespondToModalWindow(1);
                var accepted = dialog.ShowDialog();
                var ticket = dialog.PrintTicket;
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
                ticket.SaveTo(stream);
                return (accepted, Reused: ReferenceEquals(original, ticket), ticket.CopyCount, ticket.Collation);
            }
            finally
            {
                PresentationRuntime.PrintDialogService = service;
            }
        });

        await Assert.That(result.accepted).IsTrue();
        await Assert.That(result.Reused).IsFalse();
        await Assert.That(result.CopyCount).IsEqualTo(Copies);
        await Assert.That(result.Collation).IsNotNull();
    }

    /// <summary>Converts a borrowed AppKit cursor without transferring ownership of the shared NSCursor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeCursorSurvivesManagedCursorDisposal()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var previous = NativeCursorHandles.Reader;
            var reader = new MacCursorHandleReader();
            NativeCursorHandles.Reader = reader;
            try
            {
                var source = NSCursor.ArrowCursor;
                var size = source.Image.Size;
                var hotSpot = source.HotSpot;
                using var handle = new BorrowedCursorHandle(source.Handle);
                var read = reader.TryRead(handle, out var width, out var height, out var x, out var y, out var pixels);
                using var cursor = System.Windows.Interop.CursorInteropHelper.Create(handle);
                var open = !handle.IsClosed;
                cursor.Dispose();
                return (read, open, handle.IsClosed, width, height, x, y, pixels.Length,
                    ExpectedWidth: (int)Math.Ceiling(size.Width), ExpectedHeight: (int)Math.Ceiling(size.Height),
                    ExpectedX: (int)hotSpot.X, ExpectedY: (int)hotSpot.Y, Alive: source.Image.Size == size);
            }
            finally
            {
                NativeCursorHandles.Reader = previous;
            }
        });

        await Assert.That(result.read).IsTrue();
        await Assert.That(result.open).IsTrue();
        await Assert.That(result.IsClosed).IsTrue();
        await Assert.That(result.Alive).IsTrue();
        await Assert.That(result.width).IsEqualTo(result.ExpectedWidth);
        await Assert.That(result.height).IsEqualTo(result.ExpectedHeight);
        await Assert.That(result.x).IsEqualTo(result.ExpectedX);
        await Assert.That(result.y).IsEqualTo(result.ExpectedY);
        await Assert.That(result.Length).IsEqualTo(result.width * result.height * MacPixels.BytesPerPixel);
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

    /// <summary>Wraps an Objective-C object pointer without interpreting it as a Unix file descriptor.</summary>
    private sealed class BorrowedCursorHandle : Microsoft.Win32.SafeHandles.SafeHandleZeroOrMinusOneIsInvalid
    {
        /// <summary>Initializes a new instance of the <see cref="BorrowedCursorHandle"/> class.</summary>
        /// <param name="cursor">The shared AppKit cursor.</param>
        internal BorrowedCursorHandle(nint cursor)
            : base(ownsHandle: false) => SetHandle(cursor);

        /// <inheritdoc/>
        protected override bool ReleaseHandle() => true;
    }
}
