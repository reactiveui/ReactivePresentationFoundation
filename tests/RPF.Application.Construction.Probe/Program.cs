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

    /// <summary>The independent real owner threads competing for first construction.</summary>
    private const int ConstructorOwners = 2;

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
                "simultaneous-first-constructors" => SimultaneousConstruction(),
                "nested-before-base" => NestedBeforeBase(),
                "direct-constructor-show-throw" => DirectConstructorFailure(),
                "foreign-token-access" => ForeignTokenAccess(),
                "null-factory-result" => NullFactoryResult(),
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

    /// <summary>Observes the actual Current object during derived construction and factory ownership.</summary>
    /// <returns>The public-construction observations.</returns>
    private static Dictionary<string, bool> CurrentDuringConstruction()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var absentBeforeConstruction = System.Windows.Application.Current is null;
        var ownedInsideFactory = false;
        var application = construction.Create(() =>
        {
            var completed = new ObservingApplication();
            ownedInsideFactory = ReferenceEquals(construction.Application, completed) && ReferenceEquals(System.Windows.Application.Current, completed);
            return completed;
        });
        PresentationRuntime.ActivateApplication(application);
        var result = new Dictionary<string, bool>
        {
            ["currentNullBeforeAnyConstruction"] = absentBeforeConstruction,
            ["currentIsActualInstanceInsideGenuineDerivedConstructor"] = ((ObservingApplication)application).SawOwnCurrent,
            ["derivedConstructorCompleted"] = ((ObservingApplication)application).Completed,
            ["actualBaseConstructedObjectOwnedBeforeFactoryReturn"] = ownedInsideFactory,
            ["completedFactoryResultCaptured"] = ReferenceEquals(construction.Application, application),
            ["factoryInvocationCannotRepeat"] = Rejects(() => _ = construction.Create(() => application)),
            ["idempotentActivationPreserved"] = ReferenceEquals(System.Windows.Application.Current, application),
        };
        application.Shutdown();
        return result;
    }

    /// <summary>Cleans the exact base-constructed singleton and its shown hosts despite derived and later cleanup failures.</summary>
    /// <returns>The actual construction, allocation and cleanup observations.</returns>
    private static Dictionary<string, bool> ConstructorFailure()
    {
        var constructorError = new InvalidOperationException("genuine derived constructor failure");
        var closingError = new InvalidOperationException("later closing failure");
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
        var constructorHostsReleased = factory.Released == ConstructorHosts && factory.LiveBytes == 0;
        Exception? dispatcherCleanupError = null;
        try
        {
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        }
        catch (InvalidOperationException error)
        {
            dispatcherCleanupError = error;
        }

        return new()
        {
            ["originalConstructorExceptionPreserved"] = ReferenceEquals(caught, constructorError),
            ["failedDerivedConstructorOwnedByItsSuccessfulBaseConstruction"] = owned is not null && ReferenceEquals(construction.Application, owned),
            ["failedDerivedConstructorPublishedItsActualCurrent"] = ReferenceEquals(System.Windows.Application.Current, owned),
            ["constructorHostsReleasedBeforeFactoryFailureReturns"] = constructorHostsReleased,
            ["allConstructorWindowsClosedByOwnerDispatcher"] = factory.AllWindowsClosed,
            ["actualHostsAllocated"] = factory.Created == ConstructorHosts,
            ["everyUnmanagedHostAllocationReleased"] = factory.Released == ConstructorHosts && factory.LiveBytes == 0,
            ["dispatcherCleanupDoesNotRepeatClosedWindowFailure"] = dispatcherCleanupError is null,
            ["firstFactoryCleanupFailureRetainedSeparately"] = ReferenceEquals(construction.CleanupFailure, closingError),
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

    /// <summary>A factory failure before return cleans only the instance whose base constructor ran in its scope.</summary>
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
            ["actualConstructedApplicationOwnedBeforeReturn"] = ReferenceEquals(construction.Application, application),
            ["explicitlyActivatedCurrentPreserved"] = application is not null && ReferenceEquals(System.Windows.Application.Current, application),
            ["unreturnedOwnedApplicationHostClosedByToken"] = factory.Released == 1 && factory.LiveBytes == 0,
            ["unownedAttemptRetainedNoCleanupFailure"] = construction.CleanupFailure is null,
            [CallerDispatcherStillLive] = !Dispatcher.CurrentDispatcher.HasShutdownStarted,
        };
        application?.Shutdown();
        result["factoryOwnerCleanupReleasedHost"] = factory.Released == 1 && factory.LiveBytes == 0;
        return result;
    }

    /// <summary>Races actual first constructors on independent dispatchers and admits exactly one base-constructor CAS winner.</summary>
    /// <returns>The real singleton, reader and owner observations.</returns>
    private static Dictionary<string, bool> SimultaneousConstruction()
    {
        using var state = new ConstructionRaceState();
        var threads = new Thread[ConstructorOwners];
        for (var index = 0; index < threads.Length; index++)
        {
            var slot = index;
            threads[slot] = new(() => RunConstructorRaceOwner(state, slot)) { IsBackground = true };
            threads[slot].Start();
        }

        if (!state.Ready.Wait(TimeoutMilliseconds))
        {
            throw new TimeoutException("Both actual constructor owners did not become ready.");
        }

        state.Start.Set();
        var completed = state.Observed.Wait(TimeoutMilliseconds);
        var current = System.Windows.Application.Current;
        var foreignShutdownRejected = current is not null && Rejects(current.Shutdown);
        state.Cleanup.Set();
        foreach (var thread in threads)
        {
            RequireJoined(thread);
        }

        return new()
        {
            ["bothRealOwnersReachedObservation"] = completed && state.Errors[0] is null && state.Errors[1] is null,
            ["exactlyOneConstructorSucceeded"] = (state.Applications[0] is null) != (state.Applications[1] is null),
            ["exactlyOneConstructorRejected"] = state.Rejections[0] != state.Rejections[1],
            ["winningDerivedBodyObservedOwnCurrent"] = state.OwnerChecks[0] != state.OwnerChecks[1],
            ["thirdThreadReadActualSingleton"] = current is not null && (ReferenceEquals(current, state.Applications[0]) || ReferenceEquals(current, state.Applications[1])),
            ["foreignShutdownRejected"] = foreignShutdownRejected,
            ["shutdownDoesNotPermitAnotherSingleton"] = Rejects(static () => _ = new System.Windows.Application()),
        };
    }

    /// <summary>Executes one actual constructor on its own dispatcher and waits for explicit owner cleanup.</summary>
    /// <param name="state">The real cross-owner handoff state.</param>
    /// <param name="slot">This owner's exclusive observation slot.</param>
    private static void RunConstructorRaceOwner(ConstructionRaceState state, int slot)
    {
        _ = state.Ready.Signal();
        try
        {
            if (!state.Start.Wait(TimeoutMilliseconds))
            {
                throw new TimeoutException("The constructor race did not start.");
            }

            try
            {
                state.Applications[slot] = new ObservingApplication();
                state.OwnerChecks[slot] = ((ObservingApplication)state.Applications[slot]!).SawOwnCurrent;
            }
            catch (InvalidOperationException)
            {
                state.Rejections[slot] = true;
            }
        }
        catch (Exception error)
        {
            state.Errors[slot] = error;
        }
        finally
        {
            _ = state.Observed.Signal();
        }

        if (!state.Cleanup.Wait(TimeoutMilliseconds))
        {
            state.Errors[slot] = new TimeoutException("The constructor race owner did not receive cleanup.");
            return;
        }

        state.Applications[slot]?.Shutdown();
        Dispatcher.CurrentDispatcher.InvokeShutdown();
    }

    /// <summary>Rejects nested factory admission even before the outer factory reaches any base constructor.</summary>
    /// <returns>The genuine reentry and result-identity observations.</returns>
    private static Dictionary<string, bool> NestedBeforeBase()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var nestedRejected = false;
        var application = construction.Create(() =>
        {
            nestedRejected = Rejects(static () => _ = PresentationRuntime.BeginApplicationConstruction());
            return new ObservingApplication();
        });
        var result = new Dictionary<string, bool>
        {
            ["nestedAdmissionRejectedBeforeBaseConstruction"] = nestedRejected,
            ["outerFactoryRetainedItsExactInstance"] = ReferenceEquals(construction.Application, application),
            ["outerDerivedConstructorObservedOwnCurrent"] = ((ObservingApplication)application).SawOwnCurrent,
        };
        application.Shutdown();
        return result;
    }

    /// <summary>Documents the CLR boundary: direct derived-body failure leaves Current for explicit owner cleanup.</summary>
    /// <returns>The actual failure, singleton recovery and host-release observations.</returns>
    private static Dictionary<string, bool> DirectConstructorFailure()
    {
        var original = new InvalidOperationException("direct derived constructor failure");
        var closingError = new InvalidOperationException("direct owner cleanup failure");
        var factory = new AllocationFactory(null);
        PresentationRuntime.HostFactory = factory;
        Exception? observed = null;
        try
        {
            _ = new ThrowingApplication(original, closingError);
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        var published = System.Windows.Application.Current;
        var liveBeforeCleanup = factory.LiveBytes == ConstructorHosts * HostBytes;
        Exception? cleanupError = null;
        try
        {
            published.Shutdown();
        }
        catch (InvalidOperationException error)
        {
            cleanupError = error;
        }

        return new()
        {
            ["originalDirectConstructorExceptionPreserved"] = ReferenceEquals(observed, original),
            ["successfulBaseConstructionRemainsRecoverableThroughCurrent"] = published is ThrowingApplication,
            ["directConstructionCannotCatchItsLaterDerivedFailure"] = liveBeforeCleanup,
            ["explicitOwnerCleanupReleasedEveryActualHost"] = factory.Released == ConstructorHosts && factory.LiveBytes == 0 && factory.AllWindowsClosed,
            ["explicitOwnerCleanupPreservedFirstClosingFailure"] = ReferenceEquals(cleanupError, closingError),
            ["failedDirectConstructionStillReservesSingleton"] = Rejects(static () => _ = new System.Windows.Application()),
        };
    }

    /// <summary>Rejects foreign scope access before invoking its factory, preserving the original owner's unused attempt.</summary>
    /// <returns>The real dispatcher-access and owner-construction observations.</returns>
    private static Dictionary<string, bool> ForeignTokenAccess()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var invoked = false;
        var createRejected = false;
        var getterRejected = false;
        var foreign = new Thread(() =>
        {
            createRejected = Rejects(() => _ = construction.Create(() =>
            {
                invoked = true;
                return new System.Windows.Application();
            }));
            getterRejected = Rejects(() => _ = construction.Application);
        }) { IsBackground = true };
        foreign.Start();
        RequireJoined(foreign);
        var stillEmpty = System.Windows.Application.Current is null;
        var application = construction.Create(static () => new ObservingApplication());
        var result = new Dictionary<string, bool>
        {
            ["foreignFactoryAccessRejectedBeforeInvocation"] = createRejected && !invoked,
            ["foreignOwnedInstanceAccessRejected"] = getterRejected,
            ["foreignAccessDidNotPublishAnApplication"] = stillEmpty,
            ["originalOwnerStillConstructedItsActualInstance"] = ReferenceEquals(construction.Application, application) && ((ObservingApplication)application).SawOwnCurrent,
        };
        application.Shutdown();
        return result;
    }

    /// <summary>Rejects an absent result without claiming a later genuine caller or reusing the failed attempt.</summary>
    /// <returns>The actual null-result and nonadoption observations.</returns>
    private static Dictionary<string, bool> NullFactoryResult()
    {
        var construction = PresentationRuntime.BeginApplicationConstruction();
        var rejected = Rejects(() => _ = construction.Create(static () => null!));
        var absentAfterFailure = System.Windows.Application.Current is null;
        var caller = new System.Windows.Application();
        var result = new Dictionary<string, bool>
        {
            ["nullFactoryResultRejected"] = rejected,
            ["nullResultDidNotPublishAnApplication"] = absentAfterFailure,
            ["nullResultAttemptCannotRepeat"] = Rejects(() => _ = construction.Create(() => caller)),
            ["nullResultAttemptDidNotAdoptLaterCaller"] = construction.Application is null && construction.CleanupFailure is null,
            ["laterCallerRemainsCurrent"] = ReferenceEquals(System.Windows.Application.Current, caller),
        };
        caller.Shutdown();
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

    /// <summary>Owns bounded synchronization and independent observations for two real constructor owners.</summary>
    private sealed class ConstructionRaceState : IDisposable
    {
        /// <summary>Gets both owners' ready handoff.</summary>
        internal CountdownEvent Ready { get; } = new(ConstructorOwners);

        /// <summary>Gets the actual shared constructor start gate.</summary>
        internal ManualResetEventSlim Start { get; } = new(false);

        /// <summary>Gets both owners' completed observations.</summary>
        internal CountdownEvent Observed { get; } = new(ConstructorOwners);

        /// <summary>Gets the explicit owner cleanup request.</summary>
        internal ManualResetEventSlim Cleanup { get; } = new(false);

        /// <summary>Gets each actual constructed singleton candidate.</summary>
        internal System.Windows.Application?[] Applications { get; } = new System.Windows.Application?[ConstructorOwners];

        /// <summary>Gets each genuine constructor rejection.</summary>
        internal bool[] Rejections { get; } = new bool[ConstructorOwners];

        /// <summary>Gets each actual derived-body Current identity observation.</summary>
        internal bool[] OwnerChecks { get; } = new bool[ConstructorOwners];

        /// <summary>Gets unexpected real owner errors.</summary>
        internal Exception?[] Errors { get; } = new Exception?[ConstructorOwners];

        /// <inheritdoc/>
        public void Dispose()
        {
            Ready.Dispose();
            Start.Dispose();
            Observed.Dispose();
            Cleanup.Dispose();
        }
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
            SawOwnCurrent = ReferenceEquals(Current, this);
            Completed = true;
        }

        /// <summary>Gets whether the constructor observed its actual base-published singleton.</summary>
        public bool SawOwnCurrent { get; }

        /// <summary>Gets whether the derived constructor reached its last statement.</summary>
        public bool Completed { get; }
    }

    /// <summary>Opens genuine windows in its derived constructor and then fails.</summary>
    private sealed class ThrowingApplication : System.Windows.Application
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingApplication"/> class.</summary>
        /// <param name="constructorError">The first genuine factory error.</param>
        /// <param name="closingError">The independent later cleanup failure.</param>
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
