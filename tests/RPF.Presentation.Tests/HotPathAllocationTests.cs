// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Guards the allocation behaviour of the hot paths of dependency property reads and writes, routed event raising and layout invalidation.</summary>
[NotInParallel]
public sealed class HotPathAllocationTests
{
    /// <summary>The number of operations measured by one test.</summary>
    private const int Operations = 2_000;

    /// <summary>The number of operations that warm the paths up before measuring.</summary>
    private const int WarmUp = 500;

    /// <summary>The number of ancestors a routed event passes in the tests.</summary>
    private const int Depth = 10;

    /// <summary>The largest allocation per operation, in bytes, that still counts as allocation free; it absorbs rare runtime-internal allocations.</summary>
    private const double AllocationFreeBound = 8;

    /// <summary>The largest allocation per dependency property write, in bytes. A write allocated 704 bytes before the write path stopped allocating closures.</summary>
    private const double WriteBound = 520;

    /// <summary>A local value written to the probe property.</summary>
    private const double LocalValue = 5.0;

    /// <summary>The first of two alternating values written to the probe property.</summary>
    private const double FirstValue = 1.0;

    /// <summary>The second of two alternating values written to the probe property.</summary>
    private const double SecondValue = 2.0;

    /// <summary>The routed event the tests raise.</summary>
    private static readonly RoutedEvent ProbeEvent = EventManager.RegisterRoutedEvent(
        nameof(ProbeEvent),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(HotPathAllocationTests));

    /// <summary>The dependency property the tests write.</summary>
    private static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
        "Probe",
        typeof(double),
        typeof(HotPathAllocationTests),
        new(0.0));

    /// <summary>The handler the tests attach to every ancestor.</summary>
    private static readonly RoutedEventHandler CountingHandler = static (_, _) => HandlerCalls++;

    /// <summary>Gets or sets the number of handler invocations.</summary>
    private static int HandlerCalls { get; set; }

    /// <summary>Reading an effective value that was never set allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingADefaultValueAllocatesNothing()
    {
        var element = new Border();
        var bytes = MeasureBytesPerOperation(() => _ = element.GetValue(ProbeProperty));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Reading a local value allocates nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingALocalValueAllocatesNothing()
    {
        var element = new Border();
        element.SetValue(ProbeProperty, LocalValue);
        var bytes = MeasureBytesPerOperation(() => _ = element.GetValue(ProbeProperty));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Writing a local value stays below the allocation of the write path that allocated two closures and two delegates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WritingALocalValueStaysBelowTheBound()
    {
        var element = new Border();
        object first = FirstValue;
        object second = SecondValue;
        var flip = false;
        var bytes = MeasureBytesPerOperation(() =>
        {
            flip = !flip;
            element.SetValue(ProbeProperty, flip ? first : second);
        });
        await Assert.That(bytes).IsLessThanOrEqualTo(WriteBound);
    }

    /// <summary>Raising a bubbling event through ten ancestors with instance handlers allocates nothing after the route snapshots are cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RaisingAnEventThroughInstanceHandlersAllocatesNothing()
    {
        var leaf = BuildChain(static () => new Border(), withHandlers: true);
        var args = new RoutedEventArgs(ProbeEvent);
        var bytes = MeasureBytesPerOperation(() => RaiseFresh(leaf, args));
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>Raising a bubbling event through ten ancestors that declare class handlers allocates nothing after the class snapshots are cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RaisingAnEventThroughClassHandlersAllocatesNothing()
    {
        var leaf = BuildChain(static () => new ClassHandlingBorder(), withHandlers: false);
        var args = new RoutedEventArgs(ProbeEvent);
        var before = HandlerCalls;
        var bytes = MeasureBytesPerOperation(() => RaiseFresh(leaf, args));
        await Assert.That(HandlerCalls).IsGreaterThan(before);
        await Assert.That(bytes).IsLessThanOrEqualTo(AllocationFreeBound);
    }

    /// <summary>An event still reaches handlers that register after the route snapshots were cached.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AHandlerAddedAfterARaiseIsInvokedByTheNextRaise()
    {
        var leaf = BuildChain(static () => new Border(), withHandlers: false);
        var args = new RoutedEventArgs(ProbeEvent);
        var before = HandlerCalls;
        RaiseFresh(leaf, args);
        await Assert.That(HandlerCalls).IsEqualTo(before);
        leaf.AddHandler(ProbeEvent, CountingHandler);
        RaiseFresh(leaf, args);
        await Assert.That(HandlerCalls).IsEqualTo(before + 1);
        leaf.RemoveHandler(ProbeEvent, CountingHandler);
        RaiseFresh(leaf, args);
        await Assert.That(HandlerCalls).IsEqualTo(before + 1);
    }

    /// <summary>A class handler registered after a raise cached the class snapshot reaches the next raise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AClassHandlerAddedAfterARaiseIsInvokedByTheNextRaise()
    {
        var element = new LateClassHandlingBorder();
        var args = new RoutedEventArgs(ProbeEvent);
        var before = HandlerCalls;
        RaiseFresh(element, args);
        await Assert.That(HandlerCalls).IsEqualTo(before);
        EventManager.RegisterClassHandler(typeof(LateClassHandlingBorder), ProbeEvent, CountingHandler);
        RaiseFresh(element, args);
        await Assert.That(HandlerCalls).IsEqualTo(before + 1);
    }

    /// <summary>Raises the event again with the shared arguments.</summary>
    /// <param name="source">The element that raises the event.</param>
    /// <param name="args">The shared arguments.</param>
    private static void RaiseFresh(UIElement source, RoutedEventArgs args)
    {
        args.Handled = false;
        source.RaiseEvent(args);
    }

    /// <summary>Builds a chain of nested elements.</summary>
    /// <param name="create">Creates one element of the chain.</param>
    /// <param name="withHandlers">Whether every element gets an instance handler.</param>
    /// <returns>The innermost element.</returns>
    private static Border BuildChain(Func<Border> create, bool withHandlers)
    {
        var current = create();
        if (withHandlers)
        {
            current.AddHandler(ProbeEvent, CountingHandler);
        }

        for (var depth = 1; depth < Depth; depth++)
        {
            var parent = create();
            parent.Child = current;
            if (withHandlers)
            {
                parent.AddHandler(ProbeEvent, CountingHandler);
            }

            current = parent;
        }

        return FindLeaf(current);
    }

    /// <summary>Finds the innermost border of a chain.</summary>
    /// <param name="root">The outermost border.</param>
    /// <returns>The innermost border.</returns>
    private static Border FindLeaf(Border root)
    {
        var current = root;
        while (current.Child is Border child)
        {
            current = child;
        }

        return current;
    }

    /// <summary>Measures the bytes the calling thread allocates per call of an operation, after a warm-up.</summary>
    /// <param name="operation">The operation.</param>
    /// <returns>The bytes allocated per call.</returns>
    private static double MeasureBytesPerOperation(Action operation)
    {
        for (var index = 0; index < WarmUp; index++)
        {
            operation();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < Operations; index++)
        {
            operation();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / (double)Operations;
    }

    /// <summary>A border whose class counts the events that reach it.</summary>
    private sealed class ClassHandlingBorder : Border
    {
        /// <summary>Initializes static members of the <see cref="ClassHandlingBorder"/> class.</summary>
        static ClassHandlingBorder() => EventManager.RegisterClassHandler(typeof(ClassHandlingBorder), ProbeEvent, CountingHandler);
    }

    /// <summary>A border that receives its class handler only after an event was raised through it.</summary>
    private sealed class LateClassHandlingBorder : Border;
}
