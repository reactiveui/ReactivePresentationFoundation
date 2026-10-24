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
            AppContext.SetSwitch(SwitchPrefix + name, !initialValue);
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
        AppContext.SetSwitch(SwitchPrefix + name, enabled);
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
                AppContext.SetSwitch(SwitchPrefix + SwitchNames[index], _values[index]);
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
