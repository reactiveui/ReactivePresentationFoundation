using System.Collections;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DecoratorLifetimeFixture;

/// <summary>Runs bounded standalone weak observations through genuine public declarations.</summary>
public static class Entry
{
    private const int CollectionAttempts = 8;
    private const int InheritedValue = 42;

    /// <summary>Retired content can collect while its actual former owner deliberately remains live.</summary>
    /// <returns>Marker31 only for actual coherent removal and observed collection.</returns>
    public static int ProbeRetiredContentWithLiveOwner()
    {
        var observation = ProduceRetiredContent();
        var collected = CollectUntilReleased(observation.Child);
        Console.WriteLine(JsonSerializer.Serialize(new { observation.Committed, childReleased = collected, ownerRetainedThroughObservation = true }));
        GC.KeepAlive(observation.Owner);
        return observation.Committed && collected ? 31 : 1;
    }

    /// <summary>A throwing physical notification must retire its ambient dispatch frame and whole graph.</summary>
    /// <returns>Marker31 only for the actual first error, committed ownership and both weak releases.</returns>
    public static int ProbeThrowingNotificationReleasesWholeOwnerGraph()
    {
        var observation = ProduceThrowingOwnerGraph();
        var collected = CollectUntilReleased(observation.Owner, observation.Child);
        Console.WriteLine(JsonSerializer.Serialize(new { observation.Committed, ownerReleased = !observation.Owner.IsAlive, childReleased = !observation.Child.IsAlive }));
        return observation.Committed && collected ? 31 : 1;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static RetiredObservation ProduceRetiredContent()
    {
        var owner = new Decorator();
        var child = new FrameworkElement();
        owner.Child = child;
        owner.Child = null!;
        var committed = owner.Child is null && child.Parent is null && VisualTreeHelper.GetParent(child) is null;
        return new(owner, new(child), committed);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static GraphObservation ProduceThrowingOwnerGraph()
    {
        var owner = new LogicalFirstDecorator();
        var child = new CoercingChild();
        owner.SetValue(CoercingChild.ProbeProperty, InheritedValue);
        owner.PreOwn(child);
        child.CoerceValue(CoercingChild.ProbeProperty);
        var materialized = (int)child.GetValue(CoercingChild.ProbeProperty) == InheritedValue;
        var first = new InvalidOperationException("standalone-physical-coercion");
        child.PendingFailure = first;
        Exception? observed = null;
        try
        {
            owner.Child = child;
        }
        catch (Exception exception)
        {
            observed = exception;
        }

        var committed = materialized && ReferenceEquals(observed, first) && child.HasConsumedFailure() &&
            ReferenceEquals(owner.Child, child) && ReferenceEquals(child.Parent, owner) && ReferenceEquals(VisualTreeHelper.GetParent(child), owner);
        return new(new(owner), new(child), committed);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool CollectUntilReleased(params WeakReference[] references)
    {
        for (var attempt = 0; attempt < CollectionAttempts; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var alive = false;
            foreach (var reference in references)
            {
                alive |= reference.IsAlive;
            }

            if (!alive)
            {
                return true;
            }
        }

        return false;
    }

    private sealed record RetiredObservation(Decorator Owner, WeakReference Child, bool Committed);

    private sealed record GraphObservation(WeakReference Owner, WeakReference Child, bool Committed);

    private sealed class LogicalFirstDecorator : Decorator
    {
        private FrameworkElement? _pending;

        protected override IEnumerator LogicalChildren => _pending is null
            ? Array.Empty<object>().GetEnumerator()
            : new object[] { _pending }.GetEnumerator();

        internal void PreOwn(FrameworkElement child)
        {
            _pending = child;
            AddLogicalChild(child);
        }
    }

    private sealed class CoercingChild : FrameworkElement
    {
        internal static readonly DependencyProperty ProbeProperty = DependencyProperty.RegisterAttached(
            "LifetimeInheritedProbe",
            typeof(int),
            typeof(CoercingChild),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.Inherits) { CoerceValueCallback = Coerce });

        internal Exception? PendingFailure { get; set; }

        internal bool HasConsumedFailure() => PendingFailure is null;

        private static object Coerce(DependencyObject target, object value)
        {
            if (target is CoercingChild { PendingFailure: { } failure } child)
            {
                child.PendingFailure = null;
                throw failure;
            }

            return value;
        }
    }
}
