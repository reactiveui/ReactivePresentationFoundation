// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks native child-slot allocation through real collection operations.</summary>
[NotInParallel]
public sealed class UIElementCollectionCapacityTests
{
    /// <summary>The native growth cohort size.</summary>
    private const int GrowthCount = 8;

    /// <summary>The native capacity retained after the growth cohort.</summary>
    private const int GrownCapacity = 9;

    /// <summary>An explicit reservation larger than the live child count.</summary>
    private const int ReservedCapacity = 12;

    /// <summary>The finite foreign-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Native slots grow by the visual collection ratio and survive removal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrowthAndRemovalRetainNativeCapacity()
    {
        var children = new StackPanel().Children;
        await Assert.That(children.Capacity).IsEqualTo(0);
        List<int> observed = [];
        for (var index = 0; index < GrowthCount; index++)
        {
            _ = children.Add(new Border());
            observed.Add(children.Capacity);
        }

        await Assert.That(string.Join(",", observed)).IsEqualTo("1,2,3,4,6,6,9,9");
        children.Clear();
        await Assert.That(children.Capacity).IsEqualTo(GrownCapacity);
        children.Capacity = 0;
        await Assert.That(children.Capacity).IsEqualTo(0);
    }

    /// <summary>Explicit reserve and shrink preserve membership and an active enumerator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReservationDoesNotChangeOwnershipOrEnumeration()
    {
        var owner = new StackPanel();
        var child = new Border();
        _ = owner.Children.Add(child);
        var enumerator = owner.Children.GetEnumerator();
        owner.Children.Capacity = ReservedCapacity;
        var advanced = enumerator.MoveNext();
        var sameChild = ReferenceEquals(enumerator.Current, child);
        owner.Children.Capacity = 1;
        await Assert.That(advanced && sameChild).IsTrue();
        await Assert.That(owner.Children.Capacity).IsEqualTo(1);
        await Assert.That(owner.Children.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(child.Parent, owner) && ReferenceEquals(child.VisualParent, owner)).IsTrue();
    }

    /// <summary>Invalid reservations preserve existing slots and native parameter identity.</summary>
    /// <param name="capacity">The invalid reservation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(0)]
    public async Task InvalidCapacityPreservesCollection(int capacity)
    {
        var children = new StackPanel().Children;
        _ = children.Add(new Border());
        var error = Capture(() => children.Capacity = capacity);
        await Assert.That(error is ArgumentOutOfRangeException { ParamName: "value" }).IsTrue();
        await Assert.That(children.Capacity).IsEqualTo(1);
        await Assert.That(children.Count).IsEqualTo(1);
    }

    /// <summary>The declared accessors preserve the native virtual public contract.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AccessorShapeMatchesNative()
    {
        var property = typeof(UIElementCollection).GetProperty(nameof(UIElementCollection.Capacity), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(property.PropertyType == typeof(int)).IsTrue();
        await Assert.That(property.GetMethod is { IsPublic: true, IsVirtual: true, IsFinal: false }).IsTrue();
        await Assert.That(property.SetMethod is { IsPublic: true, IsVirtual: true, IsFinal: false }).IsTrue();
    }

    /// <summary>Both accessors reject a foreign thread before checking the requested capacity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignAccessorsPreserveDispatcherOwnership()
    {
        var children = new StackPanel().Children;
        Exception? read = null;
        Exception? write = null;
        var thread = new Thread(() =>
        {
            read = Capture(() => _ = children.Capacity);
            write = Capture(() => children.Capacity = -1);
        }) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(TimeoutSeconds))).IsTrue();
        await Assert.That(read is InvalidOperationException).IsTrue();
        await Assert.That(write is InvalidOperationException).IsTrue();
        await Assert.That(children.Capacity).IsEqualTo(0);
    }

    /// <summary>Captures the actual exception without substituting its identity.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The actual failure, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
