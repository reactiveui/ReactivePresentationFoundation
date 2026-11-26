// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.OpenFolderManagedContract;

/// <summary>Observes native folder-dialog admission during dispatcher shutdown.</summary>
[NotInParallel]
public sealed class OpenFolderShutdownOracleTests
{
    /// <summary>The deadline for closing the interactive chooser.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Shows a folder chooser from the shutdown-started callback on a fresh STA thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FolderDialogCanBeCancelledDuringShutdownStarted()
    {
        if (!OperatingSystem.IsWindows() || Environment.GetEnvironmentVariable("RPF_FOLDER_SHUTDOWN_ORACLE") != "1")
        {
            Skip.Test("Requires an interactive Windows desktop and RPF_FOLDER_SHUTDOWN_ORACLE=1.");
            return;
        }

        var completion = new TaskCompletionSource<(bool? Result, bool Started, bool Finished, int FolderOk)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                dispatcher.ShutdownStarted += (_, _) =>
                {
                    var dialog = new OpenFolderDialog { Title = "RPF folder shutdown oracle", AddToRecent = false };
                    var count = 0;
                    dialog.FolderOk += (_, _) => count++;
                    var started = dispatcher.HasShutdownStarted;
                    var finished = dispatcher.HasShutdownFinished;
                    var result = dialog.ShowDialog();
                    _ = completion.TrySetResult((result, started, finished, count));
                };
                dispatcher.InvokeShutdown();
            }
            catch (Exception exception)
            {
                _ = completion.TrySetException(exception);
            }
        }) { IsBackground = true };
        caller.SetApartmentState(ApartmentState.STA);
        caller.Start();

        var observation = await completion.Task.WaitAsync(Timeout);
        await Assert.That(observation.Result).IsFalse();
        await Assert.That(observation.Started).IsFalse();
        await Assert.That(observation.Finished).IsFalse();
        await Assert.That(observation.FolderOk).IsEqualTo(0);
    }
}
