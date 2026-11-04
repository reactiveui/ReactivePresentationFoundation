// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF common-dialog behavior around dispatcher shutdown.</summary>
[NotInParallel]
public sealed class CommonDialogDispatcherShutdownTests
{
    /// <summary>The deadline for a fresh dispatcher thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>A derived dialog can run during or after dispatcher shutdown.</summary>
    /// <param name="shutdownFirst">Whether shutdown completes before showing the dialog.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DerivedDialogDoesNotPreventDispatcherShutdown(bool shutdownFirst)
    {
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                if (shutdownFirst)
                {
                    dispatcher.InvokeShutdown();
                }

                Action run = shutdownFirst ? static () => { } : dispatcher.InvokeShutdown;
                var dialog = new ProbeDialog(run);
                var result = dialog.ShowDialog();
                completion.SetResult(new(result, dialog.Ran, dialog.WasModal, dispatcher.HasShutdownFinished, ComponentDispatcher.IsThreadModal));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(observed.Result).IsTrue();
        await Assert.That(observed.Ran).IsTrue();
        await Assert.That(observed.WasModal).IsTrue();
        await Assert.That(observed.ShutdownFinished).IsTrue();
        await Assert.That(observed.StillModal).IsFalse();
    }

    /// <summary>Unix item dialogs retain their dispatcher requirement before entering a native loop.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnixItemDialogRejectsAnAlreadyStoppedDispatcher()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
                _ = new OpenFolderDialog().ShowDialog();
                completion.SetResult(string.Empty);
            }
            catch (InvalidOperationException exception)
            {
                completion.SetResult(exception.Message);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();

        await Assert.That(await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds))).IsEqualTo("The dispatcher has shut down.");
    }

    /// <summary>Captures dialog and dispatcher observations from the isolated owner thread.</summary>
    /// <param name="Result">The dialog result.</param>
    /// <param name="Ran">Whether the dialog callback ran.</param>
    /// <param name="WasModal">Whether the callback ran within a modal scope.</param>
    /// <param name="ShutdownFinished">Whether dispatcher shutdown completed.</param>
    /// <param name="StillModal">Whether the modal scope leaked after the callback.</param>
    private readonly record struct Observation(bool? Result, bool Ran, bool WasModal, bool ShutdownFinished, bool StillModal);

    /// <summary>A common dialog whose native work is supplied by the test.</summary>
    /// <param name="run">The callback run during presentation.</param>
    private sealed class ProbeDialog(Action run) : CommonDialog
    {
        /// <summary>Gets whether the callback ran.</summary>
        internal bool Ran { get; private set; }

        /// <summary>Gets whether the callback ran inside a modal scope.</summary>
        internal bool WasModal { get; private set; }

        /// <inheritdoc/>
        public override void Reset() { }

        /// <inheritdoc/>
        protected override bool RunDialog(IntPtr hwndOwner)
        {
            Ran = true;
            WasModal = ComponentDispatcher.IsThreadModal;
            run();
            return true;
        }
    }
}
