// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>A veto rolls back the model, permits another folder, and does not prevent reopening.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeFolderVetoRetryAndReopenOperateCorrectly()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1" ||
            Environment.GetEnvironmentVariable("RPF_FOLDER_VETO_RETRY_REOPEN_TESTS") != "1")
        {
            Skip.Test("Run on an isolated Linux display with RPF_FILE_DIALOG_NATIVE_TESTS=1 and RPF_FOLDER_VETO_RETRY_REOPEN_TESTS=1.");
            return;
        }

        var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable);
        var stateDirectory = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(dataDirectory, Path.GetTempPath()) || !GlibUsesRecentDirectory(dataDirectory!) ||
            !IsIsolatedRecentDirectory(stateDirectory, Path.GetTempPath()) || string.Equals(dataDirectory, stateDirectory, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh, empty rpf-dialog-test-* directories directly under the temporary directory.");
            return;
        }

        Exception? failure = null;
        VetoRetryReopenObservation? observation = null;
        var thread = new Thread(() =>
        {
            try
            {
                observation = ExerciseVetoRetryReopen();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        await Assert.That(observation).IsNotNull();
        var actual = observation!;
        await Assert.That(actual.FirstResult).IsTrue();
        await Assert.That(actual.SecondResult).IsTrue();
        await Assert.That(actual.RollbackNames).IsEquivalentTo([actual.Previous]);
        await Assert.That(actual.FirstNames).IsEquivalentTo([actual.Second]);
        await Assert.That(actual.SecondNames).IsEquivalentTo([actual.First]);
        await Assert.That(actual.CallbackNames.SequenceEqual([actual.First, actual.Second, actual.First], StringComparer.Ordinal)).IsTrue();
        await Assert.That(actual.CallbackThreads.Length).IsEqualTo(actual.CallbackNames.Length);
        foreach (var callbackThread in actual.CallbackThreads)
        {
            await Assert.That(callbackThread).IsEqualTo(actual.OwnerThread);
        }

        await Assert.That(actual.RetryUsedSameChooser).IsTrue();
    }

    /// <summary>Runs the real chooser transactions and records callback and rollback observations.</summary>
    /// <returns>The observations for TUnit assertions outside the native loop.</returns>
    private static VetoRetryReopenObservation ExerciseVetoRetryReopen()
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-veto-retry-");
        try
        {
            var first = root.CreateSubdirectory("A 日本語 100%").FullName;
            var second = root.CreateSubdirectory("B distinct").FullName;
            var previous = root.CreateSubdirectory("previous").FullName;
            var dialog = new OpenFolderDialog { InitialDirectory = root.FullName, FolderName = previous, AddToRecent = false };
            var names = new List<string>();
            var threads = new List<int>();
            var callbackCount = 0;
            dialog.FolderOk += (_, args) =>
            {
                names.Add(dialog.FolderName);
                threads.Add(Environment.CurrentManagedThreadId);
                args.Cancel = names.Count == 1;
                Volatile.Write(ref callbackCount, names.Count);
            };
            var ownerThread = Environment.CurrentManagedThreadId;
            var retry = DriveVetoRetry(dialog, first, second, () => Volatile.Read(ref callbackCount));
            var firstNames = dialog.FolderNames;
            var secondResult = DriveReopenedFolder(dialog, first);
            return new(retry.Result, secondResult, first, second, previous, retry.Rollback, firstNames, dialog.FolderNames, [.. names], [.. threads], ownerThread, retry.SameChooser);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Drives the veto and accepted retry on the same chooser.</summary>
    /// <param name="dialog">The folder dialog.</param>
    /// <param name="first">The folder to veto.</param>
    /// <param name="second">The folder to accept.</param>
    /// <param name="readCallbackCount">Reads the completed callback count.</param>
    /// <returns>The result and rollback observations.</returns>
    private static (bool? Result, string[] Rollback, bool SameChooser) DriveVetoRetry(OpenFolderDialog dialog, string first, string second, Func<int> readCallbackCount)
    {
        string[] rollback = [];
        nint initialChooser = 0;
        var sameChooser = false;
        var submittedCount = 0;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            var count = readCallbackCount();
            if (tick == MaximumTicks - 1)
            {
                throw new InvalidOperationException(
                    $"Veto retry stalled: callbacks={count}, submitted={submittedCount}, ready={FolderChooserReady(window)}, " +
                    $"folder={CurrentFolder(window)}, selected={string.Join(';', SelectedNames(window))}, entry={EntryText(FindFolderNameEntry(window))}");
            }

            if (tick < SelectionTick || !FolderChooserReady(window) || submittedCount > count)
            {
                return;
            }

            if (count == 1 && rollback.Length == 0)
            {
                rollback = dialog.FolderNames;
                sameChooser = window == initialChooser;
            }

            var target = count == 0 ? first : second;
            _ = Call(SetFileNameMethod, window, target);
            if (!SelectedNames(window).SequenceEqual([target], StringComparer.Ordinal))
            {
                return;
            }

            if (count == 0)
            {
                initialChooser = window;
            }

            submittedCount++;
            ClickFolderSelect(window);
        });
        return (result, rollback, sameChooser);
    }

    /// <summary>Reopens the dialog and accepts the previously vetoed folder.</summary>
    /// <param name="dialog">The folder dialog.</param>
    /// <param name="first">The folder to accept.</param>
    /// <returns>The reopened dialog result.</returns>
    private static bool? DriveReopenedFolder(OpenFolderDialog dialog, string first)
    {
        var reopenedSubmitted = false;
        return Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (!message && tick == MaximumTicks - 1)
            {
                throw new InvalidOperationException(
                    $"Reopen stalled: submitted={reopenedSubmitted}, ready={FolderChooserReady(window)}, " +
                    $"folder={CurrentFolder(window)}, selected={string.Join(';', SelectedNames(window))}, entry={EntryText(FindFolderNameEntry(window))}");
            }

            if (message)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (reopenedSubmitted || tick < SelectionTick || !FolderChooserReady(window))
            {
                return;
            }

            _ = Call(SetFileNameMethod, window, first);
            if (!SelectedNames(window).SequenceEqual([first], StringComparer.Ordinal))
            {
                return;
            }

            reopenedSubmitted = true;
            ClickFolderSelect(window);
        });
    }

    /// <summary>The independently recorded native transaction observations.</summary>
    /// <param name="FirstResult">The retry transaction result.</param>
    /// <param name="SecondResult">The reopened transaction result.</param>
    /// <param name="First">The initially vetoed folder.</param>
    /// <param name="Second">The accepted retry folder.</param>
    /// <param name="Previous">The original model folder.</param>
    /// <param name="RollbackNames">The folders observed after veto rollback.</param>
    /// <param name="FirstNames">The folders after retry acceptance.</param>
    /// <param name="SecondNames">The folders after reopening.</param>
    /// <param name="CallbackNames">The folders seen by callbacks.</param>
    /// <param name="CallbackThreads">The callback thread identifiers.</param>
    /// <param name="OwnerThread">The dialog owner thread identifier.</param>
    /// <param name="RetryUsedSameChooser">Whether retry retained the original chooser.</param>
    private sealed record VetoRetryReopenObservation(
        bool? FirstResult,
        bool? SecondResult,
        string First,
        string Second,
        string Previous,
        string[] RollbackNames,
        string[] FirstNames,
        string[] SecondNames,
        string[] CallbackNames,
        int[] CallbackThreads,
        int OwnerThread,
        bool RetryUsedSameChooser);
}
