// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks RPF copy publication, modifier origins and active-ancestor cycle safety.</summary>
public sealed partial class FreezableTests
{
    /// <summary>RPF cycle safety maps an active ancestor when an override invokes a copy core directly.</summary>
    /// <param name="kind">The protected copy hook.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaseCopy)]
    [Arguments(CurrentCopy)]
    [Arguments(FrozenBaseCopy)]
    [Arguments(FrozenCurrentCopy)]
    public async Task DirectCopyCorePreservesActiveAncestorCycleSafety(string kind)
    {
        var source = new GraphNode();
        var child = new GraphNode { Value = DistinctChildValue, First = source };
        source.First = child;
        var copy = new GraphNode();

        copy.CopyCoreFrom(source, kind);

        var copiedChild = copy.First;
        var observations = (
            ReferenceEquals(copiedChild, child),
            ReferenceEquals(copiedChild!.First, copy),
            copiedChild.Value,
            source.IsFrozen,
            copy.IsFrozen);
        await Assert.That(observations).IsEqualTo((false, true, DistinctChildValue, false, false));
    }

    /// <summary>RPF observation initializes a modifier origin for current copies without explicit value invalidation.</summary>
    /// <param name="freezeCopy">Whether the current-value copy is frozen.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObservedModifierRetainsOriginInCurrentCopyWithoutInvalidation(bool freezeCopy)
    {
        var source = new ModifierNode();
        source.EnableObservedModifier();
        var current = freezeCopy ? source.GetCurrentValueAsFrozen() : source.CloneCurrentValue();
        var original = source.Clone();
        var observations = (
            ReferenceEquals(source.ReadLocalValue(ModifierNode.ValueProperty), DependencyProperty.UnsetValue),
            current.ReadLocalValue(ModifierNode.ValueProperty),
            ReferenceEquals(original.ReadLocalValue(ModifierNode.ValueProperty), DependencyProperty.UnsetValue),
            current.IsFrozen);

        await Assert.That(observations).IsEqualTo((true, (object)0, true, freezeCopy));
    }

    /// <summary>RPF frozen publication preserves earlier cursors while admitting a pending entry for foreign-thread copies.</summary>
    /// <param name="currentValues">Whether the foreign thread snapshots current values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenCloneCursorIncludesAdmittedCompletionWithoutChangingEarlierCursor(bool currentValues)
    {
        const int acceptedValue = 17;
        const string tail = "tail";
        const int completedCount = 2;
        var source = new FreezingCloneOwner();
        source.SetValue(FreezingCloneOwner.TailProperty, tail);
        DependencyObject.CloneEntryCursor frozenCursor = default;
        source.Callback = () =>
        {
            source.Freeze();
            frozenCursor = source.CaptureCloneEntries();
        };

        source.SetValue(FreezingCloneOwner.ValueProperty, acceptedValue);
        var completedCursor = source.CaptureCloneEntries();
        var observed = RunOnNewThread(() =>
        {
            var copy = currentValues ? source.CloneCurrentValue() : source.Clone();
            return (copy.GetValue(FreezingCloneOwner.ValueProperty), copy.GetValue(FreezingCloneOwner.TailProperty), copy.IsFrozen);
        });

        await Assert.That(source.IsFrozen).IsTrue();
        await Assert.That(frozenCursor.Count).IsEqualTo(1);
        await Assert.That(frozenCursor.GetEntry(0).Property).IsSameReferenceAs(FreezingCloneOwner.TailProperty);
        await Assert.That(completedCursor.Count).IsEqualTo(completedCount);
        await Assert.That(completedCursor.GetEntry(0).Property).IsSameReferenceAs(FreezingCloneOwner.ValueProperty);
        await Assert.That(completedCursor.GetEntry(1).Property).IsSameReferenceAs(FreezingCloneOwner.TailProperty);
        await Assert.That(observed).IsEqualTo(((object)acceptedValue, (object)tail, false));
    }

    /// <summary>RPF publication binds a foreign copy's cursor and values to one frozen snapshot across an admitted completion.</summary>
    /// <param name="currentValues">Whether the foreign copy snapshots current values.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FrozenCloneKeepsCapturedSlotsWhileAdmittedWriteInsertsEarlierEntry(bool currentValues)
    {
        var observed = ObserveFrozenCopyDuringAdmittedCompletion(currentValues);

        await Assert.That(observed.SourceValue).IsEqualTo(AssignedReadonly);
        await Assert.That(observed.CopiedValue).IsEqualTo(0);
        await Assert.That(observed.Tail).IsEqualTo(nameof(FreezingCloneOwner.TailProperty));
        await Assert.That(observed.ChildCopied).IsTrue();
        await Assert.That(observed.FrozenSource).IsTrue();
    }

    /// <summary>Pauses a foreign copy after cursor capture until an admitted earlier insertion has completed.</summary>
    /// <param name="currentValues">Whether the foreign copy reads current values.</param>
    /// <returns>The completed source and copy observations.</returns>
    private static (object? SourceValue, object? CopiedValue, object? Tail, bool ChildCopied, bool FrozenSource)
        ObserveFrozenCopyDuringAdmittedCompletion(bool currentValues)
    {
        using var childEntered = new ManualResetEventSlim();
        using var continueCopy = new ManualResetEventSlim();
        var source = new FreezingCloneOwner();
        var child = new BlockingCopyChild
        {
            OnCreate = () =>
            {
                childEntered.Set();
                WaitForCopySignal(continueCopy, "The admitted source write did not release the frozen copy.");
            },
        };
        source.SetValue(FreezingCloneOwner.ChildProperty, child);
        source.SetValue(FreezingCloneOwner.TailProperty, nameof(FreezingCloneOwner.TailProperty));
        (object? SourceValue, object? CopiedValue, object? Tail, bool ChildCopied, bool FrozenSource) observed = default;
        Exception? failure = null;
        var started = false;
        var worker = new Thread(() =>
        {
            try
            {
                observed = ObserveForeignFrozenCopy(source, child, currentValues);
            }
            catch (Exception exception)
            {
                failure = exception;
                childEntered.Set();
            }
        }) { IsBackground = true };
        source.Callback = () =>
        {
            source.Freeze();
            worker.Start();
            started = true;
            WaitForCopySignal(childEntered, "The foreign copy did not reach its first child.");
        };
        var joined = false;
        try
        {
            source.SetValue(FreezingCloneOwner.ValueProperty, AssignedReadonly);
        }
        finally
        {
            continueCopy.Set();
            joined = !started || worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        }

        if (!joined)
        {
            throw new TimeoutException("The foreign frozen copy did not finish.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return observed;
    }

    /// <summary>Reads each mutable copy value on its creating thread.</summary>
    /// <param name="source">The frozen source.</param>
    /// <param name="child">The original frozen child.</param>
    /// <param name="currentValues">Whether the copy reads current values.</param>
    /// <returns>Immutable source and copy observations.</returns>
    private static (object? SourceValue, object? CopiedValue, object? Tail, bool ChildCopied, bool FrozenSource)
        ObserveForeignFrozenCopy(FreezingCloneOwner source, BlockingCopyChild child, bool currentValues)
    {
        var copy = currentValues ? source.CloneCurrentValue() : source.Clone();
        var copiedChild = copy.GetValue(FreezingCloneOwner.ChildProperty);
        return (
            source.GetValue(FreezingCloneOwner.ValueProperty),
            copy.GetValue(FreezingCloneOwner.ValueProperty),
            copy.GetValue(FreezingCloneOwner.TailProperty),
            copiedChild is BlockingCopyChild && !ReferenceEquals(copiedChild, child),
            source.IsFrozen);
    }

    /// <summary>Waits for a deterministic copy synchronization point.</summary>
    /// <param name="signal">The expected signal.</param>
    /// <param name="message">The failure identifying the missing operation.</param>
    private static void WaitForCopySignal(ManualResetEventSlim signal, string message)
    {
        if (signal.Wait(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException(message);
    }

    /// <summary>Freezes during an admitted coercion before its earlier-registered entry is accepted.</summary>
    private sealed class FreezingCloneOwner : Freezable
    {
        /// <summary>The pending entry inserted before the already frozen tail.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            "PendingCloneValue",
            typeof(int),
            typeof(FreezingCloneOwner),
            new(0, null, static (owner, value) => ((FreezingCloneOwner)owner).Coerce(value)));

        /// <summary>The child copied before the original frozen tail.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.Register("FrozenCloneChild", typeof(BlockingCopyChild), typeof(FreezingCloneOwner));

        /// <summary>The existing entry retained by the frozen cursor.</summary>
        internal static readonly DependencyProperty TailProperty = DependencyProperty.Register("FrozenCloneTail", typeof(string), typeof(FreezingCloneOwner));

        /// <summary>Gets or sets the one-shot callback before the pending value is accepted.</summary>
        internal Action? Callback { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezingCloneOwner();

        /// <summary>Publishes the frozen snapshot once, then accepts the original candidate.</summary>
        /// <param name="value">The pending candidate.</param>
        /// <returns>The unchanged candidate.</returns>
        private object? Coerce(object? value)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return value;
        }
    }

    /// <summary>Pauses a mutable copy of an already frozen child at a controlled synchronization point.</summary>
    private sealed class BlockingCopyChild : Freezable
    {
        /// <summary>Gets or sets the copy-creation synchronization callback.</summary>
        internal Action? OnCreate { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore()
        {
            OnCreate?.Invoke();
            return new BlockingCopyChild();
        }
    }
}
