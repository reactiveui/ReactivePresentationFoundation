// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks observer lifetime and immutable publication during a reactive callback.</summary>
[NotInParallel]
public sealed class FreezableRetentionTests
{
    /// <summary>Identifies the effective value preserved by freezing and current-value cloning.</summary>
    private const int FrozenValue = 5;

    /// <summary>Bounds foreign-thread snapshot completion.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>The static child freeze helper has its reference protected-internal shape without exposing dispatcher detachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeAndDispatcherHelperVisibilityMatchesReference()
    {
        var freeze = typeof(Freezable).GetMethod(
            nameof(Freezable.Freeze),
            BindingFlags.Static | BindingFlags.NonPublic,
            null,
            [typeof(Freezable), typeof(bool)],
            null);
        var detach = typeof(DispatcherObject).GetMethod("DetachFromDispatcher", BindingFlags.Instance | BindingFlags.NonPublic);
        var freezeProtectedInternal = freeze is { IsFamilyOrAssembly: true, IsStatic: true };
        var detachInternal = detach is { IsAssembly: true, IsFamilyOrAssembly: false };
        await Assert.That(freezeProtectedInternal).IsTrue();
        await Assert.That(detachInternal).IsTrue();
    }

    /// <summary>A frozen resource releases an active observer capture even while its subscription remains alive.</summary>
    /// <param name="observeValues">Whether to subscribe to values instead of changes.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FreezeReleasesActiveObserverCapture(bool observeValues)
    {
        var node = new RetentionNode { Value = FrozenValue };
        var capture = AttachCapturedOwner(node, observeValues);
        CollectOwners();
        var retainedBefore = IsAlive(capture.Owner);
        node.Freeze();
        CollectOwners();
        var collectedAfter = !IsAlive(capture.Owner);
        var snapshot = ReadForeign(node);
        capture.Subscription.Dispose();
        capture.Subscription.Dispose();
        GC.KeepAlive(capture.Subscription);
        GC.KeepAlive(node);
        await Assert.That(retainedBefore).IsTrue();
        await Assert.That(collectedAfter).IsTrue();
        await Assert.That(snapshot).IsEqualTo(new(FrozenValue, FrozenValue, true));
    }

    /// <summary>Freezing inside OnNext detaches every observer before the original callback throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantFreezePreservesOriginalFailureAndFrozenSnapshot()
    {
        var node = new RetentionNode();
        var expected = new InvalidOperationException("The original change observer failed after freezing.");
        var laterNotifications = 0;
        using var first = node.ObserveChanges(RetentionNode.ValueProperty).Subscribe(
            new CallbackObserver<RPF.Core.ReactivePropertyChange<object?>>(_ =>
            {
                node.Freeze();
                throw expected;
            }));
        using var later = node.ObserveChanges(RetentionNode.ValueProperty).Subscribe(
            new CallbackObserver<RPF.Core.ReactivePropertyChange<object?>>(_ => laterNotifications++));
        var failure = CaptureFailure(() => node.Value = FrozenValue);
        var frozen = node.IsFrozen;
        var detached = node.Dispatcher is null;
        var snapshot = ReadForeign(node);
        var writeFailure = CaptureFailure(() => node.Value = 0);
        var notifications = laterNotifications;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(frozen).IsTrue();
        await Assert.That(detached).IsTrue();
        await Assert.That(snapshot).IsEqualTo(new(FrozenValue, FrozenValue, true));
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Attaches an observer outside the collecting method's strong local lifetimes.</summary>
    /// <param name="node">The live resource.</param>
    /// <param name="observeValues">Whether to include the initial value delivery.</param>
    /// <returns>The captured owner and retained subscription handle.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<object> Owner, IDisposable Subscription) AttachCapturedOwner(RetentionNode node, bool observeValues)
    {
        var owner = new object();
        IDisposable subscription = observeValues
            ? node.ObserveValue(RetentionNode.ValueProperty).Subscribe(new CallbackObserver<object?>(_ => GC.KeepAlive(owner)))
            : node.ObserveChanges(RetentionNode.ValueProperty).Subscribe(
                new CallbackObserver<RPF.Core.ReactivePropertyChange<object?>>(_ => GC.KeepAlive(owner)));
        return (new(owner), subscription);
    }

    /// <summary>Observes a fully published frozen resource and a fresh current-value clone on another thread.</summary>
    /// <param name="node">The frozen resource.</param>
    /// <returns>The completed read snapshot.</returns>
    private static FrozenSnapshot ReadForeign(RetentionNode node)
    {
        FrozenSnapshot? result = null;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                var clone = (RetentionNode)node.CloneCurrentValue();
                result = new(node.Value, clone.Value, node.Dispatcher is null);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            throw new TimeoutException("The frozen observer-retention snapshot did not complete.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Captures failures before asynchronous assertions begin.</summary>
    /// <param name="operation">The observed operation.</param>
    /// <returns>The original exception, or null.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
        }
        catch (Exception exception)
        {
            return exception;
        }

        return null;
    }

    /// <summary>Ends temporary strong references before the caller forces collection.</summary>
    /// <param name="owner">The weak capture.</param>
    /// <returns>Whether the capture remains alive.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsAlive(WeakReference<object> owner) => owner.TryGetTarget(out _);

    /// <summary>Collects observer captures after their allocation helper returned.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies a live frozen resource releases active observer captures.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Captures an owner through its OnNext delegate and rejects terminal callbacks during freeze.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    /// <param name="onNext">The delivery callback.</param>
    private sealed class CallbackObserver<T>(Action<T> onNext) : IObserver<T>
    {
        /// <inheritdoc/>
        public void OnCompleted() => throw new InvalidOperationException("Freezing must release observer references without completing observers.");

        /// <inheritdoc/>
        public void OnError(Exception error) => throw new InvalidOperationException("Freezing must not invoke observer error callbacks.", error);

        /// <inheritdoc/>
        public void OnNext(T value) => onNext(value);
    }

    /// <summary>Provides one concrete dependency property to exercise reactive subscriber ownership.</summary>
    private sealed class RetentionNode : Freezable
    {
        /// <summary>Identifies the effective value used by the retention tests.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(RetentionNode), new(0));

        /// <summary>Gets or sets the guarded dependency-property value.</summary>
        internal int Value { get => (int)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new RetentionNode();
    }

    /// <summary>Contains only thread-independent facts from a completed frozen read.</summary>
    /// <param name="Value">The immutable effective value.</param>
    /// <param name="CloneValue">The current value copied into a fresh mutable instance.</param>
    /// <param name="Detached">Whether dispatcher affinity was released.</param>
    private sealed record FrozenSnapshot(int Value, int CloneValue, bool Detached);
}
