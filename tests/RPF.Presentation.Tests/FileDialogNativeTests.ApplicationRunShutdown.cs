// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Matches WPF admitting a new ownerless chooser after completed dispatcher shutdown.</summary>
    /// <returns>The asynchronous assertions over native cancellation.</returns>
    [Test]
    public async Task NativeFolderDialogAfterDispatcherShutdownFinished()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var completion = new TaskCompletionSource<(bool? Result, bool Seen, bool Started, bool Finished, int Acceptances)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                dispatcher.InvokeShutdown();
                var dialog = new OpenFolderDialog
                {
                    InitialDirectory = Directory.CreateTempSubdirectory("rpf-postfinished-folder-").FullName,
                    AddToRecent = false,
                };
                var acceptances = 0;
                var seen = false;
                dialog.FolderOk += (_, _) => acceptances++;
                var result = CancelPostfinishedChooser(dialog, () => seen = true);
                completion.SetResult((result, seen, dispatcher.HasShutdownStarted, dispatcher.HasShutdownFinished, acceptances));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.Result).IsFalse();
        await Assert.That(actual.Seen).IsTrue();
        await Assert.That(actual.Started).IsTrue();
        await Assert.That(actual.Finished).IsTrue();
        await Assert.That(actual.Acceptances).IsEqualTo(0);
    }

    /// <summary>Matches genuine WPF shutdown deferral inside literal Application.Run.</summary>
    /// <param name="owned">Whether a shown managed window owns the chooser.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NativeFolderDialogApplicationRunShutdown(bool owned)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_FILE_DIALOG_NATIVE_TESTS") != "1")
        {
            Skip.Test("Requires an isolated Linux display and RPF_FILE_DIALOG_NATIVE_TESTS=1.");
            return;
        }

        var completion = new TaskCompletionSource<ApplicationRunObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() =>
        {
            try
            {
                completion.SetResult(ObserveApplicationRunShutdown(owned));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(ShutdownCompletionSeconds));
        await Assert.That(caller.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds))).IsTrue();
        await Assert.That(actual.ChooserSurvived).IsTrue();
        await Assert.That(actual.StartedOnReturn).IsTrue();
        await Assert.That(actual.FinishedOnReturn).IsFalse();
        await Assert.That(actual.FinishedOnDialogReturn).IsFalse();
        await Assert.That(actual.FinishedAfterRun).IsTrue();
        await Assert.That(actual.Result).IsFalse();
        await Assert.That(actual.Acceptances).IsEqualTo(0);
        await Assert.That(actual.ExitCode).IsEqualTo(0);
        await Assert.That(string.Join(",", actual.Order)).IsEqualTo("show,started,shutdown-return,cancel,dialog-return,finished,run-return");
    }

    /// <summary>Cancels on GTK's worker without relying on the completed caller dispatcher.</summary>
    /// <param name="dialog">The real public chooser.</param>
    /// <param name="seen">Records an actual visible chooser.</param>
    /// <param name="ready">Optionally waits for the chooser to complete native preparation.</param>
    /// <returns>The public dialog result after the automation thread joins.</returns>
    private static bool? CancelPostfinishedChooser(OpenFolderDialog dialog, Action seen, Func<nint, bool>? ready = null)
    {
        using var stopped = new ManualResetEventSlim();
        Exception? failure = null;
        var native = new NativeDriveState(
            (window, message, _) =>
            {
                if (message)
                {
                    throw new InvalidOperationException("Unexpected message from post-shutdown folder chooser.");
                }

                if (ready is not null && !ready(window))
                {
                    return;
                }

                seen();
                NativeMethods.Respond(window, Cancel);
            },
            MaximumTicks,
            nameof(NativeFolderDialogAfterDispatcherShutdownFinished));
        var automation = new Thread(() =>
        {
            try
            {
                while (!stopped.Wait(TickMilliseconds))
                {
                    native.Tick();
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        automation.Start();
        bool? result;
        var automationJoined = false;
        try
        {
            result = dialog.ShowDialog();
        }
        finally
        {
            stopped.Set();
            automationJoined = automation.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds));
        }

        if (!automationJoined)
        {
            throw new TimeoutException("Post-shutdown GTK automation did not terminate.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result;
    }

    /// <summary>Isolates application publication and restores it only after both threads finish.</summary>
    /// <param name="owned">Whether the real chooser receives a managed owner.</param>
    /// <returns>The captured public lifecycle.</returns>
    private static ApplicationRunObservation ObserveApplicationRunShutdown(bool owned)
    {
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previous = current.GetValue(null);
        var previousFactory = PresentationRuntime.HostFactory;
        current.SetValue(null, null);
        PresentationRuntime.HostFactory = new ApplicationRunHostFactory();
        try
        {
            return RunApplicationShutdown(owned);
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            current.SetValue(null, previous);
        }
    }

    /// <summary>Enters Application.Run and opens the chooser from its actual dispatcher callback.</summary>
    /// <param name="owned">Whether a shown window owns the chooser.</param>
    /// <returns>The lifecycle observations after native automation terminates.</returns>
    private static ApplicationRunObservation RunApplicationShutdown(bool owned)
    {
        var actual = new ApplicationRunObservation();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var dispatcher = app.Dispatcher;
        dispatcher.ShutdownStarted += (_, _) => actual.Order.Add("started");
        dispatcher.ShutdownFinished += (_, _) => actual.Order.Add("finished");
        var root = Directory.CreateTempSubdirectory("rpf-application-run-shutdown-").FullName;
        using var stopped = new ManualResetEventSlim();
        var driver = new ApplicationRunShutdownDriver(dispatcher, actual);
        var automation = new Thread(() => driver.Run(stopped)) { IsBackground = true };
        _ = dispatcher.BeginInvoke(() =>
        {
            var owner = owned ? new Window() : null;
            owner?.Show();
            var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = false };
            dialog.FolderOk += (_, _) => actual.Acceptances++;
            actual.Order.Add("show");
            actual.Result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
            actual.FinishedOnDialogReturn = dispatcher.HasShutdownFinished;
            actual.Order.Add("dialog-return");
        });
        automation.Start();
        var automationJoined = false;
        try
        {
            actual.ExitCode = app.Run();
            actual.FinishedAfterRun = dispatcher.HasShutdownFinished;
            actual.Order.Add("run-return");
        }
        finally
        {
            stopped.Set();
            automationJoined = automation.Join(TimeSpan.FromSeconds(ShutdownJoinSeconds));
        }

        if (!automationJoined)
        {
            throw new TimeoutException("Application.Run GTK automation did not terminate.");
        }

        driver.ThrowFailure();
        return actual;
    }

    /// <summary>Runs GTK operations independently of the shutting-down caller dispatcher.</summary>
    /// <param name="dispatcher">The application's real dispatcher.</param>
    /// <param name="actual">The observation sink.</param>
    private sealed class ApplicationRunShutdownDriver(Dispatcher dispatcher, ApplicationRunObservation actual)
    {
        /// <summary>The independent post-shutdown observation interval.</summary>
        private const int SurvivalMilliseconds = 1000;

        /// <summary>The published return timestamp of InvokeShutdown.</summary>
        private long _returnedAt;

        /// <summary>Whether the single shutdown request has been submitted.</summary>
        private bool _requested;

        /// <summary>Whether the single native cancellation has been submitted.</summary>
        private bool _cancelled;

        /// <summary>The preserved automation error.</summary>
        private Exception? _failure;

        /// <summary>Runs a bounded worker driver until Application.Run has returned.</summary>
        /// <param name="stopped">The completion signal.</param>
        internal void Run(ManualResetEventSlim stopped)
        {
            var native = new NativeDriveState(Step, MaximumTicks, nameof(NativeFolderDialogApplicationRunShutdown));
            try
            {
                while (!stopped.Wait(TickMilliseconds))
                {
                    native.Tick();
                }
            }
            catch (Exception exception)
            {
                _failure = exception;
            }
        }

        /// <summary>Reports native failures after the worker has joined.</summary>
        internal void ThrowFailure()
        {
            if (_failure is not { } failure)
            {
                return;
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        /// <summary>Requests shutdown after visibility, then cancels the surviving chooser.</summary>
        /// <param name="window">The actual GTK chooser.</param>
        /// <param name="message">Whether an unexpected message appeared.</param>
        /// <param name="tick">The bounded tick count.</param>
        private void Step(nint window, bool message, int tick)
        {
            if (_cancelled)
            {
                return;
            }

            if (message || tick >= MaximumTicks - 1)
            {
                _cancelled = true;
                NativeMethods.Respond(window, Cancel);
                _failure ??= new InvalidOperationException("Application.Run chooser did not reach the expected shutdown phase.");
                return;
            }

            if (!_requested)
            {
                _requested = true;
                _ = dispatcher.BeginInvoke(() =>
                {
                    dispatcher.InvokeShutdown();
                    actual.StartedOnReturn = dispatcher.HasShutdownStarted;
                    actual.FinishedOnReturn = dispatcher.HasShutdownFinished;
                    actual.Order.Add("shutdown-return");
                    Volatile.Write(ref _returnedAt, Environment.TickCount64);
                });
                return;
            }

            var returnedAt = Volatile.Read(ref _returnedAt);
            if (returnedAt == 0 || Environment.TickCount64 - returnedAt < SurvivalMilliseconds)
            {
                return;
            }

            actual.ChooserSurvived = true;
            _cancelled = true;
            actual.Order.Add("cancel");
            NativeMethods.Respond(window, Cancel);
        }
    }

    /// <summary>Creates a managed presentation host while retaining the real native chooser backend.</summary>
    private sealed class ApplicationRunHostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new ApplicationRunHost();
    }

    /// <summary>Provides the observable open lifetime required by Application.Run.</summary>
    private sealed class ApplicationRunHost : IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Captures observations until both dedicated threads have terminated.</summary>
    private sealed class ApplicationRunObservation
    {
        /// <summary>Gets the ordered lifecycle, with worker writes synchronized through native response.</summary>
        internal List<string> Order { get; } = [];

        /// <summary>Gets or sets whether shutdown had started when InvokeShutdown returned.</summary>
        internal bool StartedOnReturn { get; set; }

        /// <summary>Gets or sets whether shutdown had finished when InvokeShutdown returned.</summary>
        internal bool FinishedOnReturn { get; set; }

        /// <summary>Gets or sets whether the chooser survived for one second after shutdown.</summary>
        internal bool ChooserSurvived { get; set; }

        /// <summary>Gets or sets whether shutdown had finished before the dialog returned.</summary>
        internal bool FinishedOnDialogReturn { get; set; }

        /// <summary>Gets or sets whether shutdown had finished after Application.Run returned.</summary>
        internal bool FinishedAfterRun { get; set; }

        /// <summary>Gets or sets the public cancellation result.</summary>
        internal bool? Result { get; set; }

        /// <summary>Gets or sets the number of acceptance callbacks.</summary>
        internal int Acceptances { get; set; }

        /// <summary>Gets or sets the public application exit code.</summary>
        internal int ExitCode { get; set; }
    }
}
