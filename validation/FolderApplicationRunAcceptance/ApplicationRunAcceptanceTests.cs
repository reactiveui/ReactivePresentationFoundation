// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using RPF.Platform.Linux;

namespace RPF.FolderApplicationRunAcceptance;

/// <summary>Records positive native acceptance in a literal application run, once per process.</summary>
public sealed class ApplicationRunAcceptanceTests
{
    /// <summary>The forced mode with no presented chooser.</summary>
    private const string MissingChooserMode = "missing-chooser";

    /// <summary>The forced mode with a chooser that never reaches readiness.</summary>
    private const string NotReadyMode = "not-ready";

    /// <summary>The forced mode holding native visibility beyond the cancellation deadline.</summary>
    private const string LatePresentationMode = "late-presentation";

    /// <summary>The test timeout seconds observation or native driver state.</summary>
    private const int TestTimeoutSeconds = 50;

    /// <summary>The join seconds observation or native driver state.</summary>
    private const int JoinSeconds = 5;

    /// <summary>The owner width observation or native driver state.</summary>
    private const int OwnerWidth = 320;

    /// <summary>The owner height observation or native driver state.</summary>
    private const int OwnerHeight = 180;

    /// <summary>Accepts exactly once after the shutdown call returns, without assuming a WPF oracle result.</summary>
    /// <returns>The bounded RPF liveness assertions.</returns>
    [Test]
    public async Task AcceptAfterShutdownReturn()
    {
        var actual = await RunObservationAsync(null);

        await Assert.That(actual.Failure).IsNull();
        await Assert.That(actual.Submissions).IsEqualTo(1);
        await Assert.That(actual.Responses).IsEqualTo(1);
        await Assert.That(actual.Callbacks).IsEqualTo(1);
        await Assert.That(actual.StartedAtShutdownReturn).IsTrue();
        await Assert.That(actual.FinishedAtShutdownReturn).IsFalse();
        await Assert.That(actual.ExitCode).IsEqualTo(0);
        await Assert.That(actual.CallbackThread).IsEqualTo(actual.CallerThread);
        await Assert.That(actual.CallbackAccess).IsTrue();
        await Assert.That(actual.StartedAtCallback).IsTrue();
        await Assert.That(actual.FinishedAtCallback).IsFalse();
        await Assert.That(actual.Result).IsTrue();
        await Assert.That(actual.Folder).IsEqualTo(actual.Expected);
        await Assert.That(actual.FinishedAtDialogReturn).IsFalse();
        await Assert.That(actual.FinishedAfterRun).IsTrue();
        await Assert.That(actual.NativeOwnerOpen).IsEqualTo(actual.Owned);
        await Assert.That(actual.OwnerClosing).IsEqualTo(0);
        await Assert.That(actual.OwnerClosed).IsEqualTo(0);
        await Assert.That(string.Join(",", actual.Order)).IsEqualTo("show,shutdown-enter,started,shutdown-return,submit,folder-ok,dialog-return,finished,run-return");
    }

    /// <summary>Forces the pre-shutdown driver deadline and verifies that the application and caller exit.</summary>
    /// <returns>The cleanup assertions over the preserved expected failure.</returns>
    [Test]
    public async Task ForcedDeadlineStopsApplication()
    {
        var forcedFailure = Environment.GetEnvironmentVariable("RPF_APP_RUN_FORCE_FAILURE");
        await Assert.That(forcedFailure is MissingChooserMode or NotReadyMode or LatePresentationMode).IsTrue();
        var actual = await RunObservationAsync(forcedFailure);
        await Assert.That(actual.Failure).IsNotNull();
        await Assert.That(actual.CleanupFailure).IsNull();
        await Assert.That(actual.DeadlineTriggered).IsTrue();
        await Assert.That(actual.ApplicationStopRequested).IsTrue();
        await Assert.That(actual.RunReturned).IsTrue();
        await Assert.That(actual.CallerJoined).IsTrue();
        await Assert.That(actual.TimersStopped).IsTrue();
        await Assert.That(actual.ExitCode).IsEqualTo(1);
        if (forcedFailure == MissingChooserMode)
        {
            await Assert.That(actual.Result).IsNull();
        }
        else
        {
            await Assert.That(actual.Result).IsFalse();
        }

        if (forcedFailure == LatePresentationMode)
        {
            await Assert.That(actual.PresentationHeld).IsTrue();
            await Assert.That(actual.LatePresented).IsTrue();
            await Assert.That(actual.LatePresentedAfterDeadline).IsTrue();
            await Assert.That(actual.AbortMisses).IsGreaterThan(0);
            await Assert.That(actual.NativeCancellations).IsGreaterThan(0);
        }

        await Assert.That(actual.FailureCleanupSeconds).IsLessThan(JoinSeconds);
        await Assert.That(actual.Submissions).IsEqualTo(0);
        await Assert.That(actual.Callbacks).IsEqualTo(0);
        await Assert.That(actual.FinishedAfterRun).IsTrue();
        await Assert.That(actual.StartedAtShutdownReturn).IsFalse();
        await Assert.That(HasEvent(actual, "driver-failure")).IsTrue();
        await Assert.That(HasEvent(actual, "failure-shutdown")).IsTrue();
    }

    /// <summary>Finds a phase without allocating an additional event array.</summary>
    /// <param name="actual">The completed observation.</param>
    /// <param name="phase">The expected event.</param>
    /// <returns>Whether that phase was recorded.</returns>
    private static bool HasEvent(Observation actual, string phase)
    {
        foreach (var item in actual.Order)
        {
            if (item == phase)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Runs one isolated application caller and publishes its complete observation.</summary>
    /// <param name="forcedFailure">The optional deterministic pre-shutdown driver failure.</param>
    /// <returns>The completed observation after the caller has joined.</returns>
    private static async Task<Observation> RunObservationAsync(string? forcedFailure)
    {
        var mode = Environment.GetEnvironmentVariable("RPF_APP_RUN_OWNED") ?? throw new InvalidOperationException("Specify owned or ownerless and run one fresh process.");
        var completion = new TaskCompletionSource<Observation>(TaskCreationOptions.RunContinuationsAsynchronously);
        var caller = new Thread(() => Observe(mode == "owned", forcedFailure, completion)) { IsBackground = true };
        caller.Start();
        var actual = await completion.Task.WaitAsync(TimeSpan.FromSeconds(TestTimeoutSeconds));
        actual.CallerJoined = caller.Join(TimeSpan.FromSeconds(JoinSeconds));
        await Assert.That(actual.CallerJoined).IsTrue();
        var json = JsonSerializer.Serialize(actual);
        await TestContext.Current!.OutputWriter.WriteLineAsync(json);
        if (Environment.GetEnvironmentVariable("RPF_ACCEPTANCE_TRACE") is { } trace)
        {
            await File.AppendAllTextAsync(trace, json + Environment.NewLine);
        }

        return actual;
    }

    /// <param name="owned">The owned input for this native observation.</param>
    /// <param name="forcedFailure">The optional deterministic driver failure mode.</param>
    /// <param name="completion">The completion input for this native observation.</param>
    /// <summary>Owns the real application, native owner and public chooser on one dedicated caller.</summary>
    private static void Observe(bool owned, string? forcedFailure, TaskCompletionSource<Observation> completion)
    {
        try
        {
            var actual = new Observation { Owned = owned, CallerThread = Environment.CurrentManagedThreadId };
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            LinuxWpfBootstrap.Initialize();
            var dispatcher = app.Dispatcher;
            dispatcher.ShutdownStarted += (_, _) => actual.Record("started");
            dispatcher.ShutdownFinished += (_, _) => actual.Record("finished");
            var root = Directory.CreateTempSubdirectory("rpf-positive-apprun-").FullName;
            actual.Expected = Directory.CreateDirectory(Path.Combine(root, "SELECTED")).FullName;
            using var driver = new AcceptanceDriver(app, actual, forcedFailure, TimeProvider.System);
            driver.Register();
            _ = dispatcher.BeginInvoke(() => ShowChooser(owned, forcedFailure, actual, dispatcher, root));
            try
            {
                actual.ExitCode = app.Run();
            }
            finally
            {
                driver.Stop();
            }

            actual.RunReturned = true;
            actual.FinishedAfterRun = dispatcher.HasShutdownFinished;
            actual.Record("run-return");
            GC.KeepAlive(driver);
            completion.SetResult(actual);
        }
        catch (Exception exception)
        {
            completion.SetException(exception);
        }
    }

    /// <summary>Presents the chooser or deterministically omits it for the registration deadline control.</summary>
    /// <param name="owned">Whether a real shown window owns the chooser.</param>
    /// <param name="forcedFailure">The optional deterministic failure mode.</param>
    /// <param name="actual">The observation sink.</param>
    /// <param name="dispatcher">The application caller dispatcher.</param>
    /// <param name="root">The retained diagnostic directory.</param>
    private static void ShowChooser(bool owned, string? forcedFailure, Observation actual, Dispatcher dispatcher, string root)
    {
        if (forcedFailure == MissingChooserMode)
        {
            actual.Record("show-suppressed");
            return;
        }

        var owner = owned ? new Window { Title = "Positive acceptance native owner", Width = OwnerWidth, Height = OwnerHeight } : null;
        if (owner is not null)
        {
            owner.Closing += (_, _) => actual.OwnerClosing++;
            owner.Closed += (_, _) => actual.OwnerClosed++;
            owner.Show();
            actual.OwnerHost = owner.NativeHost?.GetType().FullName;
            actual.NativeOwnerOpen = owner.NativeHost is RPF.Presentation.IWindowHost { IsOpen: true };
        }

        var dialog = new OpenFolderDialog { Title = AcceptanceDriver.DialogTitle, InitialDirectory = root, AddToRecent = false };
        dialog.FolderOk += (_, _) =>
        {
            actual.Callbacks++;
            actual.CallbackThread = Environment.CurrentManagedThreadId;
            actual.CallbackAccess = dispatcher.CheckAccess();
            actual.StartedAtCallback = dispatcher.HasShutdownStarted;
            actual.FinishedAtCallback = dispatcher.HasShutdownFinished;
            actual.Record("folder-ok");
        };
        actual.Record("show");
        actual.Result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        actual.Folder = dialog.FolderName;
        actual.FinishedAtDialogReturn = dispatcher.HasShutdownFinished;
        actual.Record("dialog-return");
    }

    /// <summary>The observations are diagnostic RPF results until the separate WPF oracle is known.</summary>
    private sealed class Observation
    {
        /// <summary>Gets the ordered lifecycle observations.</summary>
        /// <value>The lifecycle observations in delivery order.</value>
        private readonly Lock _traceGate = new();

        /// <summary>Gets or sets whether actual native visibility was held before the deadline.</summary>
        /// <value>The native visibility gate observation.</value>
        public bool PresentationHeld { get; set; }

        /// <summary>Gets or sets whether the held native chooser subsequently became visible.</summary>
        /// <value>The released native visibility.</value>
        public bool LatePresented { get; set; }

        /// <summary>Gets or sets whether native visibility was released after the deadline.</summary>
        /// <value>The registration deadline ordering.</value>
        public bool LatePresentedAfterDeadline { get; set; }

        /// <summary>Gets or sets the number of abort polls with no visible chooser.</summary>
        /// <value>The retained cancellation polls.</value>
        public int AbortMisses { get; set; }

        /// <summary>Gets or sets the number of native cancellation responses during failure cleanup.</summary>
        /// <value>The native cancellation attempts.</value>
        public int NativeCancellations { get; set; }

        /// <summary>Gets or sets the elapsed failure-to-run-return cleanup time.</summary>
        /// <value>The cleanup duration in seconds.</value>
        public double FailureCleanupSeconds { get; set; }

        /// <summary>Gets or sets whether the caller thread was joined.</summary>
        /// <value>The completed caller join.</value>
        public bool CallerJoined { get; set; }

        /// <summary>Gets or sets whether the application run returned.</summary>
        /// <value>The completed application run.</value>
        public bool RunReturned { get; set; }

        /// <summary>Gets or sets whether the registration deadline expired.</summary>
        /// <value>The observed driver deadline.</value>
        public bool DeadlineTriggered { get; set; }

        /// <summary>Gets or sets whether explicit failure shutdown was requested on the caller.</summary>
        /// <value>The caller cleanup request.</value>
        public bool ApplicationStopRequested { get; set; }

        /// <summary>Gets or sets whether native and managed timers were retired.</summary>
        /// <value>The completed timer retirement.</value>
        public bool TimersStopped { get; set; }

        /// <summary>Gets or sets a secondary cleanup failure without replacing the original failure.</summary>
        /// <value>The secondary failure, if any.</value>
        public string? CleanupFailure { get; set; }

        /// <summary>Gets or sets the recorded owned.</summary>
        /// <value>The recorded owned.</value>
        public bool Owned { get; init; }

        /// <summary>Gets or sets the recorded owner host.</summary>
        /// <value>The recorded owner host.</value>
        public string? OwnerHost { get; set; }

        /// <summary>Gets or sets the recorded native owner open.</summary>
        /// <value>The recorded native owner open.</value>
        public bool NativeOwnerOpen { get; set; }

        /// <summary>Gets or sets the recorded caller thread.</summary>
        /// <value>The recorded caller thread.</value>
        public int CallerThread { get; init; }

        /// <summary>Gets or sets the recorded callback thread.</summary>
        /// <value>The recorded callback thread.</value>
        public int CallbackThread { get; set; }

        /// <summary>Gets or sets the recorded callback access.</summary>
        /// <value>The recorded callback access.</value>
        public bool CallbackAccess { get; set; }

        /// <summary>Gets or sets the recorded started at shutdown return.</summary>
        /// <value>The recorded started at shutdown return.</value>
        public bool StartedAtShutdownReturn { get; set; }

        /// <summary>Gets or sets the recorded finished at shutdown return.</summary>
        /// <value>The recorded finished at shutdown return.</value>
        public bool FinishedAtShutdownReturn { get; set; }

        /// <summary>Gets or sets the recorded started at callback.</summary>
        /// <value>The recorded started at callback.</value>
        public bool StartedAtCallback { get; set; }

        /// <summary>Gets or sets the recorded finished at callback.</summary>
        /// <value>The recorded finished at callback.</value>
        public bool FinishedAtCallback { get; set; }

        /// <summary>Gets or sets the recorded finished at dialog return.</summary>
        /// <value>The recorded finished at dialog return.</value>
        public bool FinishedAtDialogReturn { get; set; }

        /// <summary>Gets or sets the recorded finished after run.</summary>
        /// <value>The recorded finished after run.</value>
        public bool FinishedAfterRun { get; set; }

        /// <summary>Gets or sets the recorded result.</summary>
        /// <value>The recorded result.</value>
        public bool? Result { get; set; }

        /// <summary>Gets or sets the recorded callbacks.</summary>
        /// <value>The recorded callbacks.</value>
        public int Callbacks { get; set; }

        /// <summary>Gets or sets the recorded submissions.</summary>
        /// <value>The recorded submissions.</value>
        public int Submissions { get; set; }

        /// <summary>Gets or sets the recorded responses.</summary>
        /// <value>The recorded responses.</value>
        public int Responses { get; set; }

        /// <summary>Gets or sets the recorded owner closing.</summary>
        /// <value>The recorded owner closing.</value>
        public int OwnerClosing { get; set; }

        /// <summary>Gets or sets the recorded owner closed.</summary>
        /// <value>The recorded owner closed.</value>
        public int OwnerClosed { get; set; }

        /// <summary>Gets or sets the recorded exit code.</summary>
        /// <value>The recorded exit code.</value>
        public int ExitCode { get; set; }

        /// <summary>Gets or sets the recorded expected.</summary>
        /// <value>The recorded expected.</value>
        public string Expected { get; set; } = string.Empty;

        /// <summary>Gets or sets the recorded folder.</summary>
        /// <value>The recorded folder.</value>
        public string Folder { get; set; } = string.Empty;

        /// <summary>Gets or sets the recorded failure.</summary>
        /// <value>The recorded failure.</value>
        public string? Failure { get; set; }

        /// <summary>Gets the ordered lifecycle observations.</summary>
        /// <value>The lifecycle observations in delivery order.</value>
        public ConcurrentQueue<string> Order { get; } = new();

        /// <summary>Performs the record observation step.</summary>
        /// <param name="phase">The phase input for this native observation.</param>
        internal void Record(string phase)
        {
            Order.Enqueue(phase);
            if (Environment.GetEnvironmentVariable("RPF_ACCEPTANCE_TRACE") is not { } trace)
            {
                return;
            }

            lock (_traceGate)
            {
                var detail = $"{TimeProvider.System.GetUtcNow():O} thread={Environment.CurrentManagedThreadId} phase={phase} " +
                    $"submissions={Submissions} responses={Responses} callbacks={Callbacks} " +
                    $"shutdown-return={StartedAtShutdownReturn}/{FinishedAtShutdownReturn} " +
                    $"callback-flags={StartedAtCallback}/{FinishedAtCallback}{Environment.NewLine}";
                File.AppendAllText(trace, detail);
            }
        }
    }

    /// <summary>Registers a GTK timer before shutdown; it never calls the generic dispatcher after shutdown.</summary>
    private sealed class AcceptanceDriver : IDisposable
    {
        /// <summary>The dialog title observation or native driver state.</summary>
        internal const string DialogTitle = "Positive application run acceptance";

        /// <summary>The accept response observation or native driver state.</summary>
        private const int AcceptResponse = 1;

        /// <summary>The timer interval milliseconds observation or native driver state.</summary>
        private const uint TimerIntervalMilliseconds = 50;

        /// <summary>The ordinary registration-to-completion deadline.</summary>
        private const int DeadlineSeconds = 30;

        /// <summary>The shorter deadline used by deterministic failure controls.</summary>
        private const int ForcedDeadlineSeconds = 3;

        /// <summary>The visibility release delay after the registration deadline.</summary>
        private const int LateReleaseSeconds = 1;

        /// <summary>The application exit code for a preserved driver failure.</summary>
        private const int FailureExitCode = 1;

        /// <summary>The cancel response observation or native driver state.</summary>
        private const int CancelResponse = -6;

        /// <summary>The dispatcher observation or native driver state.</summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>The actual observation or native driver state.</summary>
        private readonly Observation _actual;

        /// <summary>The tick observation or native driver state.</summary>
        private readonly NativeMethods.Tick _tick;

        /// <summary>The response observation or native driver state.</summary>
        private readonly NativeMethods.Response _response;

        /// <summary>Serializes source publication with watchdog and caller cleanup.</summary>
        private readonly Lock _sourceGate = new();

        /// <summary>The caller-owned application stopped after a driver failure.</summary>
        private readonly Application _application;

        /// <summary>The clock supplying a monotonic registration deadline.</summary>
        private readonly TimeProvider _clock;

        /// <summary>The selected deadline interval.</summary>
        private readonly TimeSpan _deadline;

        /// <summary>The optional deterministic failure mode.</summary>
        private readonly string? _forcedFailure;

        /// <summary>The GTK-thread abort callback retained through cleanup.</summary>
        private readonly NativeMethods.Tick _abort;

        /// <summary>The global show hook retained only by the isolated late-visibility control.</summary>
        private readonly NativeMethods.EmissionHook _showHook;

        /// <summary>The delayed native visibility callback.</summary>
        private readonly NativeMethods.Tick _showLate;

        /// <summary>The native destruction observer protecting the borrowed late window.</summary>
        private readonly NativeMethods.Destroy _destroy;

        /// <summary>The prepared observation or native driver state.</summary>
        private bool _prepared;

        /// <summary>The requested observation or native driver state.</summary>
        private bool _requested;

        /// <summary>The returned observation or native driver state.</summary>
        private int _returned;

        /// <summary>The registration timestamp, published before native setup.</summary>
        private long _registeredAt;

        /// <summary>The first failure timestamp used to bound cleanup.</summary>
        private long _failureAt;

        /// <summary>The independent managed deadline timer.</summary>
        private ITimer? _watchdog;

        /// <summary>The queued GTK abort source.</summary>
        private int _abortSource;

        /// <summary>Whether a driver failure has already requested cleanup.</summary>
        private int _failureRequested;

        /// <summary>Whether caller cleanup has retired this driver.</summary>
        private bool _stopped;

        /// <summary>The native show signal identifier.</summary>
        private uint _showSignal;

        /// <summary>The global show hook identifier.</summary>
        private ulong _showHookId;

        /// <summary>The delayed native visibility source identifier.</summary>
        private int _lateSource;

        /// <summary>The borrowed native chooser, cleared by its destroy signal.</summary>
        private nint _lateWindow;

        /// <summary>Whether the late show callback may release native visibility.</summary>
        private bool _releaseVisibility;

        /// <summary>The source observation or native driver state.</summary>
        private int _source;

        /// <summary>Initializes a new instance of the <see cref="AcceptanceDriver"/> class.</summary>
        /// <param name="application">The caller-owned application.</param>
        /// <param name="actual">The actual input for this native observation.</param>
        /// <param name="forcedFailure">The optional deterministic failure mode.</param>
        /// <param name="clock">The monotonic registration clock.</param>
        internal AcceptanceDriver(Application application, Observation actual, string? forcedFailure, TimeProvider clock)
        {
            _application = application;
            _dispatcher = application.Dispatcher;
            _forcedFailure = forcedFailure;
            _clock = clock;
            _deadline = TimeSpan.FromSeconds(forcedFailure is null ? DeadlineSeconds : ForcedDeadlineSeconds);
            _abort = Abort;
            _showHook = DelayShow;
            _showLate = ShowLate;
            _destroy = (_, _) => Volatile.Write(ref _lateWindow, 0);
            _actual = actual;
            _tick = Tick;
            _response = (_, response, _) =>
            {
                if (response != AcceptResponse)
                {
                    return;
                }

                _actual.Responses++;
            };
        }

        /// <summary>Retires all driver resources on every application setup or run exit path.</summary>
        public void Dispose() => Stop();

        /// <summary>Performs the register observation step.</summary>
        internal void Register()
        {
            Volatile.Write(ref _registeredAt, _clock.GetTimestamp());
            _watchdog = _clock.CreateTimer(
                static state => ((AcceptanceDriver)state!).RequestFailure(new TimeoutException("Registration deadline expired.")),
                this,
                _deadline,
                Timeout.InfiniteTimeSpan);
            var worker = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkSharedDispatcher", throwOnError: true)!;
            foreach (var method in worker.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
            {
                if (method.Name != "Invoke" || method.GetParameters()[0].ParameterType.GetGenericArguments().Length != 1)
                {
                    continue;
                }

                Func<uint> add = () =>
                {
                    if (_forcedFailure == LatePresentationMode)
                    {
                        _showSignal = NativeMethods.LookupSignal("show", NativeMethods.WindowType());
                        _showHookId = NativeMethods.AddHook(_showSignal, 0, Marshal.GetFunctionPointerForDelegate(_showHook), 0, 0);
                        if (_showHookId == 0)
                        {
                            throw new InvalidOperationException("The controlled native show hook could not be installed.");
                        }
                    }

                    return NativeMethods.AddTimer(TimerIntervalMilliseconds, Marshal.GetFunctionPointerForDelegate(_tick), 0);
                };
                Volatile.Write(ref _source, unchecked((int)(uint)method.MakeGenericMethod(typeof(uint)).Invoke(null, [add])!));
                return;
            }

            throw new MissingMethodException("GTK worker entry point was not found.");
        }

        /// <summary>Performs the stop observation step.</summary>
        internal void Stop()
        {
            lock (_sourceGate)
            {
                if (_stopped)
                {
                    return;
                }

                _stopped = true;
                if (Volatile.Read(ref _failureAt) != 0)
                {
                    _actual.FailureCleanupSeconds = _clock.GetElapsedTime(Volatile.Read(ref _failureAt)).TotalSeconds;
                }

                _watchdog?.Dispose();
                RemoveSource(Interlocked.Exchange(ref _source, 0));
                RemoveSource(Interlocked.Exchange(ref _abortSource, 0));
                RemoveSource(Interlocked.Exchange(ref _lateSource, 0));
                if (_showHookId != 0)
                {
                    NativeMethods.RemoveHook(_showSignal, _showHookId);
                    _showHookId = 0;
                }

                _actual.TimersStopped = true;
            }
        }

        /// <summary>Retires a published GLib source without deleting any filesystem artifacts.</summary>
        /// <param name="source">The registered source identifier, or zero.</param>
        private static void RemoveSource(int source)
        {
            if (source == 0)
            {
                return;
            }

            _ = NativeMethods.RemoveTimer(unchecked((uint)source));
        }

        /// <summary>Performs the find dialog observation step.</summary>
        /// <returns>The native operation result.</returns>
        private static nint FindDialog()
        {
            var windows = NativeMethods.Windows();
            try
            {
                for (var node = windows; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
                {
                    var window = Marshal.ReadIntPtr(node);
                    if (NativeMethods.Visible(window) != 0 && Marshal.PtrToStringUTF8(NativeMethods.Title(window)) == DialogTitle)
                    {
                        return window;
                    }
                }
            }
            finally
            {
                NativeMethods.FreeList(windows);
            }

            return 0;
        }

        /// <summary>Performs the find chooser observation step.</summary>
        /// <param name="widget">The widget input for this native observation.</param>
        /// <returns>The native operation result.</returns>
        private static nint FindChooser(nint widget)
        {
            if (NativeMethods.IsA(widget, NativeMethods.ChooserType()) != 0)
            {
                return widget;
            }

            if (NativeMethods.IsA(widget, NativeMethods.ContainerType()) == 0)
            {
                return 0;
            }

            var children = NativeMethods.Children(widget);
            try
            {
                for (var node = children; node != 0; node = Marshal.ReadIntPtr(node, IntPtr.Size))
                {
                    var found = FindChooser(Marshal.ReadIntPtr(node));
                    if (found != 0)
                    {
                        return found;
                    }
                }
            }
            finally
            {
                NativeMethods.FreeList(children);
            }

            return 0;
        }

        /// <summary>Performs the read owned observation step.</summary>
        /// <param name="text">The text input for this native observation.</param>
        /// <returns>The native operation result.</returns>
        private static string? ReadOwned(nint text)
        {
            try
            {
                return Marshal.PtrToStringUTF8(text);
            }
            finally
            {
                NativeMethods.Free(text);
            }
        }

        /// <summary>Performs the tick observation step.</summary>
        /// <param name="data">The data input for this native observation.</param>
        /// <returns>The native operation result.</returns>
        private int Tick(nint data)
        {
            try
            {
                if (_clock.GetElapsedTime(Volatile.Read(ref _registeredAt)) >= _deadline)
                {
                    RequestFailure(new TimeoutException("Registration deadline expired before acceptance."));
                    Volatile.Write(ref _source, 0);
                    return 0;
                }

                var window = _forcedFailure == MissingChooserMode ? 0 : FindDialog();
                return window == 0 || _forcedFailure is NotReadyMode or LatePresentationMode ? 1 : Step(window);
            }
            catch (Exception exception)
            {
                RequestFailure(exception);
                Volatile.Write(ref _source, 0);
                return 0;
            }
        }

        /// <summary>Queues bounded native cancellation and explicit caller shutdown, preserving the first failure.</summary>
        /// <param name="failure">The original driver error.</param>
        private void RequestFailure(Exception failure)
        {
            lock (_sourceGate)
            {
                if (_stopped || Interlocked.Exchange(ref _failureRequested, 1) != 0)
                {
                    return;
                }

                Volatile.Write(ref _failureAt, _clock.GetTimestamp());
                _actual.Failure = failure.ToString();
                _actual.DeadlineTriggered = failure is TimeoutException;
                _actual.Record("driver-failure");
                if (!_dispatcher.HasShutdownStarted)
                {
                    _ = _dispatcher.BeginInvoke(StopApplication);
                }

                var source = NativeMethods.AddTimer(TimerIntervalMilliseconds, Marshal.GetFunctionPointerForDelegate(_abort), 0);
                Volatile.Write(ref _abortSource, unchecked((int)source));
            }
        }

        /// <summary>Stops an explicitly shut down application after a pre-shutdown driver failure.</summary>
        private void StopApplication()
        {
            try
            {
                _actual.ApplicationStopRequested = true;
                _actual.Record("failure-shutdown");
                _application.Shutdown(FailureExitCode);
            }
            catch (Exception exception)
            {
                _actual.CleanupFailure = exception.ToString();
            }
        }

        /// <summary>Cancels an actual chooser independently of the failure control's suppressed discovery.</summary>
        /// <param name="data">The unused native callback state.</param>
        /// <returns>One to retain cancellation intent until the caller stops the driver.</returns>
        private int Abort(nint data)
        {
            lock (_sourceGate)
            {
                if (_stopped)
                {
                    return 0;
                }
            }

            try
            {
                var window = FindDialog();
                if (window == 0)
                {
                    _actual.AbortMisses++;
                    return 1;
                }

                _actual.NativeCancellations++;
                NativeMethods.Respond(window, CancelResponse);
            }
            catch (Exception exception)
            {
                _actual.CleanupFailure = exception.ToString();
            }

            return 1;
        }

        /// <summary>Holds the real chooser hidden until cancellation has already missed it.</summary>
        /// <param name="hint">The unused native emission hint.</param>
        /// <param name="count">The native argument count.</param>
        /// <param name="values">The native argument array whose first value is the widget.</param>
        /// <param name="data">The unused native hook state.</param>
        /// <returns>One to keep the hook active until driver disposal.</returns>
        private int DelayShow(nint hint, uint count, nint values, nint data)
        {
            if (_releaseVisibility)
            {
                return 1;
            }

            var window = NativeMethods.ValueObject(values);
            if (NativeMethods.IsA(window, NativeMethods.WindowType()) == 0 || Marshal.PtrToStringUTF8(NativeMethods.Title(window)) != DialogTitle)
            {
                return 1;
            }

            try
            {
                if (!_actual.PresentationHeld)
                {
                    _actual.PresentationHeld = true;
                    Volatile.Write(ref _lateWindow, window);
                    _ = NativeMethods.Connect(window, "destroy", Marshal.GetFunctionPointerForDelegate(_destroy), 0, 0, 0);
                    var remaining = _deadline + TimeSpan.FromSeconds(LateReleaseSeconds) - _clock.GetElapsedTime(Volatile.Read(ref _registeredAt));
                    var interval = checked((uint)Math.Max(TimerIntervalMilliseconds, remaining.TotalMilliseconds));
                    var source = NativeMethods.AddTimer(interval, Marshal.GetFunctionPointerForDelegate(_showLate), 0);
                    Volatile.Write(ref _lateSource, unchecked((int)source));
                    _actual.Record("presentation-held");
                }

                NativeMethods.HideWidget(window);
            }
            catch (Exception exception)
            {
                RequestFailure(exception);
            }

            return 1;
        }

        /// <summary>Releases native visibility after the deadline while the modal call remains active.</summary>
        /// <param name="data">The unused native callback state.</param>
        /// <returns>Zero to retire this one-shot visibility callback.</returns>
        private int ShowLate(nint data)
        {
            Volatile.Write(ref _lateSource, 0);
            var window = Volatile.Read(ref _lateWindow);
            if (window == 0)
            {
                return 0;
            }

            try
            {
                _releaseVisibility = true;
                NativeMethods.ShowWidget(window);
                _actual.LatePresented = NativeMethods.Visible(window) != 0;
                _actual.LatePresentedAfterDeadline = _clock.GetElapsedTime(Volatile.Read(ref _registeredAt)) >= _deadline;
                _actual.Record("late-visible");
            }
            catch (Exception exception)
            {
                RequestFailure(exception);
            }

            return 0;
        }

        /// <summary>Performs the step observation step.</summary>
        /// <param name="window">The window input for this native observation.</param>
        /// <returns>The native operation result.</returns>
        private int Step(nint window)
        {
            var chooser = FindChooser(window);
            var button = NativeMethods.ResponseWidget(window, AcceptResponse);
            if (chooser == 0 || button == 0 || NativeMethods.Sensitive(chooser) == 0 || NativeMethods.Sensitive(button) == 0)
            {
                return 1;
            }

            if (!_prepared)
            {
                _prepared = true;
                _ = NativeMethods.Select(chooser, _actual.Expected);
                return 1;
            }

            if (ReadOwned(NativeMethods.FileName(chooser)) != _actual.Expected || string.IsNullOrEmpty(ReadOwned(NativeMethods.Folder(chooser))))
            {
                return 1;
            }

            if (!_requested)
            {
                _requested = true;
                _ = NativeMethods.Connect(window, "response", Marshal.GetFunctionPointerForDelegate(_response), 0, 0, 0);
                _ = _dispatcher.BeginInvoke(() =>
                {
                    _actual.Record("shutdown-enter");
                    _dispatcher.InvokeShutdown();
                    _actual.StartedAtShutdownReturn = _dispatcher.HasShutdownStarted;
                    _actual.FinishedAtShutdownReturn = _dispatcher.HasShutdownFinished;
                    _actual.Record("shutdown-return");
                    Volatile.Write(ref _returned, 1);
                });
                return 1;
            }

            if (Volatile.Read(ref _returned) == 0)
            {
                return 1;
            }

            _actual.Submissions++;
            _actual.Record("submit");
            Volatile.Write(ref _source, 0);
            NativeMethods.Respond(window, AcceptResponse);
            return 0;
        }
    }
}
