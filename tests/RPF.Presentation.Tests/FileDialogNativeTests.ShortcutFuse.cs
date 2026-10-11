// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The environment variable opting into the isolated FUSE shortcut scenario.</summary>
    private const string ShortcutFuseVariable = "RPF_FOLDER_SHORTCUT_FUSE_TESTS";

    /// <summary>Checks whether a pending native shortcut lookup leaves Cancel responsive.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingNativeShortcutLookupAllowsCancel()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable(ShortcutFuseVariable) != "1")
        {
            Skip.Test("Run with an isolated Linux display and RPF_FOLDER_SHORTCUT_FUSE_TESTS=1.");
            return;
        }

        var dataDirectory = Environment.GetEnvironmentVariable(DataHomeVariable);
        var stateDirectory = Environment.GetEnvironmentVariable("XDG_STATE_HOME");
        if (!IsIsolatedRecentDirectory(dataDirectory, Path.GetTempPath()) || !GlibUsesRecentDirectory(dataDirectory!) ||
            !IsIsolatedRecentDirectory(stateDirectory, Path.GetTempPath()) || string.Equals(stateDirectory, dataDirectory, StringComparison.Ordinal))
        {
            Skip.Test("Set XDG_DATA_HOME and XDG_STATE_HOME to separate fresh rpf-dialog-test-* temporary directories.");
            return;
        }

        Exception? failure = null;
        ShortcutFuseResult result = default;
        var thread = new Thread(() =>
        {
            try
            {
                result = RunOnGtkWorker(ExercisePendingNativeShortcut);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        await Assert.That(result.Paused).IsTrue();
        await Assert.That(result.PendingRequestObserved).IsTrue();
        await Assert.That(result.CancelClicked).IsTrue();
        await Assert.That(result.Accepted).IsFalse();
        await Assert.That(result.WatchdogResumed).IsFalse();
    }

    /// <summary>Pauses the mounted filesystem after the worker's check and drives the real chooser.</summary>
    /// <returns>The observed cancellation and filesystem state.</returns>
    private static ShortcutFuseResult ExercisePendingNativeShortcut()
    {
        using var filesystem = FuseGate.TryCreate(static lower => _ = Directory.CreateDirectory(Path.Combine(lower, "shortcut")))
            ?? throw new InvalidOperationException("The focused test requires an available FUSE overlay mount.");
        var shortcut = Path.Combine(filesystem.MountPath, "shortcut");
        var model = new OpenFolderDialog { AddToRecent = false };
        model.CustomPlaces.Add(new(shortcut));
        var paused = 0;
        var pending = false;
        var clicked = false;
        Func<string, bool> exists = path =>
        {
            var found = Directory.Exists(path);
            if (found)
            {
                filesystem.Pause();
                Volatile.Write(ref paused, 1);
            }

            return found;
        };
        using var backend = (IDisposable)Activator.CreateInstance(Backend, BindingFlags.Instance | BindingFlags.NonPublic, null, [model, null, null, null, null, exists], null)!;
        try
        {
            var accepted = Drive(() => (bool)InvokeBackend(backend, "Show")!, (window, message, tick) =>
            {
                if (message || clicked || tick < SelectionTick || Volatile.Read(ref paused) == 0 || filesystem.WaitingRequests == 0)
                {
                    return;
                }

                pending = true;
                var cancel = NativeMethods.ResponseWidget(window, Cancel);
                if (cancel != 0 && NativeMethods.CustomPlaceSensitive(cancel) != 0)
                {
                    clicked = true;
                    NativeMethods.ClickButton(cancel);
                }
            });
            return new(paused != 0, pending, clicked, accepted, filesystem.TimedOut);
        }
        finally
        {
            filesystem.Resume();
        }
    }

    /// <summary>Captures the observable state before the paused filesystem is resumed.</summary>
    /// <param name="Paused">Whether the worker paused the filesystem.</param>
    /// <param name="PendingRequestObserved">Whether an outstanding FUSE request was seen.</param>
    /// <param name="CancelClicked">Whether the GTK Cancel button was clicked.</param>
    /// <param name="Accepted">Whether the chooser accepted.</param>
    /// <param name="WatchdogResumed">Whether the external watchdog had to resume the server.</param>
    private readonly record struct ShortcutFuseResult(bool Paused, bool PendingRequestObserved, bool CancelClicked, bool Accepted, bool WatchdogResumed);
}
