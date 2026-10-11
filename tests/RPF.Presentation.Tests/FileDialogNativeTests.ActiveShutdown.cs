// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Matches the WPF owner-dependent lifetime of an already visible chooser.</summary>
    /// <param name="owned">Whether a shown application window owns the chooser.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFolderDialogShutdownWhileChooserIsOpen(bool owned)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var completion = new TaskCompletionSource<ActiveShutdownObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(ObserveActiveFolderShutdown(owned));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        LogActiveShutdown($"owned={owned} chooserSeen={actual.ChooserSeen} shutdownReturned={actual.ShutdownReturned} " +
            $"survived={actual.SurvivedShutdown} cancelled={actual.CancelSubmitted} result={actual.Result}");
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.ChooserSeen).IsTrue();
        await Assert.That(actual.ShutdownReturned).IsTrue();
        await Assert.That(actual.Result).IsFalse();
        await Assert.That(actual.CallbackCount).IsEqualTo(0);
        await Assert.That(actual.CancelSubmitted).IsEqualTo(!owned);
        await Assert.That(actual.SurvivedShutdown).IsEqualTo(!owned);
    }

    /// <summary>Uses a GTK worker driver that remains runnable after caller dispatcher shutdown.</summary>
    /// <param name="owned">Whether to supply a managed application owner.</param>
    /// <returns>The captured lifecycle observations.</returns>
    private static ActiveShutdownObservation ObserveActiveFolderShutdown(bool owned)
    {
        var observation = new ActiveShutdownObservation();
        if (owned)
        {
            FileDialogOwnerTests.WithApplicationOwner(owner => RunActiveFolderShutdown(owner, observation));
        }
        else
        {
            RunActiveFolderShutdown(null, observation);
        }

        return observation;
    }

    /// <summary>Preserves optional native diagnostic evidence outside assertion messages.</summary>
    /// <param name="message">The observation or captured failure.</param>
    private static void LogActiveShutdown(string message)
    {
        var path = Environment.GetEnvironmentVariable("RPF_NATIVE_TRACE");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        File.AppendAllText(path, $"ACTIVE-SHUTDOWN {message}{Environment.NewLine}");
    }

    /// <summary>Runs a public chooser and retains diagnostic fixtures after failure.</summary>
    /// <param name="owner">The optional shown owner.</param>
    /// <param name="observation">The result sink.</param>
    private static void RunActiveFolderShutdown(Window? owner, ActiveShutdownObservation observation)
    {
        var root = Directory.CreateTempSubdirectory("rpf-active-folder-shutdown-").FullName;
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
        dialog.FolderOk += (_, _) => observation.CallbackCount++;
        using var stopped = new ManualResetEventSlim();
        var driver = new ActiveShutdownDriver(Dispatcher.CurrentDispatcher, observation);
        var automation = new Thread(() => driver.Run(stopped)) { IsBackground = true };
        automation.Start();
        try
        {
            observation.Result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        }
        finally
        {
            stopped.Set();
            _ = automation.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds));
        }

        if (automation.IsAlive)
        {
            throw new TimeoutException("Active shutdown native automation did not terminate.");
        }

        driver.ThrowFailure();
    }

    /// <summary>Composes the existing native driver with shutdown-specific observations.</summary>
    /// <param name="dispatcher">The caller dispatcher.</param>
    /// <param name="observation">The result sink.</param>
    private sealed class ActiveShutdownDriver(Dispatcher dispatcher, ActiveShutdownObservation observation)
    {
        /// <summary>The post-shutdown survival interval.</summary>
        private const int SurvivalMilliseconds = 500;

        /// <summary>The published shutdown completion timestamp.</summary>
        private long _shutdownReturnedAt;

        /// <summary>Whether shutdown has been requested.</summary>
        private bool _requested;

        /// <summary>The original native automation failure.</summary>
        private Exception? _automationFailure;

        /// <summary>The original shutdown failure.</summary>
        private Exception? _shutdownFailure;

        /// <summary>Runs bounded GTK automation independently of the caller dispatcher.</summary>
        /// <param name="stopped">The termination signal.</param>
        public void Run(ManualResetEventSlim stopped)
        {
            var driver = new NativeDriveState(Step, MaximumTicks, nameof(NativeFolderDialogShutdownWhileChooserIsOpen));
            try
            {
                while (!stopped.Wait(TickMilliseconds))
                {
                    driver.Tick();
                }
            }
            catch (Exception exception)
            {
                _automationFailure = exception;
                LogActiveShutdown(exception.ToString());
            }
        }

        /// <summary>Preserves failures after the native chooser has been cleaned up.</summary>
        public void ThrowFailure()
        {
            var failure = _automationFailure ?? _shutdownFailure;
            if (failure is null)
            {
                return;
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        /// <summary>Observes and cancels the visible chooser on the GTK owner thread.</summary>
        /// <param name="window">The actual GTK chooser.</param>
        /// <param name="message">Whether a message appeared instead.</param>
        /// <param name="tick">The automation tick.</param>
        private void Step(nint window, bool message, int tick)
        {
            if (message)
            {
                throw new InvalidOperationException($"Unexpected native message during active shutdown at tick {tick}.");
            }

            observation.ChooserSeen = true;
            if (!_requested)
            {
                _requested = true;
                _ = dispatcher.BeginInvoke(Shutdown);
                return;
            }

            var returnedAt = Volatile.Read(ref _shutdownReturnedAt);
            if (returnedAt == 0 || Environment.TickCount64 - returnedAt < SurvivalMilliseconds)
            {
                return;
            }

            observation.SurvivedShutdown = true;
            observation.CancelSubmitted = true;
            NativeMethods.Respond(window, Cancel);
        }

        /// <summary>Records shutdown completion even when the shutdown call fails.</summary>
        private void Shutdown()
        {
            try
            {
                dispatcher.InvokeShutdown();
                observation.ShutdownReturned = dispatcher.HasShutdownFinished;
            }
            catch (Exception exception)
            {
                _shutdownFailure = exception;
            }
            finally
            {
                Volatile.Write(ref _shutdownReturnedAt, Environment.TickCount64);
            }
        }
    }

    /// <summary>Captures observations outside native callbacks for TUnit assertions.</summary>
    private sealed class ActiveShutdownObservation
    {
        /// <summary>Gets or sets whether an actual chooser was observed.</summary>
        public bool ChooserSeen { get; set; }

        /// <summary>Gets or sets whether InvokeShutdown returned with shutdown finished.</summary>
        public bool ShutdownReturned { get; set; }

        /// <summary>Gets or sets whether the chooser survived the bounded shutdown interval.</summary>
        public bool SurvivedShutdown { get; set; }

        /// <summary>Gets or sets whether explicit native cancellation was required.</summary>
        public bool CancelSubmitted { get; set; }

        /// <summary>Gets or sets the public dialog result.</summary>
        public bool? Result { get; set; }

        /// <summary>Gets or sets the number of public acceptance callbacks.</summary>
        public int CallbackCount { get; set; }
    }
}
