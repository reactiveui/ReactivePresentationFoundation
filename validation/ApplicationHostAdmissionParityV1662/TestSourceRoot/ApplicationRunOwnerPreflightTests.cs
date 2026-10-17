// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks application Run rejects a foreign owner before touching either dispatcher's state.</summary>
[NotInParallel]
public sealed class ApplicationRunOwnerPreflightTests
{
    /// <summary>The bounded deadline for both real owner-thread scenarios and cleanup.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>Checks both overloads leave an unrelated caller window, queued work and the owner's main window intact.</summary>
    /// <param name="windowOverload">Whether to pass the caller-owned window to the foreign application.</param>
    /// <returns>The asynchronous assertions over observations captured before either owner cleans up.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignRunRejectsBeforeCallerDispatcherOrMainWindowMutation(bool windowOverload)
    {
        var result = await ObserveAsync(windowOverload);
        await Assert.That(result.Caller.HasShutdownStarted).IsFalse();
        await Assert.That(result.Caller.HasShutdownFinished).IsFalse();
        await Assert.That(result.Caller.OriginalOwnerError).IsTrue();
        await Assert.That(result.Caller.ContextUnchanged).IsTrue();
        await Assert.That(result.Caller.Pending.Untouched).IsTrue();
        await Assert.That(result.Caller.Pending.Runs).IsEqualTo(0);
        await Assert.That(result.Caller.Host.WindowPreserved).IsTrue();
        await Assert.That(result.Caller.Host.Disposals).IsEqualTo(0);
        await Assert.That(result.Owner.DispatcherLive).IsTrue();
        await Assert.That(result.Owner.Host.WindowPreserved).IsTrue();
        await Assert.That(result.Owner.MainWindowPreserved).IsTrue();
        await Assert.That(result.Owner.CurrentPreserved).IsTrue();
        await Assert.That(result.Owner.Host.Disposals).IsEqualTo(0);
    }

    /// <summary>Runs two genuine owner threads without exposing the foreign application during caller-window creation.</summary>
    /// <param name="windowOverload">Whether to exercise Run with the caller's window.</param>
    /// <returns>Both owners' observations, captured before their cleanup.</returns>
    private static async Task<(CallerObservation Caller, OwnerObservation Owner)> ObserveAsync(bool windowOverload)
    {
        var currentField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The established application publication test seam is missing.");
        var previousApplication = currentField.GetValue(null);
        var previousFactory = PresentationRuntime.HostFactory;
        using var scenario = new Scenario(windowOverload);
        currentField.SetValue(null, null);
        PresentationRuntime.HostFactory = new HostFactory();
        scenario.Start();
        try
        {
            await Task.WhenAll(scenario.CallerCompletion, scenario.OwnerCompletion).WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            return (await scenario.CallerCompletion, await scenario.OwnerCompletion);
        }
        finally
        {
            scenario.Release();
            try
            {
                scenario.Join();
            }
            finally
            {
                PresentationRuntime.HostFactory = previousFactory;
                currentField.SetValue(null, previousApplication);
            }
        }
    }

    /// <summary>Coordinates two real dispatchers and releases both owners only after both observations exist.</summary>
    private sealed class Scenario : IDisposable
    {
        /// <summary>Selects the actual Run overload under test.</summary>
        private readonly bool _windowOverload;

        /// <summary>Signals that the unrelated caller window was shown before global application activation.</summary>
        private readonly ManualResetEventSlim _callerShown = new();

        /// <summary>Signals that the real application and its own host have been created on their owner.</summary>
        private readonly ManualResetEventSlim _ownerReady = new();

        /// <summary>Signals that the caller recorded its state before any cleanup.</summary>
        private readonly ManualResetEventSlim _callerObserved = new();

        /// <summary>Signals that the application owner recorded its state before any cleanup.</summary>
        private readonly ManualResetEventSlim _ownerObserved = new();

        /// <summary>Completes only after the caller's own cleanup has finished.</summary>
        private readonly TaskCompletionSource<CallerObservation> _callerCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Completes only after the application owner's own cleanup has finished.</summary>
        private readonly TaskCompletionSource<OwnerObservation> _ownerCompletion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Stores the dedicated unrelated-window thread.</summary>
        private readonly Thread _callerThread;

        /// <summary>Stores the application's dedicated owner thread.</summary>
        private readonly Thread _ownerThread;

        /// <summary>Publishes the fully constructed application after the owner-ready signal.</summary>
        private Application? _application;

        /// <summary>Publishes the application's actual dispatcher after the owner-ready signal.</summary>
        private Dispatcher? _applicationDispatcher;

        /// <summary>Initializes a new instance of the <see cref="Scenario"/> class.</summary>
        /// <param name="windowOverload">Whether to invoke Run with the caller-owned window.</param>
        internal Scenario(bool windowOverload)
        {
            _windowOverload = windowOverload;
            _callerThread = new(RunCaller) { IsBackground = true };
            _ownerThread = new(RunOwner) { IsBackground = true };
        }

        /// <summary>Gets the caller's completion after its own cleanup.</summary>
        internal Task<CallerObservation> CallerCompletion => _callerCompletion.Task;

        /// <summary>Gets the application's completion after its own cleanup.</summary>
        internal Task<OwnerObservation> OwnerCompletion => _ownerCompletion.Task;

        /// <inheritdoc/>
        public void Dispose()
        {
            _callerShown.Dispose();
            _ownerReady.Dispose();
            _callerObserved.Dispose();
            _ownerObserved.Dispose();
        }

        /// <summary>Starts the caller before the application owner; the phase signal enforces actual showing order.</summary>
        internal void Start()
        {
            _callerThread.Start();
            _ownerThread.Start();
        }

        /// <summary>Releases phase waits after completion or an unexpected fixture failure.</summary>
        internal void Release()
        {
            _callerShown.Set();
            _ownerReady.Set();
            _callerObserved.Set();
            _ownerObserved.Set();
        }

        /// <summary>Ensures globals are not restored until both dedicated owner threads finish.</summary>
        internal void Join()
        {
            var callerFinished = _callerThread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
            var ownerFinished = _ownerThread.Join(TimeSpan.FromSeconds(TimeoutSeconds));
            if (callerFinished && ownerFinished)
            {
                return;
            }

            throw new TimeoutException("The two-owner application fixture could not finish owner cleanup.");
        }

        /// <summary>Captures an actual public ownership failure without substituting or swallowing its identity.</summary>
        /// <param name="operation">The real ownership-sensitive operation.</param>
        /// <returns>The thrown exception, or null when the operation incorrectly succeeds.</returns>
        private static Exception? CaptureFailure(Action operation)
        {
            try
            {
                operation();
                return null;
            }
            catch (Exception exception)
            {
                return exception;
            }
        }

        /// <summary>Attempts owner-thread cleanup while preserving the first unexpected scenario failure.</summary>
        /// <param name="operation">The owner-thread cleanup operation.</param>
        /// <param name="failure">The first unexpected failure.</param>
        private static void CaptureCleanup(Action operation, ref ExceptionDispatchInfo? failure)
        {
            try
            {
                operation();
            }
            catch (Exception exception)
            {
                failure ??= ExceptionDispatchInfo.Capture(exception);
            }
        }

        /// <summary>Waits for a real synchronization signal with a finite deadline.</summary>
        /// <param name="signal">The actual phase signal.</param>
        private static void Wait(ManualResetEventSlim signal)
        {
            if (signal.Wait(TimeSpan.FromSeconds(TimeoutSeconds)))
            {
                return;
            }

            throw new TimeoutException("The two-owner application fixture did not reach its next phase.");
        }

        /// <summary>Completes a value-only result after preserving any real operation or cleanup error.</summary>
        /// <typeparam name="T">The immutable observation type.</typeparam>
        /// <param name="completion">The owning thread's completion.</param>
        /// <param name="result">Its captured pre-cleanup observation.</param>
        /// <param name="failure">Its original unexpected failure, if any.</param>
        private static void Complete<T>(TaskCompletionSource<T> completion, T? result, ExceptionDispatchInfo? failure)
            where T : class
        {
            if (failure is not null)
            {
                completion.SetException(failure.SourceException);
                return;
            }

            if (result is null)
            {
                completion.SetException(new InvalidOperationException("The owner did not capture its observation."));
                return;
            }

            completion.SetResult(result);
        }

        /// <summary>Reads the application owner's actual window and main-window identity on its creating thread.</summary>
        /// <param name="application">The genuinely activated application.</param>
        /// <param name="window">Its original shown window.</param>
        /// <param name="dispatcher">Its actual creating dispatcher.</param>
        /// <returns>The immutable owner observation captured before cleanup.</returns>
        private static OwnerObservation ObserveOwner(Application application, Window window, Dispatcher dispatcher)
        {
            var host = (Host)window.NativeHost!;
            return new(
                !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished,
                new(window.IsVisible && host.IsOpen && ReferenceEquals(window.NativeHost, host), host.Disposals),
                ReferenceEquals(application.MainWindow, window),
                ReferenceEquals(Application.Current, application));
        }

        /// <summary>Shows the unrelated window, invokes the foreign Run and records caller state before cleanup.</summary>
        private void RunCaller()
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var previousContext = SynchronizationContext.Current;
            var context = new SynchronizationContext();
            Window? window = null;
            CallerObservation? result = null;
            ExceptionDispatchInfo? failure = null;
            try
            {
                SynchronizationContext.SetSynchronizationContext(context);
                window = new();
                window.Show();
                _callerShown.Set();
                Wait(_ownerReady);
                result = ObserveCaller(window, dispatcher, context);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                _callerShown.Set();
                _callerObserved.Set();
                CaptureCleanup(() => Wait(_ownerObserved), ref failure);
                CaptureCleanup(() => window?.Close(), ref failure);
                CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
                SynchronizationContext.SetSynchronizationContext(previousContext);
                Complete(_callerCompletion, result, failure);
            }
        }

        /// <summary>Constructs and activates the owner application only after the unrelated window was shown.</summary>
        private void RunOwner()
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            Application? application = null;
            Window? window = null;
            OwnerObservation? result = null;
            ExceptionDispatchInfo? failure = null;
            try
            {
                Wait(_callerShown);
                application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                PresentationRuntime.ActivateApplication(application);
                window = new();
                window.Show();
                _application = application;
                _applicationDispatcher = dispatcher;
                _ownerReady.Set();
                Wait(_callerObserved);
                result = ObserveOwner(application, window, dispatcher);
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                _ownerReady.Set();
                _ownerObserved.Set();
                CaptureCleanup(() => application?.Shutdown(), ref failure);
                CaptureCleanup(() => window?.Close(), ref failure);
                CaptureCleanup(dispatcher.InvokeShutdown, ref failure);
                Complete(_ownerCompletion, result, failure);
            }
        }

        /// <summary>Calls the actual foreign overload and inspects the caller's original host and pending callback.</summary>
        /// <param name="window">The unrelated caller-owned window.</param>
        /// <param name="dispatcher">Its genuinely distinct owner dispatcher.</param>
        /// <param name="context">The synchronization context installed before the foreign call.</param>
        /// <returns>The immutable caller observation captured before cleanup.</returns>
        private CallerObservation ObserveCaller(Window window, Dispatcher dispatcher, SynchronizationContext context)
        {
            var application = _application ?? throw new InvalidOperationException("The application owner did not publish its instance.");
            var owner = _applicationDispatcher ?? throw new InvalidOperationException("The application owner did not publish its dispatcher.");
            var expected = CaptureFailure(owner.VerifyAccess) ?? throw new InvalidOperationException("The application dispatcher unexpectedly allowed foreign access.");
            var host = (Host)window.NativeHost!;
            var callbacks = new CallbackCount();
            var pending = dispatcher.BeginInvoke(callbacks.Run);
            var actual = CaptureFailure(() => InvokeForeignRun(application, window));
            return new(
                dispatcher.HasShutdownStarted,
                dispatcher.HasShutdownFinished,
                actual is not null && actual.GetType() == expected.GetType() && actual.Message == expected.Message && actual.HResult == expected.HResult,
                ReferenceEquals(SynchronizationContext.Current, context),
                new(pending.Status == DispatcherOperationStatus.Pending, callbacks.Runs),
                new(window.IsVisible && host.IsOpen && ReferenceEquals(window.NativeHost, host), host.Disposals));
        }

        /// <summary>Invokes one genuine public Run overload without allowing foreign execution.</summary>
        /// <param name="application">The foreign-owned application.</param>
        /// <param name="callerWindow">The genuinely unrelated caller-owned window.</param>
        private void InvokeForeignRun(Application application, Window callerWindow)
        {
            if (_windowOverload)
            {
                _ = application.Run(callerWindow);
                return;
            }

            _ = application.Run();
        }
    }

    /// <summary>Counts the actual caller dispatcher callback rather than inferring whether it was pumped.</summary>
    private sealed class CallbackCount
    {
        /// <summary>Gets the actual owner-thread callback execution count.</summary>
        internal int Runs { get; private set; }

        /// <summary>Records actual callback execution by the caller's dispatcher.</summary>
        internal void Run() => Runs++;
    }

    /// <summary>Creates a genuine observable host through the existing window host-factory seam.</summary>
    private sealed class HostFactory : IPresentationHostFactory
    {
        /// <inheritdoc/>
        public IWindowHost Create(Window window) => new Host(window.Dispatcher);
    }

    /// <summary>Owns an observable host lifetime on the same dispatcher as its actual shown window.</summary>
    /// <param name="dispatcher">The real creating dispatcher.</param>
    private sealed class Host(Dispatcher dispatcher) : IWindowHost
    {
        /// <summary>Tracks retirement of this owned host resource.</summary>
        private bool _disposed;

        /// <summary>Gets whether the actual host is shown and open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the host topmost policy used by Window.Show.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the number of actual resource disposal transitions.</summary>
        internal int Disposals { get; private set; }

        /// <inheritdoc/>
        public void Show()
        {
            dispatcher.VerifyAccess();
            ObjectDisposedException.ThrowIf(_disposed, this);
            IsOpen = true;
        }

        /// <inheritdoc/>
        public void Pump()
        {
            dispatcher.VerifyAccess();
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        /// <inheritdoc/>
        public void Invalidate() => Pump();

        /// <inheritdoc/>
        public void Dispose()
        {
            dispatcher.VerifyAccess();
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            IsOpen = false;
            Disposals++;
        }
    }

    /// <summary>Stores actual caller-thread observations taken before dispatcher or window cleanup.</summary>
    /// <param name="HasShutdownStarted">Whether the unrelated caller dispatcher was retired.</param>
    /// <param name="HasShutdownFinished">Whether its shutdown finished.</param>
    /// <param name="OriginalOwnerError">Whether Run reported the real dispatcher ownership error.</param>
    /// <param name="ContextUnchanged">Whether the caller's original synchronization context remains installed.</param>
    /// <param name="Pending">The actual callback status and execution count.</param>
    /// <param name="Host">The original caller window and actual host observations.</param>
    private sealed record CallerObservation(
        bool HasShutdownStarted,
        bool HasShutdownFinished,
        bool OriginalOwnerError,
        bool ContextUnchanged,
        PendingObservation Pending,
        HostObservation Host);

    /// <summary>Stores observations read by the application's genuine owner before its cleanup.</summary>
    /// <param name="DispatcherLive">Whether the application owner dispatcher remains live.</param>
    /// <param name="Host">The original owner window and actual host observations.</param>
    /// <param name="MainWindowPreserved">Whether the main-window reference was preserved.</param>
    /// <param name="CurrentPreserved">Whether the genuinely activated current application was preserved.</param>
    private sealed record OwnerObservation(
        bool DispatcherLive,
        HostObservation Host,
        bool MainWindowPreserved,
        bool CurrentPreserved);

    /// <summary>Stores the actual queued callback state before caller cleanup.</summary>
    /// <param name="Untouched">Whether the actual dispatcher operation is still pending.</param>
    /// <param name="Runs">The actual callback invocation count.</param>
    private sealed record PendingObservation(bool Untouched, int Runs);

    /// <summary>Stores genuine host observations before its creating thread performs cleanup.</summary>
    /// <param name="WindowPreserved">Whether the actual original window and host remain shown and attached.</param>
    /// <param name="Disposals">The actual owned host disposal count.</param>
    private sealed record HostObservation(bool WindowPreserved, int Disposals);
}
