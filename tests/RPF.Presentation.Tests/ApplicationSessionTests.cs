// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies application startup and shutdown without a blocking UI loop.</summary>
[NotInParallel]
public sealed partial class ApplicationSessionTests
{
    /// <summary>The bounded deadline for an isolated UI-thread scenario.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The explicitly requested application exit code.</summary>
    private const int ExitCode = 17;

    /// <summary>The exit code assigned by an Exit event handler.</summary>
    private const int FinalExitCode = 43;

    /// <summary>The exit code requested before the Exit event.</summary>
    private const int RequestedExitCode = 42;

    /// <summary>Checks the process exit code during and after an application shutdown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownUpdatesTheProcessExitCode()
    {
        var result = await OnUiThread(static () =>
        {
            Environment.ExitCode = ExitCode;
            var app = new Application();
            var duringExit = 0;
            app.Exit += (_, args) =>
            {
                duringExit = Environment.ExitCode;
                args.ApplicationExitCode = FinalExitCode;
            };
            app.Shutdown(RequestedExitCode);
            return (duringExit, AfterExit: Environment.ExitCode);
        });
        await Assert.That(result.duringExit).IsEqualTo(RequestedExitCode);
        await Assert.That(result.AfterExit).IsEqualTo(FinalExitCode);
    }

    /// <summary>An unchanged application exit code does not overwrite an existing process code.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ShutdownWithUnchangedExitCodeKeepsTheProcessExitCode()
    {
        var result = await OnUiThread(static () =>
        {
            Environment.ExitCode = ExitCode;
            var app = new Application();
            app.Shutdown(0);
            return Environment.ExitCode;
        });
        await Assert.That(result).IsEqualTo(ExitCode);
    }

    /// <summary>The showcase's exit action publishes its displayed process code.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ShowcaseExitActionUsesItsDisplayedExitCode()
    {
        var result = await OnUiThread(static () =>
        {
            var app = new Application();
            PresentationRuntime.ActivateApplication(app);
            OperationsDashboard.App.ApplicationLifecycleWindow window = new();
            var field = window.GetType().GetField("_exitWithCode", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The showcase exit button is missing.");
            var button = (Button)field.GetValue(window)!;
            button.RaiseEvent(new(Button.ClickEvent));
            var exitCode = Environment.ExitCode;
            window.Close();
            return exitCode;
        });
        await Assert.That(result).IsEqualTo(RequestedExitCode);
    }

    /// <summary>A blocking application shutdown stops its nested frames and aborts later work.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockingRunShutdownExitsNestedFrameBeforeLaterWork()
    {
        var result = await OnUiThread(static () =>
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var laterRan = false;
            var dispatcherStopped = false;
            var finishedInside = false;
            var finishedOnDispatcherContext = false;
            var previousContext = new SynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(previousContext);
            app.Dispatcher.ShutdownFinished += (_, _) => finishedOnDispatcherContext = SynchronizationContext.Current is DispatcherSynchronizationContext;
            DispatcherOperation? later = null;
            DispatcherOperationStatus status = DispatcherOperationStatus.Pending;
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                var frame = new DispatcherFrame();
                _ = app.Dispatcher.BeginInvoke(() => app.Shutdown(RequestedExitCode), DispatcherPriority.Normal);
                later = app.Dispatcher.BeginInvoke(
                    () =>
                    {
                        laterRan = true;
                        frame.Continue = false;
                    },
                    DispatcherPriority.Background);
                Dispatcher.PushFrame(frame);
                status = later.Status;
                dispatcherStopped = app.Dispatcher.HasShutdownStarted;
                finishedInside = app.Dispatcher.HasShutdownFinished;
            });
            var code = app.Run();
            return (laterRan, dispatcherStopped, finishedInside, status, FinalStatus: later!.Status, app.Dispatcher.HasShutdownFinished,
                finishedOnDispatcherContext, ContextRestored: ReferenceEquals(SynchronizationContext.Current, previousContext), code);
        });
        await Assert.That(result.laterRan).IsFalse();
        await Assert.That(result.dispatcherStopped).IsTrue();
        await Assert.That(result.finishedInside).IsFalse();
        await Assert.That(result.status).IsEqualTo(DispatcherOperationStatus.Pending);
        await Assert.That(result.FinalStatus).IsEqualTo(DispatcherOperationStatus.Aborted);
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(result.finishedOnDispatcherContext).IsTrue();
        await Assert.That(result.ContextRestored).IsTrue();
        await Assert.That(result.code).IsEqualTo(RequestedExitCode);
    }

    /// <summary>A throwing Exit handler still shuts down the dispatcher owned by Run.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BlockingRunShutdownClosesDispatcherWhenExitThrows()
    {
        var result = await OnUiThread(static () =>
        {
            var failure = new InvalidOperationException("exit handler failed");
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            var laterRan = false;
            app.Exit += (_, _) => throw failure;
            _ = app.Dispatcher.BeginInvoke(() =>
            {
                var frame = new DispatcherFrame();
                _ = app.Dispatcher.BeginInvoke(app.Shutdown, DispatcherPriority.Normal);
                _ = app.Dispatcher.BeginInvoke(
                    () =>
                    {
                        laterRan = true;
                        frame.Continue = false;
                    },
                    DispatcherPriority.Background);
                Dispatcher.PushFrame(frame);
            });
            Exception? observed = null;
            try
            {
                _ = app.Run();
            }
            catch (Exception error)
            {
                observed = error;
            }

            return (sameFailure: ReferenceEquals(failure, observed), laterRan, app.Dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.sameFailure).IsTrue();
        await Assert.That(result.laterRan).IsFalse();
        await Assert.That(result.HasShutdownFinished).IsTrue();
    }

    /// <summary>An external session retains dispatcher shutdown ownership until it disposes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ApplicationShutdownDoesNotStopExternalSessionDispatcher()
    {
        var result = await OnUiThread(static () =>
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var session = PresentationRuntime.StartExternalApplication(app);
            app.Shutdown();
            var beforeDispose = session.Dispatcher.HasShutdownStarted;
            session.Dispose();
            return (beforeDispose, AfterDispose: session.Dispatcher.HasShutdownStarted);
        });
        await Assert.That(result.beforeDispose).IsFalse();
        await Assert.That(result.AfterDispose).IsTrue();
    }

    /// <summary>Resolves startup markup and pumps queued callbacks before clean shutdown.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExternalFramesPumpCallbacksAndRestoreContext()
    {
        var result = await OnUiThread(static () =>
        {
            var previous = new SynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(previous);
            var app = new Application { StartupUri = new("MainWindow.xaml", UriKind.Relative) };
            app.RegisterPage("MainWindow.xaml", static () => new Window());
            PresentationRuntime.HostFactory = new TestHostFactory();
            using var session = PresentationRuntime.StartExternalApplication(app);
            var active = SynchronizationContext.Current is DispatcherSynchronizationContext;
            var callback = false;
            _ = session.Dispatcher.BeginInvoke(() => callback = true);
            var running = session.Pump();
            var host = app.MainWindow.NativeHost as TestHost ?? throw new InvalidOperationException("The test host was not assigned.");
            var frames = host.Pumps;
            session.Shutdown(ExitCode);
            session.Dispose();
            return (active, callback, running, frames, session.ExitCode, StillRunning: session.Pump(),
                Windows: app.Windows.Count, Visible: app.MainWindow.IsVisible,
                Restored: ReferenceEquals(SynchronizationContext.Current, previous));
        });
        await Assert.That(result.active).IsTrue();
        await Assert.That(result.callback).IsTrue();
        await Assert.That(result.running).IsTrue();
        await Assert.That(result.frames).IsGreaterThan(0);
        await Assert.That(result.ExitCode).IsEqualTo(ExitCode);
        await Assert.That(result.StillRunning).IsFalse();
        await Assert.That(result.Windows).IsEqualTo(0);
        await Assert.That(result.Visible).IsFalse();
        await Assert.That(result.Restored).IsTrue();
    }

    /// <summary>Completes deferred unload after the last window closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LastWindowCloseStopsExternalFrames()
    {
        var result = await OnUiThread(static () =>
        {
            var window = new Window();
            var app = new Application { MainWindow = window };
            PresentationRuntime.HostFactory = new TestHostFactory();
            using var session = PresentationRuntime.StartExternalApplication(app);
            _ = session.Pump(); // Complete deferred startup before shown-window lifetime assertions.
            var unloaded = false;
            window.Unloaded += (_, _) => unloaded = true;
            window.Close();
            var running = session.Pump();
            return (running, unloaded, session.Dispatcher.HasShutdownStarted);
        });
        await Assert.That(result.running).IsFalse();
        await Assert.That(result.unloaded).IsTrue();
        await Assert.That(result.HasShutdownStarted).IsTrue();
    }

    /// <summary>Executes a scenario on a fresh dispatcher while restoring shared runtime state.</summary>
    /// <typeparam name="T">The scenario result.</typeparam>
    /// <param name="action">The synchronous UI-thread scenario.</param>
    /// <returns>The scenario result after the UI thread completes.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> action)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var previousExitCode = Environment.ExitCode;
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Application publication field is missing.");
        var previousApplication = currentField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.Start();
        try
        {
            return await completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            PresentationRuntime.HostFactory = previousFactory;
            currentField.SetValue(null, previousApplication);
            Environment.ExitCode = previousExitCode;
        }
    }

    /// <summary>Creates a deterministic in-memory frame host.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Associates the scenario host with its window.</summary>
        /// <param name="window">The window to host.</param>
        /// <returns>The in-memory frame host.</returns>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            return new TestHost();
        }
    }

    /// <summary>Records frame execution without creating native resources.</summary>
    private sealed class TestHost : IWindowHost
    {
        /// <summary>Gets whether this host is open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the recorded topmost flag.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the number of processed frames.</summary>
        internal int Pumps { get; private set; }

        /// <summary>Opens the in-memory host.</summary>
        public void Show() => IsOpen = true;

        /// <summary>Records a processed frame.</summary>
        public void Pump() => Pumps++;

        /// <summary>Accepts visual invalidation without rasterization.</summary>
        public void Invalidate() { }

        /// <summary>Closes the in-memory host.</summary>
        public void Dispose() => IsOpen = false;
    }
}
