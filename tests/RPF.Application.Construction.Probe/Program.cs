// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Nodes;

namespace RPF.Application.Construction.Probe;

/// <summary>Runs each genuine application-construction scenario in a fresh process without reflected or fabricated instances.</summary>
internal static class Program
{
    /// <summary>The real host allocation extent used by the injected boundary.</summary>
    private const int HostBytes = 64;

    /// <summary>The bounded worker handoff deadline.</summary>
    private const int TimeoutMilliseconds = 5_000;

    /// <summary>The two constructor-shown window hosts.</summary>
    private const int ConstructorHosts = 2;

    /// <summary>The unchanged observation key shared by independent caller-ownership scenarios.</summary>
    private const string CallerDispatcherStillLive = "callerDispatcherStillLive";

    /// <summary>Runs one scenario, reports every observable and rejects any failed requirement.</summary>
    /// <param name="args">Exactly one named scenario.</param>
    /// <returns>Zero on a passing scenario; one on an observed requirement failure.</returns>
    private static int Main(string[] args)
    {
        try
        {
            var scenario = args.Length == 1 ? args[0] : throw new ArgumentException("Supply one construction scenario name.");
            var requirements = scenario switch
            {
                "current-in-derived-constructor" => CurrentDuringConstruction(),
                "constructor-show-throw" => ConstructorFailure(),
                "duplicate-owner" => DuplicateOwner(),
                "foreign-factory-publication" => ForeignPublication(),
                "caller-before-factory" => CallerBeforeFactory(),
                "failed-before-base-then-caller" => FailureBeforeBaseThenCaller(),
                "factory-throw-after-activation" => FailureAfterActivationBeforeReturn(),
                _ => throw new ArgumentException("Unknown construction scenario."),
            };
            WriteReceipt(scenario, requirements);
            foreach (var requirement in requirements.Values)
            {
                if (!requirement)
                {
                    return 1;
                }
            }

            return 0;
        }
        catch (Exception error)
        {
            WriteFailure(error);
            return 1;
        }
    }

    /// <summary>Writes independently observed boolean requirements directly to the actual standard-output stream.</summary>
    /// <param name="scenario">The genuine fresh-process scenario.</param>
    /// <param name="requirements">The unchanged public-operation observations.</param>
    private static void WriteReceipt(string scenario, Dictionary<string, bool> requirements)
    {
        var observations = new JsonObject();
        foreach (var requirement in requirements)
        {
            observations[requirement.Key] = requirement.Value;
        }

        var receipt = new JsonObject { [nameof(scenario)] = scenario, [nameof(requirements)] = observations };
        using var output = Console.OpenStandardOutput();
        using var writer = new Utf8JsonWriter(output);
        receipt.WriteTo(writer);
        writer.Flush();
    }

    /// <summary>Writes an actual failure directly to standard error without reflection-based object serialization.</summary>
    /// <param name="error">The same caught scenario or receipt failure.</param>
    private static void WriteFailure(Exception error)
    {
        var receipt = new JsonObject { [nameof(error)] = error.ToString() };
        using var output = Console.OpenStandardError();
        using var writer = new Utf8JsonWriter(output);
        receipt.WriteTo(writer);
        writer.Flush();
    }

    /// <summary>Observes unavailable Current during derived construction and completed-result publication.</summary>
    /// <returns>The public-construction observations.</returns>
    private static Dictionary<string, bool> CurrentDuringConstruction()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var unownedInsideFactory = false;
        var application = construction.Create(() =>
        {
            var completed = new ObservingApplication();
            unownedInsideFactory = construction.Application is null && Rejects(static () => _ = System.Windows.Application.Current);
            return completed;
        });
        PresentationRuntime.ActivateApplication(application);
        var result = new Dictionary<string, bool>
        {
            ["currentUnavailableInsideGenuineDerivedConstructor"] = ((ObservingApplication)application).SawUnavailableCurrent,
            ["derivedConstructorCompleted"] = ((ObservingApplication)application).Completed,
            ["factoryResultNotOwnedBeforeReturn"] = unownedInsideFactory,
            ["completedFactoryResultCaptured"] = ReferenceEquals(construction.Application, application),
            ["factoryInvocationCannotRepeat"] = Rejects(() => _ = construction.Create(() => application)),
            ["idempotentActivationPreserved"] = ReferenceEquals(System.Windows.Application.Current, application),
        };
        application.Shutdown();
        return result;
    }

    /// <summary>Leaves a failed constructor unowned and releases its shown hosts on the admitted dispatcher's cleanup.</summary>
    /// <returns>The actual construction, allocation and cleanup observations.</returns>
    private static Dictionary<string, bool> ConstructorFailure()
    {
        var constructorError = new InvalidOperationException("genuine derived constructor failure");
        var closingError = new InvalidOperationException("closing handler that dispatcher shutdown never raises");
        var hostError = new InvalidOperationException("later host disposal failure");
        var factory = new AllocationFactory(hostError);
        PresentationRuntime.HostFactory = factory;
        var construction = PresentationRuntime.BeginApplicationConstruction();
        Exception? caught = null;
        try
        {
            _ = construction.Create(() => new ThrowingApplication(constructorError, closingError));
        }
        catch (InvalidOperationException error)
        {
            caught = error;
        }

        var owned = construction.Application;
        var unownedHostsRemainLive = factory.Released == 0 && factory.LiveBytes == ConstructorHosts * HostBytes;
        Exception? dispatcherCleanupError = null;
        try
        {
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        }
        catch (InvalidOperationException error)
        {
            dispatcherCleanupError = error;
        }

        // As in WPF, dispatcher shutdown retires windows without raising Closing, so the host failure is the first one.
        return new()
        {
            ["originalConstructorExceptionPreserved"] = ReferenceEquals(caught, constructorError),
            ["failedConstructorNotCaptured"] = owned is null && construction.Application is null,
            ["failedConstructorDidNotPublishCurrent"] = Rejects(static () => _ = System.Windows.Application.Current),
            ["constructorHostsAwaitOwnerDispatcherCleanup"] = unownedHostsRemainLive,
            ["allConstructorWindowsClosedByOwnerDispatcher"] = factory.AllWindowsClosed,
            ["actualHostsAllocated"] = factory.Created == ConstructorHosts,
            ["everyUnmanagedHostAllocationReleased"] = factory.Released == ConstructorHosts && factory.LiveBytes == 0,
            ["firstDispatcherCleanupFailureRetainedSeparately"] = ReferenceEquals(dispatcherCleanupError, hostError),
            ["unownedTokenRetainedNoCleanupFailure"] = construction.CleanupFailure is null,
        };
    }

    /// <summary>Rejects same- and foreign-thread duplicates and foreign activation without closing the caller's existing host.</summary>
    /// <returns>The genuine singleton/dispatcher observations.</returns>
    private static Dictionary<string, bool> DuplicateOwner()
    {
        var factory = new AllocationFactory(null);
        PresentationRuntime.HostFactory = factory;
        var caller = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(caller);
        var window = new Window();
        window.Show();
        var sameRejected = Rejects(static () => _ = new System.Windows.Application());
        var startupRejected = Rejects(static () => _ = PresentationRuntime.BeginApplicationConstruction());
        var foreignRejected = false;
        var activationRejected = false;
        var worker = new Thread(() =>
        {
            foreignRejected = Rejects(static () => _ = new System.Windows.Application());
            activationRejected = Rejects(() => PresentationRuntime.ActivateApplication(caller));
        }) { IsBackground = true };
        worker.Start();
        RequireJoined(worker);
        var result = new Dictionary<string, bool>
        {
            ["sameThreadDuplicateRejected"] = sameRejected,
            ["foreignThreadDuplicateRejected"] = foreignRejected,
            ["foreignActivationRejected"] = activationRejected,
            ["startupAdmissionRejectedCallerOwnedCurrent"] = startupRejected,
            ["callerCurrentUnchanged"] = ReferenceEquals(System.Windows.Application.Current, caller),
            ["callerHostStillOpen"] = window.IsVisible && factory.Released == 0 && factory.LiveBytes == HostBytes,
            [CallerDispatcherStillLive] = !Dispatcher.CurrentDispatcher.HasShutdownStarted,
        };
        caller.Shutdown();
        result["callerExplicitCleanupReleasedHost"] = factory.Released == 1 && factory.LiveBytes == 0;
        return result;
    }

    /// <summary>Refuses to claim a genuine application published on another dispatcher during factory execution.</summary>
    /// <returns>The foreign-owner safety observations.</returns>
    private static Dictionary<string, bool> ForeignPublication()
    {
        var factory = new AllocationFactory(null);
        PresentationRuntime.HostFactory = factory;
        var construction = PresentationRuntime.BeginApplicationConstruction();
        using var ready = new ManualResetEventSlim(false);
        using var close = new ManualResetEventSlim(false);
        System.Windows.Application? foreign = null;
        Exception? workerError = null;
        var worker = new Thread(() =>
        {
            try
            {
                foreign = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                PresentationRuntime.ActivateApplication(foreign);
                new Window().Show();
                ready.Set();
                if (!close.Wait(TimeoutMilliseconds))
                {
                    throw new TimeoutException("Foreign owner cleanup was not requested.");
                }

                foreign.Shutdown();
            }
            catch (Exception error)
            {
                workerError = error;
                ready.Set();
            }
        }) { IsBackground = true };
        var rejected = false;
        var untouched = false;
        try
        {
            rejected = Rejects(() => _ = construction.Create(() =>
            {
                worker.Start();
                if (!ready.Wait(TimeoutMilliseconds) || foreign is null)
                {
                    throw new TimeoutException("Foreign application publication did not finish.");
                }

                return foreign ?? throw new InvalidOperationException("The genuine foreign application was not published.");
            }));
            untouched = construction.Application is null && construction.CleanupFailure is null && factory.Released == 0;
        }
        finally
        {
            close.Set();
            RequireJoined(worker);
        }

        return new()
        {
            ["foreignFactoryResultRejected"] = rejected,
            ["foreignAppNotClaimedOrClosedByOtherDispatcher"] = untouched,
            ["foreignOwnerCompletedOwnCleanup"] = workerError is null && factory.Released == 1 && factory.LiveBytes == 0,
        };
    }

    /// <summary>Rechecks admission so a caller app appearing before factory invocation cannot be adopted by an earlier token.</summary>
    /// <returns>The delayed caller-owned safety observations.</returns>
    private static Dictionary<string, bool> CallerBeforeFactory()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var caller = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(caller);
        var invoked = false;
        var rejected = Rejects(() => _ = construction.Create(() =>
        {
            invoked = true;
            return caller;
        }));
        var result = new Dictionary<string, bool>
        {
            ["factoryAdmissionRechecked"] = rejected && !invoked,
            ["callerAppNotClaimed"] = construction.Application is null,
            ["callerCurrentPreserved"] = ReferenceEquals(System.Windows.Application.Current, caller),
            [CallerDispatcherStillLive] = !Dispatcher.CurrentDispatcher.HasShutdownStarted,
        };
        caller.Shutdown();
        return result;
    }

    /// <summary>A genuine pre-base constructor failure cannot make its completed token adopt a later caller application.</summary>
    /// <returns>The actual failed-attempt and caller-owned host observations.</returns>
    private static Dictionary<string, bool> FailureBeforeBaseThenCaller()
    {
        var original = new InvalidOperationException("genuine pre-base constructor failure");
        var construction = PresentationRuntime.BeginApplicationConstruction();
        Exception? observed = null;
        try
        {
            _ = construction.Create(() => new BeforeBaseFailingApplication(original));
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        var initiallyUnowned = construction.Application is null;
        var factory = new AllocationFactory(null);
        PresentationRuntime.HostFactory = factory;
        var caller = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        PresentationRuntime.ActivateApplication(caller);
        var window = new Window();
        window.Show();
        var remainedUnowned = construction.Application is null;
        construction.Application?.Shutdown();
        var result = new Dictionary<string, bool>
        {
            ["originalPreBaseConstructorExceptionPreserved"] = ReferenceEquals(observed, original),
            ["failedAttemptInitiallyHadNoPublishedApp"] = initiallyUnowned,
            ["completedTokenDidNotAdoptLaterCaller"] = remainedUnowned && construction.Application is null,
            ["laterCallerCurrentPreserved"] = ReferenceEquals(System.Windows.Application.Current, caller),
            ["laterCallerHostNotClosedByTokenCleanup"] = window.IsVisible && factory.Released == 0 && factory.LiveBytes == HostBytes,
            [CallerDispatcherStillLive] = !Dispatcher.CurrentDispatcher.HasShutdownStarted,
            ["unownedAttemptRetainedNoCleanupFailure"] = construction.CleanupFailure is null,
        };
        caller.Shutdown();
        result["callerExplicitCleanupReleasedHost"] = factory.Released == 1 && factory.LiveBytes == 0;
        return result;
    }

    /// <summary>A factory throwing before return cannot transfer an explicitly activated application to its token.</summary>
    /// <returns>The actual factory-error and nonadoption observations.</returns>
    private static Dictionary<string, bool> FailureAfterActivationBeforeReturn()
    {
        var original = new InvalidOperationException("factory failed after explicit activation before return");
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var factory = new AllocationFactory(null);
        PresentationRuntime.HostFactory = factory;
        System.Windows.Application? application = null;
        Exception? observed = null;
        try
        {
            _ = construction.Create(() =>
            {
                application = new() { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                PresentationRuntime.ActivateApplication(application);
                new Window().Show();
                throw original;
            });
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        var result = new Dictionary<string, bool>
        {
            ["originalFactoryExceptionPreserved"] = ReferenceEquals(observed, original),
            ["failedBeforeReturnResultNotAdopted"] = construction.Application is null,
            ["explicitlyActivatedCurrentPreserved"] = application is not null && ReferenceEquals(System.Windows.Application.Current, application),
            ["unreturnedApplicationHostNotClosedByToken"] = factory.Released == 0 && factory.LiveBytes == HostBytes,
            ["unownedAttemptRetainedNoCleanupFailure"] = construction.CleanupFailure is null,
            [CallerDispatcherStillLive] = !Dispatcher.CurrentDispatcher.HasShutdownStarted,
        };
        application?.Shutdown();
        result["factoryOwnerCleanupReleasedHost"] = factory.Released == 1 && factory.LiveBytes == 0;
        return result;
    }

    /// <summary>Checks a real operation rejects admission or ownership with the required exception type.</summary>
    /// <param name="operation">The actual operation.</param>
    /// <returns>Whether an invalid-operation rejection occurred.</returns>
    private static bool Rejects(Action operation)
    {
        try
        {
            operation();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>Waits for a real owner-thread scenario to finish without abandoning it silently.</summary>
    /// <param name="worker">The scenario thread.</param>
    private static void RequireJoined(Thread worker)
    {
        if (worker.Join(TimeoutMilliseconds))
        {
            return;
        }

        throw new TimeoutException("The application-construction owner thread did not finish.");
    }

    /// <summary>Throws from an actual derived instance initializer before its Application base constructor executes.</summary>
    /// <param name="failure">The exact independently supplied constructor failure.</param>
    private sealed class BeforeBaseFailingApplication(Exception failure) : System.Windows.Application
    {
        /// <summary>Gets whether construction reached its initializer, which instead throws the genuine failure.</summary>
        public bool Completed { get; } = FailBeforeBase(failure);

        /// <summary>Throws the original failure during derived field initialization.</summary>
        /// <param name="failure">The exact constructor error.</param>
        /// <returns>No result because the genuine initializer throws.</returns>
        private static bool FailBeforeBase(Exception failure) => throw failure;
    }

    /// <summary>Observes Current in an actual derived constructor.</summary>
    private sealed class ObservingApplication : System.Windows.Application
    {
        /// <summary>Initializes a new instance of the <see cref="ObservingApplication"/> class.</summary>
        public ObservingApplication()
        {
            SawUnavailableCurrent = Rejects(static () => _ = Current);
            Completed = true;
        }

        /// <summary>Gets whether the constructor observed Current as unavailable.</summary>
        public bool SawUnavailableCurrent { get; }

        /// <summary>Gets whether the derived constructor reached its last statement.</summary>
        public bool Completed { get; }
    }

    /// <summary>Opens genuine windows in its derived constructor and then fails.</summary>
    private sealed class ThrowingApplication : System.Windows.Application
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingApplication"/> class.</summary>
        /// <param name="constructorError">The first genuine factory error.</param>
        /// <param name="closingError">The failure of a Closing handler, which dispatcher shutdown must not raise.</param>
        public ThrowingApplication(Exception constructorError, Exception closingError)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            var first = new Window();
            first.Closing += (_, _) => throw closingError;
            first.Show();
            new Window().Show();
            throw constructorError;
        }
    }

    /// <summary>Allocates real unmanaged resources behind the injected window host boundary.</summary>
    /// <param name="disposalError">An optional failure after actual memory release.</param>
    private sealed class AllocationFactory(Exception? disposalError) : IPresentationHostFactory
    {
        /// <summary>The actual window targets retained through deterministic owner cleanup.</summary>
        private readonly List<Window> _windows = [];

        /// <summary>The actual created host count.</summary>
        private int _created;

        /// <summary>The deterministic host-disposal count recorded after actual memory release.</summary>
        private int _released;

        /// <summary>The actual allocation release count, including SafeHandle fallback finalization.</summary>
        private int _nativeReleased;

        /// <summary>Gets the actual created host count.</summary>
        internal int Created => Volatile.Read(ref _created);

        /// <summary>Gets deterministic host disposals, independently of SafeHandle fallback release.</summary>
        internal int Released => Volatile.Read(ref _released);

        /// <summary>Gets actual memory releases performed by the SafeHandle.</summary>
        internal int NativeReleased => Volatile.Read(ref _nativeReleased);

        /// <summary>Gets the still-owned unmanaged byte count.</summary>
        internal int LiveBytes => checked((Created - NativeReleased) * HostBytes);

        /// <summary>Gets whether every genuinely hosted window has completed closure.</summary>
        internal bool AllWindowsClosed => _windows.TrueForAll(static window => !window.IsVisible);

        /// <inheritdoc/>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            var host = new AllocationHost(this, disposalError);
            _windows.Add(window);
            _ = Interlocked.Increment(ref _created);
            return host;
        }

        /// <summary>Records deterministic host disposal only after its SafeHandle has released the actual allocation.</summary>
        internal void RecordRelease() => _ = Interlocked.Increment(ref _released);

        /// <summary>Records real memory release whether it was deterministic or performed by SafeHandle fallback.</summary>
        internal void RecordNativeRelease() => _ = Interlocked.Increment(ref _nativeReleased);
    }

    /// <summary>Owns a real unmanaged allocation independently of application publication.</summary>
    private sealed class AllocationHost : IWindowHost
    {
        /// <summary>The allocation counter owner.</summary>
        private readonly AllocationFactory _factory;

        /// <summary>The optional post-release fixture failure.</summary>
        private readonly Exception? _disposalError;

        /// <summary>The owned SafeHandle protecting the actual host allocation even when deterministic disposal is omitted.</summary>
        private readonly HostAllocation _allocation;

        /// <summary>Whether the deterministic host-disposal path has already run.</summary>
        private int _disposed;

        /// <summary>Initializes a new instance of the <see cref="AllocationHost"/> class.</summary>
        /// <param name="factory">The actual host counter.</param>
        /// <param name="disposalError">The optional failure after freeing resources.</param>
        internal AllocationHost(AllocationFactory factory, Exception? disposalError)
        {
            _factory = factory;
            _disposalError = disposalError;
            _allocation = new(factory);
        }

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
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "StyleSharp",
            "SST1485",
            Justification = "This fault-injection host deliberately throws the supplied later cleanup error only after actual SafeHandle release and deterministic disposal recording. " +
                "The genuine constructor error must remain first while every later owned host is still released.")]
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _allocation.Dispose();
            _factory.RecordRelease();
            IsOpen = false;
            if (_disposalError is null)
            {
                return;
            }

            throw _disposalError;
        }
    }

    /// <summary>Owns exactly one real host allocation with deterministic and finalizer-fallback release.</summary>
    private sealed class HostAllocation : SafeHandle
    {
        /// <summary>The observer of actual memory release; no caller callback is invoked during release.</summary>
        private readonly AllocationFactory _factory;

        /// <summary>Initializes a new instance of the <see cref="HostAllocation"/> class.</summary>
        /// <param name="factory">The actual allocation/release counter owner.</param>
        internal HostAllocation(AllocationFactory factory)
            : base(0, true)
        {
            _factory = factory;
            SetHandle(Marshal.AllocHGlobal(HostBytes));
        }

        /// <inheritdoc/>
        public override bool IsInvalid => handle == 0;

        /// <inheritdoc/>
        protected override bool ReleaseHandle()
        {
            Marshal.FreeHGlobal(handle);
            _factory.RecordNativeRelease();
            return true;
        }
    }
}
