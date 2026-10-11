// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks the modal notifications surrounding common dialogs.</summary>
public sealed class CommonDialogModalTests
{
    /// <summary>The dialog runs between the thread's modal entry and exit notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShowDialogSignalsModalAroundRunDialog()
    {
        var (trace, result, modal) = await RunOnThread(() =>
        {
            var events = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => events.Add($"enter:{ComponentDispatcher.IsThreadModal}");
            ComponentDispatcher.LeaveThreadModal += (_, _) => events.Add($"leave:{ComponentDispatcher.IsThreadModal}");
            var dialog = new ProbeDialog(() =>
            {
                events.Add($"run:{ComponentDispatcher.IsThreadModal}");
                return true;
            });
            var accepted = dialog.ShowDialog();
            return (string.Join(',', events), accepted, ComponentDispatcher.IsThreadModal);
        });

        await Assert.That(trace).IsEqualTo("enter:True,run:True,leave:False");
        await Assert.That(result).IsTrue();
        await Assert.That(modal).IsFalse();
    }

    /// <summary>Nested dialogs keep the outer modal state until the outer dialog exits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedDialogsSignalOnlyTheOuterModalEdges()
    {
        var trace = await RunOnThread(() =>
        {
            var events = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => events.Add("enter-nested");
            ComponentDispatcher.LeaveThreadModal += (_, _) => events.Add("leave-nested");
            var inner = new ProbeDialog(() =>
            {
                events.Add($"inner:{ComponentDispatcher.IsThreadModal}");
                return false;
            });
            var outer = new ProbeDialog(() =>
            {
                _ = inner.ShowDialog();
                events.Add($"outer:{ComponentDispatcher.IsThreadModal}");
                return true;
            });
            _ = outer.ShowDialog();
            return string.Join(',', events);
        });

        await Assert.That(trace).IsEqualTo("enter-nested,inner:True,outer:True,leave-nested");
    }

    /// <summary>The same dialog can be presented recursively without losing the outer modal state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SameDialogCanBeShownDuringRunDialog()
    {
        var (trace, result, modal) = await RunOnThread(() =>
        {
            var events = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => events.Add("enter");
            ComponentDispatcher.LeaveThreadModal += (_, _) => events.Add("leave");
            var depth = 0;
            ProbeDialog? dialog = null;
            dialog = new(() =>
            {
                var currentDepth = ++depth;
                events.Add($"run{currentDepth}:{ComponentDispatcher.IsThreadModal}");
                if (currentDepth == 1)
                {
                    events.Add($"inner-result:{dialog!.ShowDialog()}");
                    events.Add($"outer-modal:{ComponentDispatcher.IsThreadModal}");
                }

                return currentDepth == 1;
            });
            var accepted = dialog.ShowDialog();
            return (string.Join(',', events), accepted, ComponentDispatcher.IsThreadModal);
        });

        await Assert.That(trace).IsEqualTo("enter,run1:True,run2:True,inner-result:False,outer-modal:True,leave");
        await Assert.That(result).IsTrue();
        await Assert.That(modal).IsFalse();
    }

    /// <summary>A dialog failure still ends modal state and preserves the exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RunDialogFailureEndsModalState()
    {
        var (message, trace, modal) = await RunOnThread(() =>
        {
            var events = new List<string>();
            ComponentDispatcher.EnterThreadModal += (_, _) => events.Add("enter");
            ComponentDispatcher.LeaveThreadModal += (_, _) => events.Add("leave");
            var dialog = new ProbeDialog(static () => throw new InvalidOperationException("run failure"));
            string? failure = null;
            try
            {
                _ = dialog.ShowDialog();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            return (failure, string.Join(',', events), ComponentDispatcher.IsThreadModal);
        });

        await Assert.That(message).IsEqualTo("run failure");
        await Assert.That(trace).IsEqualTo("enter,leave");
        await Assert.That(modal).IsFalse();
    }

    /// <summary>An enter handler failure is paired with a leave notification before it propagates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnterHandlerFailureEndsModalStateWithoutRunningDialog()
    {
        var (message, ran, left, modal) = await RunOnThread(() =>
        {
            var ranDialog = false;
            var leftModal = false;
            ComponentDispatcher.EnterThreadModal += static (_, _) => throw new InvalidOperationException("enter failure");
            ComponentDispatcher.LeaveThreadModal += (_, _) => leftModal = true;
            var dialog = new ProbeDialog(() =>
            {
                ranDialog = true;
                return true;
            });
            string? failure = null;
            try
            {
                _ = dialog.ShowDialog();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            return (failure, ranDialog, leftModal, ComponentDispatcher.IsThreadModal);
        });

        await Assert.That(message).IsEqualTo("enter failure");
        await Assert.That(ran).IsFalse();
        await Assert.That(left).IsTrue();
        await Assert.That(modal).IsFalse();
    }

    /// <summary>A leave handler failure propagates after modal state and dialog presentation are reset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LeaveHandlerFailureAllowsDialogToBeShownAgain()
    {
        var (message, modal, result) = await RunOnThread(static () =>
        {
            EventHandler failing = static (_, _) => throw new InvalidOperationException("leave failure");
            ComponentDispatcher.LeaveThreadModal += failing;
            var dialog = new ProbeDialog(static () => true);
            string? failure = null;
            try
            {
                _ = dialog.ShowDialog();
            }
            catch (InvalidOperationException exception)
            {
                failure = exception.Message;
            }

            var stillModal = ComponentDispatcher.IsThreadModal;
            ComponentDispatcher.LeaveThreadModal -= failing;
            return (failure, stillModal, dialog.ShowDialog());
        });

        await Assert.That(message).IsEqualTo("leave failure");
        await Assert.That(modal).IsFalse();
        await Assert.That(result).IsTrue();
    }

    /// <summary>Runs a synchronous probe on an isolated thread for thread-static modal state.</summary>
    /// <typeparam name="T">The probe result type.</typeparam>
    /// <param name="probe">The work to perform.</param>
    /// <returns>The probe result.</returns>
    private static Task<T> RunOnThread<T>(Func<T> probe)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(probe());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task;
    }

    /// <summary>A dialog whose platform operation is supplied by the test.</summary>
    /// <param name="operation">The simulated platform operation.</param>
    private sealed class ProbeDialog(Func<bool> operation) : CommonDialog
    {
        /// <inheritdoc />
        public override void Reset()
        {
        }

        /// <inheritdoc />
        protected override bool RunDialog(IntPtr hwndOwner) => operation();
    }
}
