// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Exercises cached compatibility switches and physical shutdown callback threads.</summary>
[NotInParallel]
public sealed class WeakEventManagerSwitchTests
{
    /// <summary>The deadline for a real owner or foreign test thread.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The canonical prefix for WindowsBase compatibility switches.</summary>
    private const string SwitchPrefix = "Switch.MS.Internal.";

    /// <summary>The switch that skips a foreign shutdown callback's dispatcher invocation.</summary>
    private const string ShutdownSwitch = "DoNotInvokeInWeakEventTableShutdownListener";

    /// <summary>The canonical base polling interval.</summary>
    private const int BasePollingMilliseconds = 400;

    /// <summary>An interval long enough for queued activation observations.</summary>
    private const int DeferredPollingMilliseconds = 60_000;

    /// <summary>The final canonical backoff interval after overshoot.</summary>
    private const int OvershootMilliseconds = 5200;

    /// <summary>The distinct current promoted timer interval.</summary>
    private const int PromotedPollingMilliseconds = 1200;

    /// <summary>The promoted interval after one base increment.</summary>
    private const int PromotedBackoffMilliseconds = 1600;

    /// <summary>The number of clean passes required to exceed the nominal maximum.</summary>
    private const int BackoffPassesToOvershoot = 12;

    /// <summary>The number of coalesced first-batch requests.</summary>
    private const int FirstBatchRequestCount = 3;

    /// <summary>The number of passes across forced cleanup and the following batch.</summary>
    private const int TwoCleanupPasses = 2;

    /// <summary>The canonical managed debugger command used by predicate cases.</summary>
    private const string DialogOverrideDebuggerCommand = "managed-debugger";

    /// <summary>The enabled JIT debugger launch setting.</summary>
    private const int DialogOverrideLaunchSetting = 2;

    /// <summary>A combined launch setting that includes the debugger launch bit.</summary>
    private const int DialogOverrideCombinedLaunchSetting = 3;

    /// <summary>A larger launch setting that includes the debugger launch bit.</summary>
    private const int DialogOverrideLargerLaunchSetting = 6;

    /// <summary>A signed launch setting whose bit pattern includes the debugger launch bit.</summary>
    private const int DialogOverrideNegativeLaunchSetting = -1;

    /// <summary>A launch setting without the debugger launch bit.</summary>
    private const int DialogOverrideDisabledLaunchSetting = 0;

    /// <summary>A different launch setting without the debugger launch bit.</summary>
    private const int DialogOverrideOtherLaunchSetting = 1;

    /// <summary>A further launch setting without the debugger launch bit.</summary>
    private const int DialogOverrideUnrelatedLaunchSetting = 4;

    /// <summary>The names of the independently cached compatibility switches.</summary>
    private static readonly string[] SwitchNames = ["EnableCleanupSchedulingImprovements", "EnableWeakEventMemoryImprovements", ShutdownSwitch];

    /// <summary>Checks the switch helper and its getters stay inside the assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CompatibilitySwitchesRemainInternal()
    {
        var helper = GetSwitchHelper();
        await Assert.That(helper.IsNestedAssembly).IsTrue();
        await Assert.That(helper.GetProperties(BindingFlags.Static | BindingFlags.Public).Length).IsEqualTo(0);
        foreach (var name in SwitchNames)
        {
            var getter = helper.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic)!.GetMethod!;
            await Assert.That(getter.IsAssembly).IsTrue();
            await Assert.That(getter.ReturnType).IsEqualTo(typeof(bool));
        }
    }

    /// <summary>Checks exact AppContext names populate each previously unread cache.</summary>
    /// <param name="enabled">The configured value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FirstReadCachesTheConfiguredValue(bool enabled)
    {
        using var state = new SwitchState();
        foreach (var name in SwitchNames)
        {
            SetSwitch(name, enabled);
            await Assert.That(ReadSwitch(name)).IsEqualTo(enabled);
            await Assert.That(ReadCache(name)).IsEqualTo(enabled ? 1 : -1);
        }
    }

    /// <summary>Checks later AppContext changes do not replace either cached value.</summary>
    /// <param name="initialValue">The value retained by the first getter invocation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AppContextChangesPreserveTheFirstRead(bool initialValue)
    {
        using var state = new SwitchState();
        foreach (var name in SwitchNames)
        {
            SetSwitch(name, initialValue);
            await Assert.That(ReadSwitch(name)).IsEqualTo(initialValue);
            ReflectionFallbackCacheIsolation.SetSwitch(SwitchPrefix + name, !initialValue);
            await Assert.That(ReadSwitch(name)).IsEqualTo(initialValue);
            await Assert.That(ReadCache(name)).IsEqualTo(initialValue ? 1 : -1);
        }
    }

    /// <summary>Checks foreign shutdown uses the selected physical callback thread and owner table lifetime.</summary>
    /// <param name="doNotInvoke">Whether foreign shutdown must skip invoking the owner dispatcher.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignShutdownRespectsTheOwnerInvocationSwitch(bool doNotInvoke)
    {
        using var state = new SwitchState();
        SetSwitch(ShutdownSwitch, doNotInvoke);
        var result = await ObserveForeignShutdown();
        await Assert.That(result.ForeignThreadId == result.OwnerThreadId).IsFalse();
        await Assert.That(result.StopThreadId).IsEqualTo(doNotInvoke ? result.ForeignThreadId : result.OwnerThreadId);
        await Assert.That(result.DetachCount).IsEqualTo(1);
        await Assert.That(result.Subscribers).IsEqualTo(0);
        await Assert.That(result.OwnerTableRetained).IsEqualTo(doNotInvoke);
        await Assert.That(result.OwnerTableCleared).IsEqualTo(!doNotInvoke);
        await Assert.That(result.FinalOwnerTableCleared).IsTrue();
    }

    /// <summary>Checks the first request starts one timer pair and subsequent requests coalesce.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CleanupRequestsCoalesceIntoTheFirstTimerPair()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var calls = 0;
            var helper = new CleanupProbe(dispatcher, _ =>
            {
                calls++;
                return false;
            });
            helper.Schedule();
            var first = helper.Timer;
            helper.Schedule();
            helper.Schedule();
            var pending = helper.Requests;
            var running = helper.Timer.IsEnabled && helper.StarvationTimer.IsEnabled;
            var waiting = helper.WaitingForGc;
            var sameTimer = ReferenceEquals(first, helper.Timer);
            _ = helper.Cleanup();
            return (pending, running, waiting, sameTimer, calls, helper.Requests, PollingEnabled: helper.Timer.IsEnabled, StarvationEnabled: helper.StarvationTimer.IsEnabled);
        });
        await Assert.That(result.pending).IsEqualTo(FirstBatchRequestCount);
        await Assert.That(result.running).IsTrue();
        await Assert.That(result.waiting).IsTrue();
        await Assert.That(result.sameTimer).IsTrue();
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.Requests).IsEqualTo(0);
        await Assert.That(result.PollingEnabled).IsFalse();
        await Assert.That(result.StarvationEnabled).IsFalse();
    }

    /// <summary>Runs a real foreign request through activation and timer callbacks on the owner dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignCleanupRequestRunsItsTimersAndCallbackOnTheOwner()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var callbackThread = 0;
            var calls = 0;
            var helper = new CleanupProbe(
                dispatcher,
                _ =>
                {
                    callbackThread = Environment.CurrentManagedThreadId;
                    calls++;
                    return false;
                },
                0,
                0);
            var ownerThread = Environment.CurrentManagedThreadId;
            var foreignThread = RunForeign(helper.Schedule);
            var deferred = !helper.Timer.IsEnabled;
            PumpCleanupDispatcher(dispatcher);
            return (ownerThread, foreignThread, callbackThread, calls, deferred, helper.Requests);
        });
        await Assert.That(result.foreignThread == result.ownerThread).IsFalse();
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.callbackThread).IsEqualTo(result.ownerThread);
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.Requests).IsEqualTo(0);
    }

    /// <summary>Requires an actual detector finalization before an ordinary tick can clean up.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CleanupTickWaitsForARealGarbageCollection()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var calls = 0;
            var helper = new CleanupProbe(dispatcher, _ =>
            {
                calls++;
                return true;
            });
            helper.Schedule();
            helper.Tick();
            var beforeCollection = calls;
            CollectCleanupDetector();
            var waiting = helper.WaitingForGc;
            helper.Tick();
            return (beforeCollection, waiting, calls, helper.Requests);
        });
        await Assert.That(result.beforeCollection).IsEqualTo(0);
        await Assert.That(result.waiting).IsFalse();
        await Assert.That(result.calls).IsEqualTo(1);
        await Assert.That(result.Requests).IsEqualTo(0);
    }

    /// <summary>Preserves the canonical 400ms backoff, including its final overshoot beyond 5000ms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CleanupBackoffOvershootsOnceAndDirtRestoresTheBaseInterval()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var dirt = false;
            var helper = new CleanupProbe(dispatcher, _ => dirt);
            for (var index = 0; index < BackoffPassesToOvershoot; index++)
            {
                helper.Schedule();
                _ = helper.Cleanup();
            }

            var overshoot = helper.DefaultTimer.Interval;
            helper.Schedule();
            _ = helper.Cleanup();
            var capped = helper.DefaultTimer.Interval;
            dirt = true;
            helper.Schedule();
            var foundDirt = helper.Cleanup();
            return (overshoot, capped, foundDirt, helper.DefaultTimer.Interval);
        });
        await Assert.That(result.overshoot).IsEqualTo(TimeSpan.FromMilliseconds(OvershootMilliseconds));
        await Assert.That(result.capped).IsEqualTo(TimeSpan.FromMilliseconds(OvershootMilliseconds));
        await Assert.That(result.foundDirt).IsTrue();
        await Assert.That(result.Interval).IsEqualTo(TimeSpan.FromMilliseconds(BasePollingMilliseconds));
    }

    /// <summary>Promotes through every numeric priority and stops starvation on the tick after Render.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StarvationPromotesThroughAllPrioritiesAndReleasesTheGcGate()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var calls = 0;
            var helper = new CleanupProbe(dispatcher, _ =>
            {
                calls++;
                return false;
            });
            helper.Schedule();
            var priorities = new int[5];
            priorities[0] = (int)helper.Priority;
            for (var index = 1; index < priorities.Length; index++)
            {
                var previous = helper.Timer;
                helper.Starve();
                priorities[index] = previous.IsEnabled ? -1 : (int)helper.Priority;
            }

            var runningAtRender = helper.StarvationTimer.IsEnabled;
            helper.Starve();
            var stoppedAfterRender = !helper.StarvationTimer.IsEnabled;
            var gateReleased = !helper.WaitingForGc;
            helper.Tick();
            return (priorities, runningAtRender, stoppedAfterRender, gateReleased, calls);
        });
        for (var index = 0; index < result.priorities.Length; index++)
        {
            await Assert.That(result.priorities[index]).IsEqualTo((int)DispatcherPriority.ContextIdle + index);
        }

        await Assert.That(result.runningAtRender).IsTrue();
        await Assert.That(result.stoppedAfterRender).IsTrue();
        await Assert.That(result.gateReleased).IsTrue();
        await Assert.That(result.calls).IsEqualTo(1);
    }

    /// <summary>Copies the current promoted timer's interval back to the default timer after a clean pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PromotedTimerIntervalControlsBackoffAndNextBatchResetsPriority()
    {
        var result = await OnCleanupOwner(static dispatcher =>
        {
            var helper = new CleanupProbe(dispatcher, static _ => false);
            helper.Schedule();
            helper.Starve();
            helper.Timer.Interval = TimeSpan.FromMilliseconds(PromotedPollingMilliseconds);
            _ = helper.Cleanup();
            var copiedInterval = helper.DefaultTimer.Interval;
            helper.Schedule();
            var nextPriority = helper.Priority;
            var defaultRestored = ReferenceEquals(helper.Timer, helper.DefaultTimer);
            _ = helper.Cleanup();
            return (copiedInterval, nextPriority, defaultRestored);
        });
        await Assert.That(result.copiedInterval).IsEqualTo(TimeSpan.FromMilliseconds(PromotedBackoffMilliseconds));
        await Assert.That(result.nextPriority).IsEqualTo(DispatcherPriority.ContextIdle);
        await Assert.That(result.defaultRestored).IsTrue();
    }

    /// <summary>Rejects a queued activation from a batch superseded by forced cleanup and a new request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaleForeignActivationCannotRestartANewerPromotedBatch()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var forced = new List<bool>();
            var helper = new CleanupProbe(
                dispatcher,
                force =>
                {
                    forced.Add(force);
                    return false;
                },
                DeferredPollingMilliseconds,
                DeferredPollingMilliseconds);
            _ = RunForeign(helper.Schedule);
            _ = helper.Cleanup(true);
            helper.Schedule();
            helper.Starve();
            var promoted = helper.Timer;
            PumpCleanupDispatcher(dispatcher);
            var preserved = ReferenceEquals(promoted, helper.Timer);
            var priority = helper.Priority;
            var waiting = helper.WaitingForGc;
            var requests = helper.Requests;
            helper.Tick();
            return (preserved, priority, waiting, requests, forced);
        });
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.priority).IsEqualTo(DispatcherPriority.Background);
        await Assert.That(result.waiting).IsFalse();
        await Assert.That(result.requests).IsEqualTo(1);
        await Assert.That(result.forced.Count).IsEqualTo(TwoCleanupPasses);
        await Assert.That(result.forced[0]).IsTrue();
        await Assert.That(result.forced[1]).IsFalse();
    }

    /// <summary>Allows cleanup callbacks to schedule the next batch after the request counter has reset.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CleanupCallbackCanReenterSchedulingWithoutLosingTheNewBatch()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            CleanupProbe? helper = null;
            var calls = 0;
            helper = new(dispatcher, _ =>
            {
                calls++;
                if (calls != 1)
                {
                    return false;
                }

                helper!.Schedule();
                return false;
            });
            helper.Schedule();
            _ = helper.Cleanup(true);
            var requests = helper.Requests;
            var running = helper.Timer.IsEnabled && helper.StarvationTimer.IsEnabled;
            helper.Starve();
            helper.Tick();
            return (requests, running, calls, helper.Requests);
        });
        await Assert.That(result.requests).IsEqualTo(1);
        await Assert.That(result.running).IsTrue();
        await Assert.That(result.calls).IsEqualTo(TwoCleanupPasses);
        await Assert.That(result.Requests).IsEqualTo(0);
    }

    /// <summary>Does not activate timer work queued just before its dispatcher shuts down.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DispatcherShutdownCancelsPendingCleanupActivation()
    {
        var result = await OnCleanupOwner(dispatcher =>
        {
            var calls = 0;
            var helper = new CleanupProbe(dispatcher, _ =>
            {
                calls++;
                return false;
            });
            _ = RunForeign(helper.Schedule);
            dispatcher.InvokeShutdown();
            _ = RunForeign(helper.Schedule);
            return (calls, PollingEnabled: helper.Timer.IsEnabled, StarvationEnabled: helper.StarvationTimer.IsEnabled, dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.calls).IsEqualTo(0);
        await Assert.That(result.PollingEnabled).IsFalse();
        await Assert.That(result.StarvationEnabled).IsFalse();
        await Assert.That(result.HasShutdownFinished).IsTrue();
    }

    /// <summary>Disables scheduled passes while retaining forced cleanup and later reenabled scheduling.</summary>
    /// <param name="improved">Whether to select GC-aware cleanup scheduling.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DisabledAutomaticCleanupStillAllowsForcedCleanup(bool improved)
    {
        using var state = new SwitchState();
        SetSwitch("EnableCleanupSchedulingImprovements", improved);
        var result = await OnCleanupOwner(dispatcher =>
        {
            var manager = new CleanupManager();
            var source = new Source();
            var listener = new Listener();
            var table = typeof(WeakEventManager).GetField("_table", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager)!;
            var enabled = table.GetType().GetProperty("IsCleanupEnabled", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var helper = table.GetType().GetField("_cleanupHelper", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(table)!;
            enabled.SetValue(table, false);
            manager.Add(source, listener);
            RunTableCleanup(dispatcher, helper, improved);
            var disabledCalls = manager.Calls;
            var foundDirt = (bool)table.GetType().GetMethod("Cleanup", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!;
            var forcedCalls = manager.Calls;
            enabled.SetValue(table, true);
            manager.RequestCleanup();
            RunTableCleanup(dispatcher, helper, improved);
            GC.KeepAlive(source);
            GC.KeepAlive(listener);
            return (disabledCalls, foundDirt, forcedCalls, manager.Calls);
        });
        await Assert.That(result.disabledCalls).IsEqualTo(0);
        await Assert.That(result.foundDirt).IsTrue();
        await Assert.That(result.forcedCalls).IsEqualTo(1);
        await Assert.That(result.Calls).IsEqualTo(TwoCleanupPasses);
    }

    /// <summary>Checks the registry predicate accepts only boxed integers with the launch bit and a debugger command.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogOverridePredicateMatchesCanonicalRegistryValues()
    {
        var listType = typeof(WeakEventManager).GetNestedType("ListenerList", BindingFlags.NonPublic)!;
        var predicate = listType.GetMethod("MatchesDialogOverride", BindingFlags.Static | BindingFlags.NonPublic)!;
        (object? Setting, object? Debugger, bool Expected)[] cases =
        [
            (null, DialogOverrideDebuggerCommand, false),
            ("2", DialogOverrideDebuggerCommand, false),
            ((long)DialogOverrideLaunchSetting, DialogOverrideDebuggerCommand, false),
            ((short)DialogOverrideLaunchSetting, DialogOverrideDebuggerCommand, false),
            (true, DialogOverrideDebuggerCommand, false),
            (DialogOverrideDisabledLaunchSetting, DialogOverrideDebuggerCommand, false),
            (DialogOverrideOtherLaunchSetting, DialogOverrideDebuggerCommand, false),
            (DialogOverrideUnrelatedLaunchSetting, DialogOverrideDebuggerCommand, false),
            (DialogOverrideLaunchSetting, DialogOverrideDebuggerCommand, true),
            (DialogOverrideCombinedLaunchSetting, DialogOverrideDebuggerCommand, true),
            (DialogOverrideLargerLaunchSetting, DialogOverrideDebuggerCommand, true),
            (DialogOverrideNegativeLaunchSetting, DialogOverrideDebuggerCommand, true),
            (DialogOverrideLaunchSetting, string.Empty, false),
            (DialogOverrideLaunchSetting, null, false),
            (DialogOverrideLaunchSetting, typeof(string), false),
            (DialogOverrideLaunchSetting, " ", true),
        ];

        foreach (var testCase in cases)
        {
            var actual = (bool)predicate.Invoke(null, [testCase.Setting, testCase.Debugger])!;
            await Assert.That(actual).IsEqualTo(testCase.Expected);
        }
    }

    /// <summary>Checks the registry-backed override is disabled off Windows.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DialogOverrideIsDisabledOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var listType = typeof(WeakEventManager).GetNestedType("ListenerList", BindingFlags.NonPublic)!;
        var getter = listType.GetMethod("IsDialogOverrideEnabled", BindingFlags.Static | BindingFlags.NonPublic)!;
        await Assert.That((bool)getter.Invoke(null, null)!).IsFalse();
    }

    /// <summary>Runs the selected automatic callback without depending on a wall-clock timer delay.</summary>
    /// <param name="dispatcher">The owning dispatcher.</param>
    /// <param name="helper">The table's real helper.</param>
    /// <param name="improved">Whether the helper owns automatic cleanup.</param>
    private static void RunTableCleanup(Dispatcher dispatcher, object helper, bool improved)
    {
        if (improved)
        {
            _ = helper.GetType().GetMethod("OnStarvationTick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(helper, [null, EventArgs.Empty]);
            _ = helper.GetType().GetMethod("OnCleanupTick", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(helper, [null, EventArgs.Empty]);
        }
        else
        {
            PumpCleanupDispatcher(dispatcher);
        }
    }

    /// <summary>Runs a cleanup scenario on a fresh physical owner and always shuts its dispatcher down.</summary>
    /// <typeparam name="T">The scenario observations.</typeparam>
    /// <param name="observe">The synchronous owner-thread scenario.</param>
    /// <returns>The captured observations.</returns>
    private static async Task<T> OnCleanupOwner<T>(Func<Dispatcher, T> observe)
    {
        var finished = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            try
            {
                T result;
                try
                {
                    result = observe(dispatcher);
                }
                finally
                {
                    dispatcher.InvokeShutdown();
                }

                finished.SetResult(result);
            }
            catch (Exception error)
            {
                finished.SetException(error);
            }
        }) { IsBackground = true };
        owner.Start();
        try
        {
            return await finished.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            Join(owner);
        }
    }

    /// <summary>Executes a scheduling request on an actual foreign thread.</summary>
    /// <param name="action">The foreign operation.</param>
    /// <returns>The foreign physical thread identifier.</returns>
    private static int RunForeign(Action action)
    {
        Exception? failure = null;
        var threadId = 0;
        var foreign = new Thread(() =>
        {
            try
            {
                threadId = Environment.CurrentManagedThreadId;
                action();
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        foreign.Start();
        Join(foreign);
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return threadId;
    }

    /// <summary>Drains queued activations and due timers before a lowest-priority frame exit.</summary>
    /// <param name="dispatcher">The dispatcher owned by the calling test thread.</param>
    private static void PumpCleanupDispatcher(Dispatcher dispatcher)
    {
        var frame = new DispatcherFrame();
        _ = dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.SystemIdle);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Finalizes the real cleanup detector while retaining the live helper as a positive control.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "The cleanup gate regression requires collection and detector finalization while its helper remains alive.")]
    private static void CollectCleanupDetector()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }

    /// <summary>Gets the nonpublic compatibility helper without exposing additional production API.</summary>
    /// <returns>The nested helper type.</returns>
    private static Type GetSwitchHelper() => typeof(WeakEventManager).GetNestedType("CompatibilitySwitches", BindingFlags.NonPublic)!;

    /// <summary>Gets one mutable cache field for snapshot and restoration.</summary>
    /// <param name="name">The publicized compatibility switch suffix.</param>
    /// <returns>The corresponding private integer cache field.</returns>
    private static FieldInfo GetCacheField(string name) => GetSwitchHelper().GetField($"_{char.ToLowerInvariant(name[0])}{name[1..]}", BindingFlags.Static | BindingFlags.NonPublic)!;

    /// <summary>Reads one real internal switch getter.</summary>
    /// <param name="name">The compatibility switch suffix.</param>
    /// <returns>The getter's current result.</returns>
    private static bool ReadSwitch(string name) => (bool)GetSwitchHelper().GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;

    /// <summary>Reads the actual integer cache.</summary>
    /// <param name="name">The compatibility switch suffix.</param>
    /// <returns>The cache state.</returns>
    private static int ReadCache(string name) => (int)GetCacheField(name).GetValue(null)!;

    /// <summary>Configures a switch and makes its next getter read AppContext.</summary>
    /// <param name="name">The compatibility switch suffix.</param>
    /// <param name="enabled">The desired switch value.</param>
    private static void SetSwitch(string name, bool enabled)
    {
        ReflectionFallbackCacheIsolation.SetSwitch(SwitchPrefix + name, enabled);
        GetCacheField(name).SetValue(null, 0);
    }

    /// <summary>Runs a real owner loop and invokes its captured table's shutdown from another thread.</summary>
    /// <returns>The observed callback and thread-static lifetime.</returns>
    private static async Task<ShutdownResult> ObserveForeignShutdown()
    {
        var ready = new TaskCompletionSource<OwnerContext>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher? dispatcher = null;
        var owner = new Thread(() =>
        {
            try
            {
                var ownerDispatcher = Dispatcher.CurrentDispatcher;
                Volatile.Write(ref dispatcher, ownerDispatcher);
                var source = new Source();
                var listener = new Listener();
                var manager = new ProbeManager();
                manager.Add(source, listener);
                var table = typeof(WeakEventManager).GetField("_table", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(manager)!;
                var current = table.GetType().GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
                var context = new OwnerContext(ownerDispatcher, table, current, source, Environment.CurrentManagedThreadId);
                _ = ownerDispatcher.BeginInvoke(() => ready.SetResult(context), DispatcherPriority.Send);
                Dispatcher.Run();
                finished.SetResult(current.GetValue(null) is null);
                GC.KeepAlive(manager);
                GC.KeepAlive(listener);
            }
            catch (Exception error)
            {
                _ = ready.TrySetException(error);
                _ = finished.TrySetException(error);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        owner.Start();
        try
        {
            var context = await ready.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            var foreignThreadId = await InvokeForeignShutdown(context);

            var ownerTable = context.Dispatcher.Invoke(() => context.CurrentField.GetValue(null), DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromSeconds(TimeoutSeconds));
            context.Dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
            var finalOwnerTableCleared = await finished.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
            return new(
                context.ThreadId,
                foreignThreadId,
                context.Source.StopThreadId,
                context.Source.DetachCount,
                context.Source.Subscribers,
                ReferenceEquals(ownerTable, context.Table),
                ownerTable is null,
                finalOwnerTableCleared);
        }
        finally
        {
            Volatile.Read(ref dispatcher)?.BeginInvokeShutdown(DispatcherPriority.Send);
            Join(owner);
        }
    }

    /// <summary>Invokes the captured table shutdown on a separate physical thread.</summary>
    /// <param name="context">The captured owner table and its dispatcher.</param>
    /// <returns>The physical foreign thread identifier.</returns>
    private static async Task<int> InvokeForeignShutdown(OwnerContext context)
    {
        var foreignFinished = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var foreign = new Thread(() =>
        {
            try
            {
                _ = context.Table.GetType().GetMethod("OnShutdown", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(context.Table, null);
                foreignFinished.SetResult(Environment.CurrentManagedThreadId);
            }
            catch (Exception error)
            {
                foreignFinished.SetException(error);
            }
        }) { IsBackground = true };
        foreign.Start();
        try
        {
            return await foreignFinished.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
        }
        finally
        {
            Join(foreign);
        }
    }

    /// <summary>Bounds the lifetime of every physical test thread.</summary>
    /// <param name="thread">The thread to join.</param>
    private static void Join(Thread thread)
    {
        if (thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("The switch shutdown test thread did not finish.");
    }

    /// <summary>Reflects the private scheduler without adding production test API.</summary>
    private sealed class CleanupProbe
    {
        /// <summary>The real private helper instance.</summary>
        private readonly object _helper;

        /// <summary>Initializes a new instance of the <see cref="CleanupProbe"/> class.</summary>
        /// <param name="dispatcher">The timer owner.</param>
        /// <param name="callback">The cleanup result and observation callback.</param>
        /// <param name="pollingInterval">The polling interval in milliseconds.</param>
        /// <param name="promotionInterval">The promotion interval in milliseconds.</param>
        public CleanupProbe(Dispatcher dispatcher, Func<bool, bool> callback, int? pollingInterval = null, int? promotionInterval = null)
        {
            var type = typeof(WeakEventManager).GetNestedType("CleanupHelper", BindingFlags.NonPublic)!;
            object polling = pollingInterval.HasValue ? pollingInterval.Value : Type.Missing;
            object promotion = promotionInterval.HasValue ? promotionInterval.Value : Type.Missing;
            _helper = type.GetMethod("Create", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, [dispatcher, callback, polling, promotion, Type.Missing])!;
        }

        /// <summary>Gets the current polling timer.</summary>
        public DispatcherTimer Timer => Field<DispatcherTimer>("_cleanupTimer");

        /// <summary>Gets the original reusable timer.</summary>
        public DispatcherTimer DefaultTimer => Field<DispatcherTimer>("_defaultCleanupTimer");

        /// <summary>Gets the starvation timer.</summary>
        public DispatcherTimer StarvationTimer => Field<DispatcherTimer>("_starvationTimer");

        /// <summary>Gets the count of requests in the current batch.</summary>
        public int Requests => Field<int>("_cleanupRequests");

        /// <summary>Gets the current priority.</summary>
        public DispatcherPriority Priority => Field<DispatcherPriority>("_cleanupTimerPriority");

        /// <summary>Gets whether the collection gate is closed.</summary>
        public bool WaitingForGc => Field<bool>("_waitingForGC");

        /// <summary>Schedules through the real helper entry point.</summary>
        public void Schedule() => _ = Invoke("ScheduleCleanup", null);

        /// <summary>Runs one real cleanup pass.</summary>
        /// <param name="force">Whether to bypass the table's automatic-cleanup setting.</param>
        /// <returns>The callback's result.</returns>
        public bool Cleanup(bool force = false) => (bool)Invoke("DoCleanup", [force])!;

        /// <summary>Delivers a polling callback without sleeping.</summary>
        public void Tick() => _ = Invoke("OnCleanupTick", [Timer, EventArgs.Empty]);

        /// <summary>Delivers a starvation callback without sleeping.</summary>
        public void Starve() => _ = Invoke("OnStarvationTick", [StarvationTimer, EventArgs.Empty]);

        /// <summary>Reads a real helper field.</summary>
        /// <typeparam name="T">The field type.</typeparam>
        /// <param name="name">The private field name.</param>
        /// <returns>The stored value.</returns>
        private T Field<T>(string name) => (T)_helper.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(_helper)!;

        /// <summary>Invokes a real helper method.</summary>
        /// <param name="name">The private method name.</param>
        /// <param name="arguments">The method arguments.</param>
        /// <returns>The reflected result.</returns>
        private object? Invoke(string name, object?[]? arguments) => _helper.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(_helper, arguments);
    }

    /// <summary>Counts real table purge callbacks while keeping the table entry alive for repeated passes.</summary>
    private sealed class CleanupManager : WeakEventManager
    {
        /// <summary>Gets the number of partial purge callbacks.</summary>
        public int Calls { get; private set; }

        /// <summary>Registers a real table entry.</summary>
        /// <param name="source">The event source.</param>
        /// <param name="listener">The held listener.</param>
        public void Add(Source source, IWeakEventListener listener) => ProtectedAddListener(source, listener);

        /// <summary>Schedules the next automatic cleanup batch.</summary>
        public void RequestCleanup() => ScheduleCleanup();

        /// <inheritdoc/>
        protected override void StartListening(object source)
        {
        }

        /// <inheritdoc/>
        protected override void StopListening(object source)
        {
        }

        /// <inheritdoc/>
        protected override bool Purge(object source, object data, bool purgeAll)
        {
            if (purgeAll)
            {
                return true;
            }

            Calls++;
            return true;
        }
    }

    /// <summary>Restores global switch values and cache snapshots after each serialized scenario.</summary>
    private sealed class SwitchState : IDisposable
    {
        /// <summary>The prior effective AppContext values, including false defaults.</summary>
        private readonly bool[] _values = new bool[SwitchNames.Length];

        /// <summary>The exact prior integer cache states.</summary>
        private readonly int[] _caches = new int[SwitchNames.Length];

        /// <summary>Initializes a new instance of the <see cref="SwitchState"/> class.</summary>
        public SwitchState()
        {
            for (var index = 0; index < SwitchNames.Length; index++)
            {
                _values[index] = AppContext.TryGetSwitch(SwitchPrefix + SwitchNames[index], out var enabled) && enabled;
                _caches[index] = ReadCache(SwitchNames[index]);
            }
        }

        /// <summary>Restores original cached and configured switch behavior.</summary>
        public void Dispose()
        {
            for (var index = 0; index < SwitchNames.Length; index++)
            {
                ReflectionFallbackCacheIsolation.SetSwitch(SwitchPrefix + SwitchNames[index], _values[index]);
                GetCacheField(SwitchNames[index]).SetValue(null, _caches[index]);
            }
        }
    }

    /// <summary>Provides a real event with observable physical detachment.</summary>
    private sealed class Source
    {
        /// <summary>The real source's subscription delegate.</summary>
        private EventHandler? _raised;

        /// <summary>Occurs when the source emits an event.</summary>
        public event EventHandler Raised
        {
            add => _raised += value;
            remove
            {
                StopThreadId = Environment.CurrentManagedThreadId;
                DetachCount++;
                _raised -= value;
            }
        }

        /// <summary>Gets the physical thread that detached the manager.</summary>
        public int StopThreadId { get; private set; }

        /// <summary>Gets the number of event detachments.</summary>
        public int DetachCount { get; private set; }

        /// <summary>Gets the number of real subscriptions remaining.</summary>
        public int Subscribers => _raised?.GetInvocationList().Length ?? 0;
    }

    /// <summary>Supplies a listener strongly retained until the owner dispatcher stops.</summary>
    private sealed class Listener : IWeakEventListener
    {
        /// <inheritdoc/>
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e) => true;
    }

    /// <summary>Connects the protected manager to an actual event subscription.</summary>
    private sealed class ProbeManager : WeakEventManager
    {
        /// <summary>Registers a live listener with the captured owner table.</summary>
        /// <param name="source">The real source.</param>
        /// <param name="listener">The listener held by the owner.</param>
        public void Add(Source source, IWeakEventListener listener) => ProtectedAddListener(source, listener);

        /// <inheritdoc/>
        protected override void StartListening(object source) => ((Source)source).Raised += OnRaised;

        /// <inheritdoc/>
        protected override void StopListening(object source) => ((Source)source).Raised -= OnRaised;

        /// <summary>Forwards a source notification through the real manager.</summary>
        /// <param name="sender">The event source.</param>
        /// <param name="args">The event payload.</param>
        private void OnRaised(object? sender, EventArgs args) => DeliverEvent(sender!, args);
    }

    /// <summary>Captures the real owner and its table without reading thread-static state from a worker.</summary>
    /// <param name="Dispatcher">The running owner dispatcher.</param>
    /// <param name="Table">The table captured by the manager constructor.</param>
    /// <param name="CurrentField">The owner table's thread-static field.</param>
    /// <param name="Source">The strongly retained real event source.</param>
    /// <param name="ThreadId">The physical owner identifier.</param>
    private sealed record OwnerContext(Dispatcher Dispatcher, object Table, FieldInfo CurrentField, Source Source, int ThreadId);

    /// <summary>Records shutdown observations after both test threads have completed.</summary>
    /// <param name="OwnerThreadId">The dispatcher owner thread identifier.</param>
    /// <param name="ForeignThreadId">The shutdown caller thread identifier.</param>
    /// <param name="StopThreadId">The physical source detachment thread.</param>
    /// <param name="DetachCount">The number of event detachments.</param>
    /// <param name="Subscribers">The final number of real event subscriptions.</param>
    /// <param name="OwnerTableRetained">Whether foreign shutdown retained the original owner table.</param>
    /// <param name="OwnerTableCleared">Whether foreign shutdown cleared the owner's thread-static table.</param>
    /// <param name="FinalOwnerTableCleared">Whether real owner shutdown cleared its final table.</param>
    private sealed record ShutdownResult(
        int OwnerThreadId,
        int ForeignThreadId,
        int StopThreadId,
        int DetachCount,
        int Subscribers,
        bool OwnerTableRetained,
        bool OwnerTableCleared,
        bool FinalOwnerTableCleared);
}
