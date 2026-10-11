// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Reflection;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks retained protected collection-view metadata and functional aliases.</summary>
public sealed class CollectionViewLegacyChangesTests
{
    /// <summary>Names the internal policy propagation entry point.</summary>
    private const string SetAllowance = "SetAllowsCrossThreadChanges";

    /// <summary>Checks canonical visibility, virtual dispatch and obsolete messages.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyMembersMatchCanonicalShape()
    {
        var clear = Method("ClearChangeLog");
        var begin = Method("OnBeginChangeLogging");
        var outside = typeof(CollectionView).GetProperty("UpdatedOutsideDispatcher", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await Assert.That(clear.IsFamily).IsTrue();
        await Assert.That(clear.IsVirtual).IsFalse();
        await Assert.That(clear.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(clear.GetParameters().Length).IsEqualTo(0);
        await Assert.That(clear.GetCustomAttribute<ObsoleteAttribute>()?.Message).IsEqualTo("Replaced by ClearPendingChanges");
        await Assert.That(begin.IsFamily).IsTrue();
        await Assert.That(begin.IsVirtual).IsTrue();
        await Assert.That(begin.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(begin.GetParameters().Length).IsEqualTo(1);
        await Assert.That(begin.GetParameters()[0].ParameterType).IsEqualTo(typeof(NotifyCollectionChangedEventArgs));
        await Assert.That(begin.GetCustomAttribute<ObsoleteAttribute>()?.Message).IsEqualTo("Replaced by OnAllowsCrossThreadChangesChanged");
        await Assert.That(outside.GetMethod!.IsFamily).IsTrue();
        await Assert.That(outside.GetCustomAttribute<ObsoleteAttribute>()).IsNull();
    }

    /// <summary>The clear alias revokes queued worker notifications before owner replay.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearChangeLogRevokesWorkerNotification()
    {
        var view = new QueueProbe(new ArrayList());
        _ = Method(SetAllowance).Invoke(view, [true]);
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                view.Notify();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        worker.Join();
        _ = Method("ClearChangeLog").Invoke(view, null);
        view.Dispatcher.Pump();
        view.DetachFromSourceCollection();
        await Assert.That((object?)failure).IsNull();
        await Assert.That(view.Processed).IsEqualTo(0);
    }

    /// <summary>The retained property tracks allowance and the old hook accepts an unused null argument.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LegacyFlagAndInertHookRetainCanonicalBehavior()
    {
        var view = new QueueProbe(new ArrayList());
        var outside = typeof(CollectionView).GetProperty("UpdatedOutsideDispatcher", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var initial = (bool)outside.GetValue(view)!;
        _ = Method(SetAllowance).Invoke(view, [true]);
        var enabled = (bool)outside.GetValue(view)!;
        _ = Method("OnBeginChangeLogging").Invoke(view, [null]);
        _ = Method(SetAllowance).Invoke(view, [false]);
        var disabled = (bool)outside.GetValue(view)!;
        view.DetachFromSourceCollection();
        await Assert.That(initial).IsFalse();
        await Assert.That(enabled).IsTrue();
        await Assert.That(disabled).IsFalse();
        await Assert.That(view.Processed).IsEqualTo(0);
    }

    /// <summary>Resolves a retained or internal collection-view method.</summary>
    /// <param name="name">The method name.</param>
    /// <returns>The matching method.</returns>
    private static MethodInfo Method(string name) => typeof(CollectionView).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Counts processed source notifications independently of a live source.</summary>
    /// <param name="source">The source collection.</param>
    private sealed class QueueProbe(IEnumerable source) : CollectionView(source)
    {
        /// <summary>Gets the processed notification count.</summary>
        internal int Processed { get; private set; }

        /// <summary>Supplies a positioned source notification.</summary>
        internal void Notify() => OnCollectionChanged(SourceCollection, new(NotifyCollectionChangedAction.Add, "queued", 0));

        /// <inheritdoc/>
        protected override void ProcessCollectionChanged(NotifyCollectionChangedEventArgs args) => Processed++;
    }
}
