// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;

namespace RPF.Reactive.Tests;

/// <summary>Checks the subscription, delivery and disposal semantics of the generated observables.</summary>
public sealed class ObservableLifetimeTests
{
    /// <summary>The notifications of a warmed allocation probe.</summary>
    private const int Notifications = 1000;

    /// <summary>The notifications that warm a probe up before it is measured.</summary>
    private const int WarmUp = 100;

    /// <summary>The property changes of each round of the allocation probe.</summary>
    private const int ChangesPerRound = 2;

    /// <summary>The interleaved measurements of the property test; the smallest of each side is compared, so a one-off allocation in the first round does not count.</summary>
    private const int MeasuredRounds = 3;

    /// <summary>The most objects a reachability walk visits.</summary>
    private const int MaximumVisited = 100_000;

    /// <summary>The time a cross-thread rendezvous may take.</summary>
    private static readonly TimeSpan Rendezvous = TimeSpan.FromSeconds(10);

    /// <summary>A disposed event subscription that is still referenced no longer references its source.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DisposedEventSubscriptionReleasesItsSource()
    {
        var before = false;
        var after = true;
        await OnUiThread(() =>
        {
            var toggle = new ToggleButton();
            var subscription = toggle.ObserveChecked().Subscribe(static _ => { });
            before = References(subscription, toggle);
            subscription.Dispose();
            after = References(subscription, toggle);
        });

        await Assert.That(before).IsTrue();
        await Assert.That(after).IsFalse();
    }

    /// <summary>A disposed property subscription that is still referenced no longer references its source.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DisposedPropertySubscriptionReleasesItsSource()
    {
        var before = false;
        var after = true;
        await OnUiThread(() =>
        {
            var border = new Border();
            var subscription = border.ObserveOpacity().Subscribe(static _ => { });
            before = References(subscription, border);
            subscription.Dispose();
            after = References(subscription, border);
        });

        await Assert.That(before).IsTrue();
        await Assert.That(after).IsFalse();
    }

    /// <summary>Events reach observers synchronously on the thread that raises them, the owner of the element.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task EventsAreDeliveredOnTheOwnerThread()
    {
        var owner = 0;
        var delivered = 0;
        var valueThread = 0;
        await OnUiThread(() =>
        {
            owner = Environment.CurrentManagedThreadId;
            var toggle = new ToggleButton();
            using var checks = toggle.ObserveChecked().Subscribe(_ => delivered = Environment.CurrentManagedThreadId);
            using var values = toggle.ObserveIsChecked().Subscribe(_ => valueThread = Environment.CurrentManagedThreadId);
            toggle.IsChecked = true;
        });

        await Assert.That(delivered).IsEqualTo(owner);
        await Assert.That(valueThread).IsEqualTo(owner);
    }

    /// <summary>Disposing an instance event subscription on another thread stops delivery at once and removes the handler on the owner thread.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task InstanceEventSubscriptionDisposedElsewhereDetachesOnTheOwner()
    {
        var count = 0;
        var removedOn = 0;
        var owner = 0;
        await OnUiThread(() =>
        {
            owner = Environment.CurrentManagedThreadId;
            var element = new Border();
            var subscription = ObservableEvents.Create<Border, RoutedEventHandler, RoutedEventArgs>(
                element,
                static o => (_, e) => o.OnNext(e),
                static (s, h) => s.Loaded += h,
                (s, h) =>
                {
                    removedOn = Environment.CurrentManagedThreadId;
                    s.Loaded -= h;
                }).Subscribe(_ => count++);
            RunElsewhere(subscription.Dispose);
            element.RaiseEvent(new(FrameworkElement.LoadedEvent, element));
            Drain(element.Dispatcher);
        });

        await Assert.That(count).IsEqualTo(0);
        await Assert.That(removedOn).IsEqualTo(owner);
    }

    /// <summary>Disposing a static event subscription on another thread removes the handler on the thread that subscribed, where thread-bound static events live.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task StaticEventSubscriptionDisposedElsewhereDetachesOnTheSubscribingThread()
    {
        var count = 0;
        var removedOn = 0;
        var owner = 0;
        await OnUiThread(() =>
        {
            owner = Environment.CurrentManagedThreadId;
            var dispatcher = Dispatcher.CurrentDispatcher;
            var subscription = ObservableEvents.CreateStatic<EventHandler, EventArgs>(
                static o => (_, e) => o.OnNext(e),
                static h => ComponentDispatcher.ThreadIdle += h,
                h =>
                {
                    removedOn = Environment.CurrentManagedThreadId;
                    ComponentDispatcher.ThreadIdle -= h;
                }).Subscribe(_ => count++);
            RunElsewhere(subscription.Dispose);
            ComponentDispatcher.RaiseIdle();
            Drain(dispatcher);
        });

        await Assert.That(count).IsEqualTo(0);
        await Assert.That(removedOn).IsEqualTo(owner);
    }

    /// <summary>A warmed event observable forwards each event without allocating more than a plain handler does; the arguments are made before the loop.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task EventNotificationDoesNotAllocate()
    {
        long observed = -1;
        long plain = -1;
        var delivered = 0;
        await OnUiThread(() =>
        {
            var observedElement = new Border();
            var plainElement = new Border();
            var observedArgs = new RoutedEventArgs(FrameworkElement.LoadedEvent, observedElement);
            var plainArgs = new RoutedEventArgs(FrameworkElement.LoadedEvent, plainElement);
            var observer = new CountingObserver<RoutedEventArgs>();
            using var subscription = observedElement.ObserveLoaded().Subscribe(observer);
            plainElement.Loaded += Ignore;
            observed = MeasureRaise(observedElement, observedArgs);
            plain = MeasureRaise(plainElement, plainArgs);
            delivered = observer.Count;
            plainElement.Loaded -= Ignore;
        });

        await Assert.That(delivered).IsEqualTo(WarmUp + Notifications);
        await Assert.That(observed).IsLessThanOrEqualTo(plain);
    }

    /// <summary>A warmed property observable delivers each change without allocating more than the same change of an unobserved element; the boxed values are made before the loop.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [NotInParallel]
    public async Task PropertyNotificationDoesNotAllocate()
    {
        long observed = -1;
        long unobserved = -1;
        var delivered = 0;
        await OnUiThread(() =>
        {
            var observedElement = new Border();
            var plainElement = new Border();
            object half = 0.5;
            object full = 1.0;
            var observer = new CountingObserver<double>();
            using var subscription = observedElement.ObserveOpacity().Subscribe(observer);
            var start = observer.Count;
            observed = long.MaxValue;
            unobserved = long.MaxValue;
            for (var round = 0; round < MeasuredRounds; round++)
            {
                observed = Math.Min(observed, MeasureChanges(observedElement, half, full));
                unobserved = Math.Min(unobserved, MeasureChanges(plainElement, half, full));
            }

            delivered = observer.Count - start;
        });

        await Assert.That(delivered).IsEqualTo((WarmUp + Notifications) * ChangesPerRound * MeasuredRounds);
        await Assert.That(observed).IsLessThanOrEqualTo(unobserved);
    }

    /// <summary>Changes the opacity of an element back and forth after a warm-up and measures what the measured changes allocate on this thread.</summary>
    /// <param name="element">The element.</param>
    /// <param name="first">The first boxed opacity.</param>
    /// <param name="second">The second boxed opacity.</param>
    /// <returns>The allocated bytes.</returns>
    private static long MeasureChanges(UIElement element, object first, object second)
    {
        for (var index = 0; index < WarmUp; index++)
        {
            element.SetValue(UIElement.OpacityProperty, first);
            element.SetValue(UIElement.OpacityProperty, second);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Notifications; index++)
        {
            element.SetValue(UIElement.OpacityProperty, first);
            element.SetValue(UIElement.OpacityProperty, second);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Raises a routed event repeatedly after a warm-up and measures what the measured raises allocate on this thread.</summary>
    /// <param name="element">The element.</param>
    /// <param name="args">The reused event arguments.</param>
    /// <returns>The allocated bytes.</returns>
    private static long MeasureRaise(UIElement element, RoutedEventArgs args)
    {
        for (var index = 0; index < WarmUp; index++)
        {
            element.RaiseEvent(args);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Notifications; index++)
        {
            element.RaiseEvent(args);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    /// <summary>Processes the work queued on a dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher of this thread.</param>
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

    /// <summary>A handler that does nothing.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The arguments.</param>
    private static void Ignore(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
    }

    /// <summary>Gets whether an object reaches another through the instance fields of the objects it references, breadth first, without passing through other UI objects.</summary>
    /// <param name="root">The object to start from.</param>
    /// <param name="target">The object to look for.</param>
    /// <returns>Whether the target is reachable within the first objects visited.</returns>
    private static bool References(object root, object target)
    {
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance) { root };
        var pending = new Queue<object>();
        pending.Enqueue(root);
        while (pending.TryDequeue(out var current) && visited.Count < MaximumVisited)
        {
            if (ReferenceEquals(current, target))
            {
                return true;
            }

            // Other UI objects, dispatchers and threads lead to the whole UI state of the thread, not to what the subscription holds.
            if (current is DispatcherObject or Dispatcher or Thread)
            {
                continue;
            }

            EnqueueChildren(current, visited, pending);
        }

        return false;
    }

    /// <summary>Queues the objects an object references that have not been visited, leaving out primitive values and strings.</summary>
    /// <param name="current">The object.</param>
    /// <param name="visited">The objects visited so far.</param>
    /// <param name="pending">The objects still to visit.</param>
    private static void EnqueueChildren(object current, HashSet<object> visited, Queue<object> pending)
    {
        foreach (var next in Children(current))
        {
            if (next is not null && !next.GetType().IsPrimitive && next is not string && visited.Add(next))
            {
                pending.Enqueue(next);
            }
        }
    }

    /// <summary>Lists the objects an object references directly: the elements of an array or the values of its instance fields.</summary>
    /// <param name="value">The object.</param>
    /// <returns>The referenced objects.</returns>
    private static IEnumerable<object?> Children(object value)
    {
        if (value is Array array)
        {
            if (array.GetType().GetElementType() is { IsValueType: false })
            {
                foreach (var item in array)
                {
                    yield return item;
                }
            }

            yield break;
        }

        for (var type = value.GetType(); type is not null; type = type.BaseType)
        {
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (!field.FieldType.IsValueType || !field.FieldType.IsPrimitive)
                {
                    yield return field.GetValue(value);
                }
            }
        }
    }

    /// <summary>Runs an action on another thread and waits for it.</summary>
    /// <param name="action">The action.</param>
    private static void RunElsewhere(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        if (!thread.Join(Rendezvous))
        {
            throw new TimeoutException("The other thread did not finish.");
        }

        if (failure is not null)
        {
            throw new InvalidOperationException("The other thread failed.", failure);
        }
    }

    /// <summary>Runs an action on a new thread, which owns the elements it creates, and shuts its dispatcher down after.</summary>
    /// <param name="action">The action.</param>
    /// <returns>A task that completes when the action has run.</returns>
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
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        })
        { IsBackground = true };
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>Counts values without allocating.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    private sealed class CountingObserver<T> : IObserver<T>
    {
        /// <summary>Gets the number of values received.</summary>
        public int Count { get; private set; }

        /// <inheritdoc/>
        public void OnNext(T value)
        {
            _ = value;
            Count++;
        }

        /// <inheritdoc/>
        public void OnError(Exception error) => throw new InvalidOperationException("Unexpected error.", error);

        /// <inheritdoc/>
        public void OnCompleted()
        {
            // Completion carries nothing to count.
        }
    }
}
