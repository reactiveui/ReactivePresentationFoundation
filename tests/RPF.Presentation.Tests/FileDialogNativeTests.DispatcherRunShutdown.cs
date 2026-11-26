// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks an active chooser nested inside an existing dispatcher frame.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Both chooser ownership modes survive started shutdown until cancellation in an outer frame.</summary>
    /// <param name="owned">Whether the chooser has a managed application owner.</param>
    /// <returns>The asynchronous assertions over the actual GTK chooser.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFolderDialogShutdownInsideDispatcherRun(bool owned)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var completion = new TaskCompletionSource<(ActiveShutdownObservation Dialog, bool FinishedAtDialogReturn, bool FinishedAfterRun)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var observation = new ActiveShutdownObservation();
                var finishedAtDialogReturn = true;
                var finishedAfterRun = false;
                void Run(Window? owner)
                {
                    var dispatcher = Dispatcher.CurrentDispatcher;
                    _ = dispatcher.BeginInvoke(() =>
                    {
                        RunActiveFolderShutdown(owner, observation);
                        finishedAtDialogReturn = dispatcher.HasShutdownFinished;
                    });
                    Dispatcher.Run();
                    finishedAfterRun = dispatcher.HasShutdownFinished;
                }

                if (owned)
                {
                    FileDialogOwnerTests.WithApplicationOwner(Run);
                }
                else
                {
                    Run(null);
                }

                completion.SetResult((observation, finishedAtDialogReturn, finishedAfterRun));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.Dialog.ChooserSeen).IsTrue();
        await Assert.That(actual.Dialog.ShutdownReturned).IsFalse();
        await Assert.That(actual.Dialog.SurvivedShutdown).IsTrue();
        await Assert.That(actual.Dialog.CancelSubmitted).IsTrue();
        await Assert.That(actual.Dialog.Result).IsFalse();
        await Assert.That(actual.Dialog.CallbackCount).IsEqualTo(0);
        await Assert.That(actual.FinishedAtDialogReturn).IsFalse();
        await Assert.That(actual.FinishedAfterRun).IsTrue();
    }
}
