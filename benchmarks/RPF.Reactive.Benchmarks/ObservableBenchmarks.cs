// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using BenchmarkDotNet.Attributes;

namespace RPF.Reactive.Benchmarks;

/// <summary>Measures subscribing to, notifying and disposing a generated property observable and a generated event observable.</summary>
public class ObservableBenchmarks
{
    /// <summary>The first opacity.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>The border whose opacity and events are observed.</summary>
    private Border _border = null!;

    /// <summary>A second border, observed by a plain handler for comparison.</summary>
    private Border _plain = null!;

    /// <summary>The reused arguments of the observed border's raised event.</summary>
    private RoutedEventArgs _args = null!;

    /// <summary>The reused arguments of the plain border's raised event.</summary>
    private RoutedEventArgs _plainArgs = null!;

    /// <summary>The first boxed opacity.</summary>
    private object _half = null!;

    /// <summary>The second boxed opacity.</summary>
    private object _full = null!;

    /// <summary>The observer of the notification benchmarks.</summary>
    private CountingObserver<double> _values = null!;

    /// <summary>The observer of the event benchmarks.</summary>
    private CountingObserver<RoutedEventArgs> _events = null!;

    /// <summary>The subscriptions held while notifications are measured.</summary>
    private IDisposable? _valueSubscription;

    /// <summary>The event subscription held while events are measured.</summary>
    private IDisposable? _eventSubscription;

    /// <summary>Creates the elements and the long-lived subscriptions on the benchmark thread, which owns them.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _border = new();
        _plain = new();
        _args = new(FrameworkElement.LoadedEvent, _border);
        _plainArgs = new(FrameworkElement.LoadedEvent, _plain);
        _half = HalfOpacity;
        _full = 1.0;
        _values = new();
        _events = new();
        _valueSubscription = _border.ObserveOpacity().Subscribe(_values);
        _eventSubscription = _border.ObserveLoaded().Subscribe(_events);
        _plain.Loaded += Ignore;
    }

    /// <summary>Releases the long-lived subscriptions.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        _valueSubscription?.Dispose();
        _eventSubscription?.Dispose();
        _plain.Loaded -= Ignore;
    }

    /// <summary>Creates a property observable, subscribes (receiving the current value) and disposes.</summary>
    [Benchmark]
    public void PropertySubscribeDispose() => _border.ObserveWidth().Subscribe(_values).Dispose();

    /// <summary>Changes an observed property twice; each change reaches the observer.</summary>
    [Benchmark(OperationsPerInvoke = 2)]
    public void PropertyNotify()
    {
        _border.SetValue(UIElement.OpacityProperty, _half);
        _border.SetValue(UIElement.OpacityProperty, _full);
    }

    /// <summary>Changes an unobserved property twice, the cost of the change without an observable.</summary>
    [Benchmark(OperationsPerInvoke = 2)]
    public void PropertyChangeUnobserved()
    {
        _plain.SetValue(UIElement.OpacityProperty, _half);
        _plain.SetValue(UIElement.OpacityProperty, _full);
    }

    /// <summary>Creates an event observable, subscribes and disposes.</summary>
    [Benchmark]
    public void EventSubscribeDispose() => _border.ObserveUnloaded().Subscribe(_events).Dispose();

    /// <summary>Raises an observed routed event with reused arguments.</summary>
    [Benchmark]
    public void EventNotify() => _border.RaiseEvent(_args);

    /// <summary>Raises a routed event that a plain handler observes, the cost of the event without an observable.</summary>
    [Benchmark]
    public void EventPlainHandler() => _plain.RaiseEvent(_plainArgs);

    /// <summary>A handler that does nothing.</summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The arguments.</param>
    private static void Ignore(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
    }
}
