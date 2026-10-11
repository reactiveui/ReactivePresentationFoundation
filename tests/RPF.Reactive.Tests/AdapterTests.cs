// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Reactive.Tests;

/// <summary>Verifies portable and native adapter behavior.</summary>
public sealed class AdapterTests
{
    /// <summary>The higher priority marker.</summary>
    private const int Higher = 2;

#if WINDOWS
    /// <summary>The delayed scheduling probe duration.</summary>
    private const int DelayMilliseconds = 20;
#endif

    /// <summary>The expected property notifications.</summary>
    private static readonly object?[] ExpectedValues = ["first", "second"];

#if WINDOWS
    /// <summary>Timer wakes before a deadline are rearmed on the real dispatcher.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativeEarlyTimerRearms()
    {
        var calls = 0;
        await OnUiThread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var clock = new SteppingClock();
            var sequencer = new NativeDispatcherSequencer(dispatcher, DispatcherPriority.Normal, clock);
            var frame = new DispatcherFrame();
            var work = new Work(() =>
            {
                calls++;
                frame.Continue = false;
            });
            sequencer.Schedule(work, Stopwatch.Frequency);
            Dispatcher.PushFrame(frame);
        });
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Native argument guards and past deadlines behave consistently.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativePastDeadlineAndGuards()
    {
        var calls = 0;
        var now = default(DateTimeOffset);
        await OnUiThread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var sequencer = dispatcher.ToRpfSequencer();
            now = sequencer.Now;
            sequencer.Schedule(new Work(() => calls++), sequencer.Timestamp);
            Drain(dispatcher);
        });
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(now > DateTimeOffset.MinValue).IsTrue();
        await Assert.That(static () => OnUiThread(static () => Dispatcher.CurrentDispatcher.ToRpfSequencer(DispatcherPriority.Invalid))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => OnUiThread(static () => Dispatcher.CurrentDispatcher.ToRpfSequencer((DispatcherPriority)int.MaxValue))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => OnUiThread(static () => Dispatcher.CurrentDispatcher.ToRpfSequencer().Schedule(null!, 0))).Throws<ArgumentNullException>();
    }

    /// <summary>An initial observer failure detaches the property callback.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativeInitialObserverFailureDetaches()
    {
        var observer = new ThrowingObserver();
        await Assert.That(() => OnUiThread(() =>
        {
            var control = new TextBox();
            try
            {
                _ = control.ObserveValue(TextBox.TextProperty).Subscribe(observer);
            }
            finally
            {
                control.Text = "changed";
            }
        })).Throws<InvalidOperationException>();
        await Assert.That(observer.Calls).IsEqualTo(1);
    }

    /// <summary>Concurrent owner threads release callbacks after failed initial delivery.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativeConcurrentInitialObserverFailuresDetach()
    {
        const int owners = 32;
        const int rounds = 20;
        const int rendezvousSeconds = 10;
        using var barrier = new Barrier(owners);
        var errors = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        var observers = new ThrowingObserver[owners];
        var operations = new Task[owners];
        for (var owner = 0; owner < owners; owner++)
        {
            var observer = new ThrowingObserver();
            observers[owner] = observer;
            operations[owner] = OnUiThread(() =>
            {
                for (var round = 0; round < rounds; round++)
                {
                    var control = new TextBox();
                    if (!barrier.SignalAndWait(TimeSpan.FromSeconds(rendezvousSeconds)))
                    {
                        throw new TimeoutException("The native owners did not rendezvous.");
                    }

                    try
                    {
                        try
                        {
                            _ = control.ObserveValue(TextBox.TextProperty).Subscribe(observer);
                        }
                        finally
                        {
                            control.Text = "changed";
                        }
                    }
                    catch (Exception exception)
                    {
                        if (exception is not InvalidOperationException { Message: "Initial observer failure." })
                        {
                            errors.Enqueue(exception);
                        }
                    }
                }
            });
        }

        await Task.WhenAll(operations);
        await Assert.That(errors).IsEmpty();
        foreach (var observer in observers)
        {
            await Assert.That(observer.Calls).IsEqualTo(rounds);
        }
    }

    /// <summary>Delayed work waits for the monotonic deadline.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NativeDelayedWorkAndShutdown()
    {
        var calls = 0;
        var elapsed = TimeSpan.Zero;
        var delay = TimeSpan.FromMilliseconds(DelayMilliseconds);
        await OnUiThread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var sequencer = dispatcher.ToRpfSequencer();
            var start = sequencer.Timestamp;
            var frame = new DispatcherFrame();
            using var cancelled = sequencer.Schedule(0, TimeSpan.Zero, _ => calls++);
            cancelled.Dispose();
            var work = new Work(() =>
            {
                calls++;
                elapsed = Stopwatch.GetElapsedTime(start, sequencer.Timestamp);
                frame.Continue = false;
            });
            sequencer.Schedule(work, start + (long)(delay.TotalSeconds * Stopwatch.Frequency));
            Dispatcher.PushFrame(frame);
            sequencer.Schedule(new Work(() => calls++), long.MaxValue);
            Drain(dispatcher);
            dispatcher.InvokeShutdown();
            sequencer.Schedule(new Work(() => calls++));
            sequencer.Schedule(new Work(() => calls++), sequencer.Timestamp);
        });
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(elapsed >= delay).IsTrue();
    }
#endif

    /// <summary>Property subscriptions emit initial values and detach when disposed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PropertyValuesDetach()
    {
        var values = new List<object?>();
        await OnUiThread(() =>
        {
            var control = new TextBox { Text = "first" };
            var signal = DependencyObjectExtensions.ObserveValue(control, TextBox.TextProperty);
            var subscription = signal.Subscribe(values.Add);
            control.Text = "second";
            subscription.Dispose();
            control.Text = "third";
        });
        await Assert.That(values).IsEquivalentTo(ExpectedValues, TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Sequencers execute on the owner and honor queue priority.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task SequencerRunsOnOwner()
    {
        var values = new List<int>();
        var owner = 0;
        var actual = 0;
        await OnUiThread(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            owner = Environment.CurrentManagedThreadId;
            var normal = dispatcher.ToRpfSequencer();
            var background = dispatcher.ToRpfSequencer(DispatcherPriority.Background);
            background.Schedule(new Work(() => values.Add(1)));
            normal.Schedule(new Work(() =>
            {
                actual = Environment.CurrentManagedThreadId;
                values.Add(Higher);
            }));
            Drain(dispatcher);
        });
        await Assert.That(actual).IsEqualTo(owner);
        await Assert.That(values).IsEquivalentTo([Higher, 1], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Null arguments fail before work can enter the queue.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task NullArgumentsAreRejected()
    {
        await Assert.That(static () => DispatcherExtensions.ToRpfSequencer(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => DependencyObjectExtensions.ObserveValue(null!, TextBox.TextProperty)).Throws<ArgumentNullException>();
        await OnUiThread(static () =>
        {
            var sequencer = Dispatcher.CurrentDispatcher.ToRpfSequencer();
            try
            {
                sequencer.Schedule(null!);
            }
            catch (ArgumentNullException)
            {
                return;
            }

            throw new InvalidOperationException("Expected argument validation.");
        });
    }

    /// <summary>Runs UI operations on a real owner thread.</summary>
    /// <param name="action">The UI operations.</param>
    /// <returns>The thread completion.</returns>
    private static Task OnUiThread(Action action)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Shutdown();
            }
        })
        { IsBackground = true };
#if WINDOWS
        thread.SetApartmentState(ApartmentState.STA);
#endif
        thread.Start();
        return completion.Task;
    }

    /// <summary>Releases native dispatcher resources.</summary>
    private static void Shutdown()
    {
        Dispatcher.CurrentDispatcher.InvokeShutdown();
    }

    /// <summary>Processes queued UI operations.</summary>
    /// <param name="dispatcher">The UI dispatcher.</param>
    private static void Drain(Dispatcher dispatcher)
    {
#if WINDOWS
        var frame = new DispatcherFrame();
        _ = dispatcher.BeginInvoke(DispatcherPriority.SystemIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
#else
        dispatcher.Pump();
#endif
    }

    /// <summary>Runs one scheduled action.</summary>
    /// <param name="action">The scheduled action.</param>
    private sealed class Work(Action action) : IWorkItem
    {
        /// <inheritdoc/>
        public void Execute() => action();
    }

#if WINDOWS
    /// <summary>Holds a monotonic deadline through the first timer wake.</summary>
    private sealed class SteppingClock : TimeProvider
    {
        /// <summary>The number of clock reads before the deadline is reached.</summary>
        private const int HeldReads = 2;

        /// <summary>The current read count.</summary>
        private int _reads;

        /// <inheritdoc/>
        public override long GetTimestamp()
        {
            _reads++;
            return _reads <= HeldReads ? 0 : Stopwatch.Frequency;
        }
    }

    /// <summary>Records property calls and rejects initial delivery.</summary>
    private sealed class ThrowingObserver : IObserver<object?>
    {
        /// <summary>Gets the delivery count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public void OnNext(object? value)
        {
            _ = value;
            Calls++;
            throw new InvalidOperationException("Initial observer failure.");
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw error;

        /// <inheritdoc/>
        public void OnCompleted()
        {
            // This observer deliberately accepts completion without an action.
        }
    }
#endif
}
