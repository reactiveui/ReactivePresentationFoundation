// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Preserves excluded admission policies and actual shutdown/foreign-notification behavior.</summary>
public sealed partial class NonvisualOneWayBindingTests
{
    /// <summary>Self resolves to the Freezable and follows changes until the binding is cleared.</summary>
    /// <param name="mode">The source transfer mode.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BindingMode.OneWay)]
    [Arguments(BindingMode.OneTime)]
    public async Task FreezableRelativeSelfTracksItsOwnProperty(BindingMode mode)
    {
        var target = new FrozenSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(FrozenSource.Number)) { RelativeSource = RelativeSource.Self, Mode = mode });
        var initial = target.GetValue(ValueProperty);
        target.Number = ChangedValue;
        var changed = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        target.Number = LaterValue;
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(changed).IsEqualTo(mode == BindingMode.OneWay ? ChangedValue : InitialValue);
        await Assert.That(target.GetValue(ValueProperty)).IsEqualTo(0);
        await Assert.That(BindingOperations.GetBindingExpression(target, ValueProperty)).IsNull();
        await Assert.That(((Binding)expression.ParentBindingBase).RelativeSource).IsSameReferenceAs(RelativeSource.Self);
    }

    /// <summary>Explicit two-way updates write back to the same Freezable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezableRelativeSelfWritesBack()
    {
        var target = new FrozenSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, new Binding(nameof(FrozenSource.Number))
        {
            RelativeSource = RelativeSource.Self,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        target.SetCurrentValue(ValueProperty, ChangedValue);
        var before = target.Number;
        expression.UpdateSource();
        var after = target.Number;
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(before).IsEqualTo(InitialValue);
        await Assert.That(after).IsEqualTo(ChangedValue);
    }

    /// <summary>Contextual selectors still reject before touching the new producer or retiring an installed live owner.</summary>
    /// <param name="relative">Selects the relative test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContextSelectorsCannotReplaceLiveOwner(bool relative)
    {
        var target = new DependencyObject();
        var source = new NotificationSource();
        var rejected = new NotificationSource();
        var expression = BindingOperations.SetBinding(target, ValueProperty, Define(source));
        var attempt = Define(rejected);
        var error = Capture(() =>
        {
            if (relative)
            {
                attempt.RelativeSource = RelativeSource.Self;
            }
            else
            {
                attempt.ElementName = "unresolved";
            }
        });
        source.Number = ChangedValue;
        var value = target.GetValue(ValueProperty);
        var raw = target.ReadLocalValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(error).IsTypeOf<InvalidOperationException>();
        await Assert.That(value).IsEqualTo(ChangedValue);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(rejected.Reads).IsEqualTo(0);
        await Assert.That(rejected.Adds).IsEqualTo(0);
    }

    /// <summary>Mutable Freezable and Animatable targets support explicit OneWay sources.</summary>
    /// <param name="animation">Selects the animation test case.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreezableTargetsSupportExplicitOneWaySources(bool animation)
    {
        DependencyObject target = animation ? new AnimationTarget() : new FrozenSource();
        target.SetValue(ValueProperty, ChangedValue);
        var source = new NotificationSource();
        var error = Capture(() => BindingOperations.SetBinding(target, ValueProperty, Define(source)));
        var initial = target.GetValue(ValueProperty);
        source.Number = LaterValue;
        var changed = target.GetValue(ValueProperty);
        BindingOperations.ClearBinding(target, ValueProperty);
        await Assert.That(error).IsNull();
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(changed).IsEqualTo(LaterValue);
        await Assert.That(source.Reads).IsEqualTo(TwoTransfers);
        await Assert.That(source.Adds).IsEqualTo(1);
        await Assert.That(source.Removes).IsEqualTo(1);
    }

    /// <summary>Shutdown before pumping drops queued work; later foreign notifications do not invoke owner accessors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerShutdownMakesQueuedAndLaterNotificationsInert()
    {
        var state = new ShutdownState();
        var worker = new Thread(() => RunShutdownOwner(state)) { IsBackground = true };
        worker.Start();
        var ready = state.Ready.Wait(TimeSpan.FromSeconds(WorkerSeconds));
        Exception? first = null;
        Exception? later = null;
        var stopped = false;
        try
        {
            if (ready && state.Source is { } source)
            {
                first = Capture(() => source.Number = ChangedValue);
                state.Stop.Set();
                stopped = state.Stopped.Wait(TimeSpan.FromSeconds(WorkerSeconds));
                if (stopped)
                {
                    later = Capture(() => source.Number = LaterValue);
                }
            }
        }
        finally
        {
            state.Stop.Set();
            state.Finish.Set();
        }

        var joined = worker.Join(TimeSpan.FromSeconds(WorkerSeconds));
        var reads = state.Reads;
        var removes = state.Source?.Removes ?? 0;
        var removalThread = state.Source?.RemoveThread ?? 0;
        if (joined)
        {
            state.Dispose();
        }

        await Assert.That(ready).IsTrue();
        await Assert.That(stopped).IsTrue();
        await Assert.That(joined).IsTrue();
        await Assert.That(first).IsNull();
        await Assert.That(later).IsNull();
        await Assert.That(state.Failure).IsNull();
        await Assert.That(state.Value).IsEqualTo(InitialValue);
        await Assert.That(reads).IsEqualTo(1);
        await Assert.That(removes).IsEqualTo(1);
        await Assert.That(removalThread).IsEqualTo(state.OwnerThread);
    }

    /// <summary>Runs the RunShutdownOwner test operation.</summary>
    /// <param name="state">The state test input.</param>
    private static void RunShutdownOwner(ShutdownState state)
    {
        try
        {
            state.OwnerThread = Environment.CurrentManagedThreadId;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var target = new DependencyObject();
            var source = new NotificationSource();
            state.Source = source;
            _ = BindingOperations.SetBinding(target, ValueProperty, Define(source));
            state.Ready.Set();
            if (!state.Stop.Wait(TimeSpan.FromSeconds(WorkerSeconds)))
            {
                throw new TimeoutException("Finite shutdown wait expired.");
            }

            dispatcher.InvokeShutdown();
            state.Stopped.Set();
            if (!state.Finish.Wait(TimeSpan.FromSeconds(WorkerSeconds)))
            {
                throw new TimeoutException("Finite finish wait expired.");
            }

            state.Value = target.GetValue(ValueProperty);
            BindingOperations.ClearBinding(target, ValueProperty);
        }
        catch (Exception error)
        {
            state.Failure = error;
            state.Ready.Set();
            state.Stopped.Set();
        }
    }

    /// <summary>Supplies the AnimationTarget ownership test fixture.</summary>
    private sealed class AnimationTarget : System.Windows.Media.Animation.Animatable
    {
        protected override Freezable CreateInstanceCore() => new AnimationTarget();
    }

    /// <summary>Supplies the ShutdownState ownership test fixture.</summary>
    private sealed class ShutdownState : IDisposable
    {
        /// <summary>Gets the Ready test operation.</summary>
        internal ManualResetEventSlim Ready { get; } = new(false);

        /// <summary>Gets the Stop test operation.</summary>
        internal ManualResetEventSlim Stop { get; } = new(false);

        /// <summary>Gets the Stopped test operation.</summary>
        internal ManualResetEventSlim Stopped { get; } = new(false);

        /// <summary>Gets the Finish test operation.</summary>
        internal ManualResetEventSlim Finish { get; } = new(false);

        /// <summary>Gets or sets the Source test state.</summary>
        internal NotificationSource? Source { get; set; }

        /// <summary>Gets the actual producer getter count, including failed setup.</summary>
        internal int Reads => Source?.Reads ?? 0;

        /// <summary>Gets or sets the Failure test state.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets or sets the Value test state.</summary>
        internal object? Value { get; set; }

        /// <summary>Gets or sets the OwnerThread test state.</summary>
        internal int OwnerThread { get; set; }

        /// <inheritdoc/>
        public void Dispose()
        {
            Ready.Dispose();
            Stop.Dispose();
            Stopped.Dispose();
            Finish.Dispose();
        }
    }
}
