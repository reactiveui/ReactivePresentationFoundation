// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;

namespace RPF.Reactive.Benchmarks;

/// <summary>A steady notification loop for an EventPipe allocation trace: warmed property and event observables, reused values and arguments.</summary>
internal static class NotificationLoop
{
    /// <summary>The notifications that warm the loop up before the measured part.</summary>
    private const int WarmUp = 10_000;

    /// <summary>Runs the loop and prints what the measured part allocated on this thread.</summary>
    /// <param name="notifications">The number of property notifications and of events.</param>
    /// <param name="output">The writer of the result line.</param>
    internal static void Run(int notifications, TextWriter output)
    {
        var border = new Border();
        var args = new RoutedEventArgs(FrameworkElement.LoadedEvent, border);
        object half = 0.5;
        object full = 1.0;
        var values = new CountingObserver<double>();
        var events = new CountingObserver<RoutedEventArgs>();
        using var valueSubscription = border.ObserveOpacity().Subscribe(values);
        using var eventSubscription = border.ObserveLoaded().Subscribe(events);
        Loop(border, args, half, full, WarmUp);
        var before = GC.GetAllocatedBytesForCurrentThread();
        Loop(border, args, half, full, notifications);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        output.WriteLine($"notifications={notifications} values={values.Count} events={events.Count} allocatedBytes={allocated}");
    }

    /// <summary>Changes the observed property and raises the observed event.</summary>
    /// <param name="border">The observed border.</param>
    /// <param name="args">The reused event arguments.</param>
    /// <param name="half">The first boxed opacity.</param>
    /// <param name="full">The second boxed opacity.</param>
    /// <param name="count">The number of property changes and of events.</param>
    private static void Loop(Border border, RoutedEventArgs args, object half, object full, int count)
    {
        for (var index = 0; index < count; index++)
        {
            border.SetValue(UIElement.OpacityProperty, (index & 1) == 0 ? half : full);
            border.RaiseEvent(args);
        }
    }
}
