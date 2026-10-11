// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Checks nested native dialogs and dispatcher failures crossing the native modal boundary.</summary>
public sealed partial class OpenFolderDialogWindowsNativeTests
{
    /// <summary>A second dialog opened by admitted dispatcher work pumps timers and leaves the outer dialog usable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeDispatcherWorkCanOpenAnotherFolderDialog()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var observation = await OnOwnerThread(() => ShowNestedDialogs(root.FullName));
            await Assert.That(observation.InnerResult).IsTrue();
            await Assert.That(observation.OuterResult).IsTrue();
            await Assert.That(observation.InnerName).IsEqualTo(Path.Combine(root.FullName, FirstName));
            await Assert.That(observation.OuterName).IsEqualTo(Path.Combine(root.FullName, SecondName));
            await Assert.That(observation.TicksDuringInner).IsGreaterThan(0);
            await Assert.That(observation.OwnerThread).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>An unhandled timer exception closes the native picker, preserves the exception and permits retry.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeUnhandledDispatcherExceptionClosesPickerAndAllowsRetry()
    {
        if (!Enabled())
        {
            Skip.Test(SkipReason);
            return;
        }

        var root = CreateFolders();
        try
        {
            var previous = Path.Combine(root.FullName, FirstName);
            var observation = await OnOwnerThread(() => ShowWithThrowingTimer(root.FullName, previous));
            await Assert.That(observation.Actual).IsSameReferenceAs(observation.Expected);
            await Assert.That(observation.Restored).IsEqualTo(previous);
            await Assert.That(observation.Retry).IsTrue();
            await Assert.That(observation.Selected).IsEqualTo(previous);
            await Assert.That(observation.OwnerThread).IsTrue();
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Starts a nested picker from work admitted by the outer picker.</summary>
    /// <param name="root">The owned parent directory.</param>
    /// <returns>The selections and timer observations from both modal loops.</returns>
    private static (bool? InnerResult, bool? OuterResult, string InnerName, string OuterName, int TicksDuringInner, bool OwnerThread) ShowNestedDialogs(string root)
    {
        var outer = CreateDialog(root, "outer after nested - select two folders");
        var inner = CreateDialog(root, "inner from dispatcher - wait then select first");
        var owner = Thread.CurrentThread;
        var ownerThread = true;
        var ticks = 0;
        var ticksBeforeInner = 0;
        var ticksAtInnerAcceptance = 0;
        bool? innerResult = null;
        const int TimerIntervalMilliseconds = 50;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ticks++;
            ownerThread &= Thread.CurrentThread == owner;
        };
        inner.FolderOk += (_, _) => ticksAtInnerAcceptance = ticks;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(new(() =>
        {
            ticksBeforeInner = ticks;
            innerResult = inner.ShowDialog();
        }));
        timer.Start();
        try
        {
            var outerResult = outer.ShowDialog();
            return (InnerResult: innerResult, OuterResult: outerResult,
                InnerName: inner.FolderName, OuterName: outer.FolderName,
                TicksDuringInner: ticksAtInnerAcceptance - ticksBeforeInner, OwnerThread: ownerThread);
        }
        finally
        {
            timer.Stop();
        }
    }

    /// <summary>Throws from owner-dispatcher work while the native modal loop owns the thread.</summary>
    /// <param name="root">The owned parent directory.</param>
    /// <param name="previous">The selection to preserve on failure.</param>
    /// <returns>The exception, selection and retry observations.</returns>
    private static (IOException Expected, IOException? Actual, string Restored, bool? Retry, string Selected, bool OwnerThread) ShowWithThrowingTimer(string root, string previous)
    {
        var dialog = CreateDialog(root, "timer exception - closes automatically");
        dialog.FolderName = previous;
        var owner = Thread.CurrentThread;
        var ownerThread = false;
        var expected = new IOException("Native modal dispatcher failure");
        IOException? actual = null;
        const int TimerIntervalMilliseconds = 50;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TimerIntervalMilliseconds) };
        timer.Tick += (_, _) =>
        {
            ownerThread = Thread.CurrentThread == owner;
            throw expected;
        };
        timer.Start();
        try
        {
            _ = dialog.ShowDialog();
        }
        catch (IOException error)
        {
            actual = error;
        }
        finally
        {
            timer.Stop();
        }

        var restored = dialog.FolderName;
        dialog.Title = "RPF native folder - timer exception retry - select first";
        var retry = dialog.ShowDialog();
        return (Expected: expected, Actual: actual, Restored: restored, Retry: retry, Selected: dialog.FolderName, OwnerThread: ownerThread);
    }
}
