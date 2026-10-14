// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks cloning, immutable publication, descendant notification and weak ownership.</summary>
[NotInParallel]
public sealed class FreezableTests
{
    /// <summary>Names a base-value clone.</summary>
    private const string BaseCopy = "base";

    /// <summary>Names a current-value clone.</summary>
    private const string CurrentCopy = "current";

    /// <summary>Names a frozen base-value clone.</summary>
    private const string FrozenBaseCopy = "frozenBase";

    /// <summary>Names a frozen current-value clone.</summary>
    private const string FrozenCurrentCopy = "frozenCurrent";

    /// <summary>The source value above the fixture's coercion ceiling.</summary>
    private const int RequestedValue = 99;

    /// <summary>The fixture's coercion ceiling.</summary>
    private const int CoercedValue = 10;

    /// <summary>A changed readonly value distinct from the constructor value.</summary>
    private const int AssignedReadonly = 23;

    /// <summary>The constructor's initial readonly value.</summary>
    private const int InitialReadonly = 7;

    /// <summary>The CLR value copied through custom core hooks.</summary>
    private const int ScalarValue = 42;

    /// <summary>A child value distinct from its parent's initial value.</summary>
    private const int DistinctChildValue = 2;

    /// <summary>The replacement value used by editing and failure scenarios.</summary>
    private const int ReplacementValue = 3;

    /// <summary>The child value assigned after failed cloning releases reservations.</summary>
    private const int RecoveredValue = 4;

    /// <summary>The two callbacks caused by an original change and its reentrant replacement.</summary>
    private const int ReentrantNotificationCount = 2;

    /// <summary>Bounds dedicated-thread completion before reading its snapshots.</summary>
    private const int WorkerTimeoutSeconds = 5;

    /// <summary>Mutable copy variants preserve graph cycles and sharing across dependency and CLR fields.</summary>
    /// <param name="kind">The copy variant.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(BaseCopy)]
    [Arguments(CurrentCopy)]
    public async Task CloneGraphPreservesCyclesAndSharedChildren(string kind)
    {
        var source = new GraphNode { Scalar = ScalarValue };
        var child = new GraphNode { Value = 1 };
        source.First = child;
        source.Second = child;
        source.ManualChild = child;
        child.First = source;
        source.AssignReadonly(AssignedReadonly);
        var clone = Copy(source, kind);
        var shared = ReferenceEquals(clone.First, clone.Second) && ReferenceEquals(clone.First, clone.ManualChild);
        var cycle = ReferenceEquals(clone.First!.First, clone);
        var frozen = kind is FrozenBaseCopy or FrozenCurrentCopy;
        var clonedScalar = clone.Scalar;
        var clonedReadonly = clone.ReadonlyValue;
        var clonedFrozen = clone.IsFrozen;
        var childFrozen = clone.First!.IsFrozen;
        var sourceFrozen = source.IsFrozen;
        var sameRoot = ReferenceEquals(clone, source);
        var sameChild = ReferenceEquals(clone.First, child);
        await Assert.That(sameRoot).IsFalse();
        await Assert.That(sameChild).IsFalse();
        await Assert.That(shared).IsTrue();
        await Assert.That(cycle).IsTrue();
        await Assert.That(clonedScalar).IsEqualTo(ScalarValue);
        await Assert.That(clonedReadonly).IsEqualTo(InitialReadonly);
        await Assert.That(clonedFrozen).IsEqualTo(frozen);
        await Assert.That(childFrozen).IsEqualTo(frozen);
        await Assert.That(sourceFrozen).IsFalse();
    }

    /// <summary>Unmodified unread or observed metadata defaults do not become local values in current clones.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentClonesDoNotPromoteUnmodifiedDefaults()
    {
        var source = new GraphNode();
        _ = source.Value;
        _ = source.ObserveValue(GraphNode.ValueProperty);
        var current = (GraphNode)source.CloneCurrentValue();
        var frozenCurrent = (GraphNode)source.GetCurrentValueAsFrozen();
        var values = (
            ReferenceEquals(current.ReadLocalValue(GraphNode.ValueProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(current.ReadLocalValue(GraphNode.FirstProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(frozenCurrent.ReadLocalValue(GraphNode.ValueProperty), DependencyProperty.UnsetValue),
            ReferenceEquals(source.ReadLocalValue(GraphNode.ValueProperty), DependencyProperty.UnsetValue));
        await Assert.That(values).IsEqualTo((true, true, true, true));
    }

    /// <summary>An actual modifier origin remains explicit in a current clone even when its value equals the default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CurrentClonePreservesModifierOriginAtDefaultValue()
    {
        var source = new ModifierNode();
        source.EnableModifier();
        var current = (ModifierNode)source.CloneCurrentValue();
        var original = (ModifierNode)source.Clone();
        var snapshot = (
            ReferenceEquals(source.ReadLocalValue(ModifierNode.ValueProperty), DependencyProperty.UnsetValue),
            current.ReadLocalValue(ModifierNode.ValueProperty),
            ReferenceEquals(original.ReadLocalValue(ModifierNode.ValueProperty), DependencyProperty.UnsetValue));
        await Assert.That(snapshot.Item1).IsTrue();
        await Assert.That(snapshot.Item2).IsEqualTo(0);
        await Assert.That(snapshot.Item3).IsTrue();
    }

    /// <summary>Base copies use requested local values while current copies snapshot coercion results.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneVariantsDistinguishBaseAndCoercedCurrentValues()
    {
        var source = new GraphNode { Value = RequestedValue };
        var baseCopy = (GraphNode)source.Clone();
        var currentCopy = (GraphNode)source.CloneCurrentValue();
        var frozenBase = (GraphNode)source.GetAsFrozen();
        var frozenCurrent = (GraphNode)source.GetCurrentValueAsFrozen();
        var baseValue = LocalValue(baseCopy, GraphNode.ValueProperty);
        var currentValue = LocalValue(currentCopy, GraphNode.ValueProperty);
        var frozenBaseValue = LocalValue(frozenBase, GraphNode.ValueProperty);
        var frozenCurrentValue = LocalValue(frozenCurrent, GraphNode.ValueProperty);
        var originalCurrent = source.Value;
        var originalBase = LocalValue(source, GraphNode.ValueProperty);
        await Assert.That(baseValue).IsEqualTo(RequestedValue);
        await Assert.That(currentValue).IsEqualTo(CoercedValue);
        await Assert.That(frozenBaseValue).IsEqualTo(RequestedValue);
        await Assert.That(frozenCurrentValue).IsEqualTo(CoercedValue);
        await Assert.That(originalCurrent).IsEqualTo(CoercedValue);
        await Assert.That(originalBase).IsEqualTo(RequestedValue);
    }

    /// <summary>Frozen-copy variants reuse frozen children, while mutable clones deeply copy them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenCopiesShareOnlyAlreadyFrozenChildren()
    {
        var immutable = new GraphNode { Value = 1 };
        immutable.Freeze();
        var source = new GraphNode { First = immutable, Second = new() { Value = DistinctChildValue } };
        var mutable = (GraphNode)source.Clone();
        var frozen = (GraphNode)source.GetAsFrozen();
        var mutableChild = mutable.First;
        var childMutable = !mutableChild!.IsFrozen;
        var sourceChild = source.Second;
        await Assert.That(ReferenceEquals(mutableChild, immutable)).IsFalse();
        await Assert.That(childMutable).IsTrue();
        await Assert.That(frozen.First).IsSameReferenceAs(immutable);
        await Assert.That(ReferenceEquals(frozen.Second, sourceChild)).IsFalse();
        await Assert.That(frozen.Second!.IsFrozen).IsTrue();
        await Assert.That(immutable.GetAsFrozen()).IsSameReferenceAs(immutable);
    }

    /// <summary>Frozen base copies honor source eligibility while frozen current copies can snapshot eligible current state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenBaseCopyHonorsSourceFreezeVeto()
    {
        var source = new GraphNode { Value = 1, FreezeBehavior = static _ => false };
        var failure = CaptureFailure(() => _ = source.GetAsFrozen());
        var current = (GraphNode)source.GetCurrentValueAsFrozen();
        var value = current.Value;
        var sourceFrozen = source.IsFrozen;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(current.IsFrozen).IsTrue();
        await Assert.That(value).IsEqualTo(1);
        await Assert.That(sourceFrozen).IsFalse();
    }

    /// <summary>Checking vetoes leave graphs mutable; later preparation failures may retain documented frozen children.</summary>
    /// <param name="throwDuringPreparation">Whether preparation throws instead of checking veto.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedFreezePreservesDocumentedPhaseSemantics(bool throwDuringPreparation)
    {
        var root = new GraphNode { First = new(), Second = new() };
        var expected = new InvalidOperationException("Freeze preparation failed.");
        root.Second!.FreezeBehavior = checking => throwDuringPreparation && (checking || ThrowPreparation(expected));
        var canFreeze = root.CanFreeze;
        var failure = CaptureFailure(root.Freeze);
        var rootMutable = !root.IsFrozen;
        var firstFrozen = root.First!.IsFrozen;
        var lastMutable = !root.Second!.IsFrozen;
        root.Value = 1;
        if (!firstFrozen)
        {
            root.First!.Value = DistinctChildValue;
        }

        root.Second!.Value = ReplacementValue;
        var recovered = (root.Value, root.Second!.Value);
        await Assert.That(canFreeze).IsEqualTo(throwDuringPreparation);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(rootMutable).IsTrue();
        await Assert.That(lastMutable).IsTrue();
        await Assert.That(firstFrozen).IsEqualTo(throwDuringPreparation);
        await Assert.That(recovered).IsEqualTo((1, ReplacementValue));
        if (!throwDuringPreparation)
        {
            return;
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
    }

    /// <summary>A protected child freeze immediately exposes immutable state even when the parent later vetoes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProtectedChildFreezeIsImmediateBeforeLaterParentVeto()
    {
        var child = new GraphNode { Value = 1 };
        var parent = new FreezeProbe { Child = child };
        var canFreeze = parent.CanFreeze;
        var failure = CaptureFailure(parent.Freeze);
        var childFrozen = child.IsFrozen;
        var parentFrozen = parent.IsFrozen;
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(parent.ObservedChildFrozen).IsTrue();
        await Assert.That(parent.ObservedChildDetached).IsTrue();
        await Assert.That(parent.ObservedWriteRejected).IsTrue();
        await Assert.That(childFrozen).IsTrue();
        await Assert.That(parentFrozen).IsFalse();
    }

    /// <summary>Cyclic forward graphs remain clonable but are explicitly ineligible for freezing in this bounded implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CyclicGraphsRejectFreezeWithoutFalseSuccess()
    {
        var root = new GraphNode();
        var child = new GraphNode();
        root.First = child;
        child.First = root;
        var canFreeze = root.CanFreeze;
        var failure = CaptureFailure(root.Freeze);
        var frozenCopyFailure = CaptureFailure(() => _ = root.GetAsFrozen());
        var currentFrozenCopyFailure = CaptureFailure(() => _ = root.GetCurrentValueAsFrozen());
        var flags = (root.IsFrozen, child.IsFrozen);
        root.Value = 1;
        var recovered = root.Value;
        await Assert.That(canFreeze).IsFalse();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(frozenCopyFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(currentFrozenCopyFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(flags).IsEqualTo((false, false));
        await Assert.That(recovered).IsEqualTo(1);
    }

    /// <summary>A hook cannot mutate a reserved sibling or partially freeze it during feasibility checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantFreezeMutationIsRejectedAndReservationsAreReleased()
    {
        var root = new GraphNode { First = new(), Second = new() };
        root.First!.FreezeBehavior = _ =>
        {
            root.Second!.Value = 1;
            return true;
        };
        var failure = CaptureFailure(() => _ = root.CanFreeze);
        var siblingValue = root.Second!.Value;
        root.First!.FreezeBehavior = null;
        root.Second!.Value = DistinctChildValue;
        var recovered = root.CanFreeze;
        var finalValue = root.Second!.Value;
        var rootFrozen = root.IsFrozen;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(siblingValue).IsEqualTo(0);
        await Assert.That(rootFrozen).IsFalse();
        await Assert.That(recovered).IsTrue();
        await Assert.That(finalValue).IsEqualTo(DistinctChildValue);
    }

    /// <summary>Clone callbacks cannot mutate source nodes; failed copies release source reservations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneFailureLeavesSourceGraphUnchangedAndWritable()
    {
        var source = new GraphNode { Value = 1, First = new() { Value = DistinctChildValue } };
        source.CopyCallback = _ => source.First!.Value = ReplacementValue;
        var failure = CaptureFailure(() => _ = source.Clone());
        var retained = source.First!.Value;
        source.CopyCallback = null;
        source.First!.Value = RecoveredValue;
        var values = (source.Value, source.First!.Value, source.IsFrozen);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsEqualTo(DistinctChildValue);
        await Assert.That(values).IsEqualTo((1, RecoveredValue, false));
    }

    /// <summary>Hidden precedence-layer children and readonly child values still belong to the freeze graph.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeIncludesHiddenLayerAndReadonlyChildren()
    {
        var root = new GraphNode();
        var hidden = new GraphNode();
        var current = new GraphNode();
        var readonlyChild = new GraphNode();
        root.SetStyledChild(hidden);
        root.First = current;
        root.AssignReadonlyChild(readonlyChild);
        root.Freeze();
        await Assert.That(root.First).IsSameReferenceAs(current);
        await Assert.That(hidden.IsFrozen).IsTrue();
        await Assert.That(current.IsFrozen).IsTrue();
        await Assert.That(readonlyChild.IsFrozen).IsTrue();
        await Assert.That(CaptureFailure(() => root.ClearStyledChild())).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Applicable metadata defaults freeze even when the owner never requested their value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeSnapshotsPreviouslyUnreadMetadataChildren()
    {
        var root = new DefaultNode();
        var metadataChild = DefaultNode.DefaultChildProperty.DefaultMetadata.DefaultValue;
        root.Freeze();
        var read = RunOnNewThread(() => (GraphNode)root.GetValue(DefaultNode.DefaultChildProperty)!);
        await Assert.That(read).IsSameReferenceAs(metadataChild);
        await Assert.That(read.IsFrozen).IsTrue();
        await Assert.That(root.IsFrozen).IsTrue();
    }

    /// <summary>Frozen snapshots support foreign reads and copying while every mutation route rejects writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGraphReadsAcrossThreadsAndRejectsAllWrites()
    {
        var root = new GraphNode { Value = 1, Scalar = ScalarValue, First = new() { Value = DistinctChildValue } };
        root.SetTemplateValue(GraphNode.ValueProperty, ReplacementValue);
        var mutableFailure = RunOnNewThread(() => CaptureFailure(() => _ = root.Value));
        root.Freeze();
        var observed = RunOnNewThread(() => ObserveFrozen(root));
        var ownerFailures = CountRejectedWrites(root);
        await Assert.That(mutableFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(observed.Value).IsEqualTo(1);
        await Assert.That(observed.Scalar).IsEqualTo(ScalarValue);
        await Assert.That(observed.ChildValue).IsEqualTo(DistinctChildValue);
        await Assert.That(observed.ReadonlyValue).IsEqualTo(InitialReadonly);
        await Assert.That(observed.CanAccess).IsTrue();
        await Assert.That(observed.DispatcherDetached).IsTrue();
        await Assert.That(observed.CanFreeze).IsTrue();
        await Assert.That(observed.CloneIsMutable).IsTrue();
        await Assert.That(observed.RejectedWrites).IsEqualTo(WriteAttempts(root).Length);
        await Assert.That(ownerFailures).IsEqualTo(WriteAttempts(root).Length);
        await Assert.That(root.Value).IsEqualTo(1);
        await Assert.That(root.Scalar).IsEqualTo(ScalarValue);
    }

    /// <summary>Observables created before freezing reject new subscriptions before delivering any observer callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CachedObservablesRejectSubscriptionAfterFreeze()
    {
        var root = new GraphNode();
        var values = root.ObserveValue(GraphNode.ValueProperty);
        var changes = root.ObserveChanges(GraphNode.ValueProperty);
        var valueObserver = new ObserverProbe<object?>();
        var changeObserver = new ObserverProbe<RPF.Core.ReactivePropertyChange<object?>>();
        root.Freeze();
        var valueFailure = CaptureFailure(() => values.Subscribe(valueObserver));
        var changeFailure = CaptureFailure(() => changes.Subscribe(changeObserver));
        var foreignFailure = RunOnNewThread(() => CaptureFailure(() => values.Subscribe(valueObserver)));
        var notifications = valueObserver.Notifications + changeObserver.Notifications;
        await Assert.That(valueFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(changeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(foreignFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Foreign mutable children fail before a local value or ownership edge is installed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableForeignChildrenAreRejectedBeforeAssignment()
    {
        var foreign = RunOnNewThread(static () => new GraphNode());
        var root = new GraphNode();
        var failure = CaptureFailure(() => root.First = foreign);
        var retainedChild = root.First;
        var hasLocal = root.HasLocalValue(GraphNode.FirstProperty);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retainedChild).IsNull();
        await Assert.That(hasLocal).IsFalse();
    }

    /// <summary>Shared and cyclic owner graphs notify each owner once, continue after failures, and preserve the first error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescendantChangesDrainCyclicOwnerGraphAndKeepFirstFailure()
    {
        var child = new GraphNode();
        var root = new GraphNode { First = child, Second = child, ManualChild = child };
        child.First = root;
        var first = new InvalidOperationException("First child notification failed.");
        var later = new InvalidOperationException("Later owner notification failed.");
        var completedChild = 0;
        var completedOwner = 0;
        child.Changed += (_, _) => throw first;
        child.Changed += (_, _) => completedChild++;
        root.Changed += (_, _) =>
        {
            completedOwner++;
            throw later;
        };
        var failure = CaptureFailure(() => child.Value = 1);
        var committedValue = child.Value;
        await Assert.That(failure).IsSameReferenceAs(first);
        await Assert.That(committedValue).IsEqualTo(1);
        await Assert.That(completedChild).IsEqualTo(1);
        await Assert.That(completedOwner).IsEqualTo(1);
    }

    /// <summary>A failed metadata/class callback cannot skip committed descendant notifications or replace its first failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EarlierPropertyFailureStillPublishesCommittedGraphChange()
    {
        var child = new GraphNode();
        var root = new GraphNode { First = child };
        var expected = new InvalidOperationException("The property hook failed first.");
        child.CopyCallback = _ => throw expected;
        var ownerNotifications = 0;
        root.Changed += (_, _) => ownerNotifications++;
        child.Changed += static (_, _) => throw new InvalidOperationException("Changed failed later.");
        var failure = CaptureFailure(() => child.Value = 1);
        var committedValue = child.Value;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(committedValue).IsEqualTo(1);
        await Assert.That(ownerNotifications).IsEqualTo(1);
    }

    /// <summary>Ordinary dependency-property owners receive real metadata notification for descendant changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryOwnerReceivesSubPropertyChangesAfterChildFailure()
    {
        var child = new GraphNode();
        var owner = new DependencyOwner { Child = child };
        owner.ResetNotifications();
        var expected = new InvalidOperationException("The child failed before owner metadata.");
        child.Changed += (_, _) => throw expected;
        owner.Failure = new InvalidOperationException("Owner metadata failed later.");
        var failure = CaptureFailure(() => child.Value = 1);
        var notifications = owner.Notifications;
        var sameValue = owner.SameValueNotification;
        var currentValue = child.Value;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(notifications).IsEqualTo(1);
        await Assert.That(sameValue).IsTrue();
        await Assert.That(currentValue).IsEqualTo(1);
    }

    /// <summary>A bounded reentrant mutation starts its own notification graph without corrupting the outer traversal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedCallbackCanReenterAndReplaceOwnedChild()
    {
        var oldChild = new GraphNode();
        var newChild = new GraphNode();
        var root = new GraphNode { First = oldChild };
        var notifications = 0;
        root.Changed += (_, _) =>
        {
            notifications++;
            if (!ReferenceEquals(root.First, oldChild))
            {
                return;
            }

            root.First = newChild;
        };
        oldChild.Value = 1;
        var afterReplacement = notifications;
        oldChild.Value = DistinctChildValue;
        var afterOldMutation = notifications;
        newChild.Value = ReplacementValue;
        var retained = root.First;
        await Assert.That(afterReplacement).IsEqualTo(ReentrantNotificationCount);
        await Assert.That(afterOldMutation).IsEqualTo(afterReplacement);
        await Assert.That(notifications).IsEqualTo(afterReplacement + 1);
        await Assert.That(retained).IsSameReferenceAs(newChild);
    }

    /// <summary>Weak reverse context links do not retain abandoned owners of a live shared child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiveChildDoesNotRetainAbandonedOwner()
    {
        var child = new GraphNode();
        var abandoned = AttachAbandonedOwner(child);
        CollectOwners();
        var collected = !abandoned.TryGetTarget(out _);
        var context = GetContext(child);
        child.Value = 1;
        GC.KeepAlive(child);
        await Assert.That(collected).IsTrue();
        await Assert.That(context).IsNull();
    }

    /// <summary>Repeated discarded owners leave a bounded weak-link list after the next live mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RepeatedAbandonedOwnersArePrunedOnMutation()
    {
        const int OwnerCount = 64;
        var child = new GraphNode();
        var abandoned = new List<WeakReference<GraphNode>>();
        for (var index = 0; index < OwnerCount; index++)
        {
            abandoned.Add(AttachAbandonedOwner(child));
        }

        CollectOwners();
        var collected = abandoned.TrueForAll(static owner => !owner.TryGetTarget(out _));
        var live = new GraphNode { First = child };
        child.Value = 1;
        var links = typeof(Freezable).GetField("_owners", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(child);
        var retained = ((System.Collections.ICollection)links!).Count;
        var context = GetContext(child);
        live.First = null;
        child.Value = DistinctChildValue;
        var afterDetach = ((System.Collections.ICollection)links).Count;
        GC.KeepAlive(child);
        await Assert.That(collected).IsTrue();
        await Assert.That(retained).IsEqualTo(1);
        await Assert.That(context).IsSameReferenceAs(live);
        await Assert.That(afterDetach).IsEqualTo(0);
    }

    /// <summary>Multiple properties on one owner share a context; multiple owners make the context ambiguous.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InheritanceContextTracksOwnerIdentityAndDetachment()
    {
        var child = new GraphNode();
        var first = new GraphNode { First = child, Second = child };
        var unique = GetContext(child);
        var second = new GraphNode { First = child };
        var ambiguous = GetContext(child);
        first.First = null;
        first.Second = null;
        var remaining = GetContext(child);
        second.First = null;
        var detached = GetContext(child);
        await Assert.That(unique).IsSameReferenceAs(first);
        await Assert.That(ambiguous).IsNull();
        await Assert.That(remaining).IsSameReferenceAs(second);
        await Assert.That(detached).IsNull();
    }

    /// <summary>A mutable ordinary dependency object cannot be published as an immutable child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MutableNonFreezableDependencyObjectVetoesFreeze()
    {
        var root = new GraphNode { Payload = new() };
        var canFreeze = root.CanFreeze;
        var failure = CaptureFailure(root.Freeze);
        await Assert.That(canFreeze).IsFalse();
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(root.IsFrozen).IsFalse();
    }

    /// <summary>Shared Freezable defaults are frozen before publication; invalid defaults leave no usable registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataDefaultValidationPublishesOnlyShareableValues()
    {
        var valid = new GraphNode { Value = 1 };
        var property = DependencyProperty.Register("ShareableDefault", typeof(GraphNode), typeof(DefaultOwner), new(valid));
        var invalid = new GraphNode { FreezeBehavior = static _ => false };
        var veto = CaptureFailure(() => _ = DependencyProperty.Register("VetoedDefault", typeof(GraphNode), typeof(DefaultOwner), new(invalid)));
        var ordinary = CaptureFailure(static () => _ = DependencyProperty.Register("AffineDefault", typeof(DependencyObject), typeof(DefaultOwner), new(new DependencyObject())));
        var frozen = valid.IsFrozen;
        var detached = valid.Dispatcher is null;
        var metadataValue = property.DefaultMetadata.DefaultValue;
        var ownerValue = new DefaultOwner().GetValue(property);
        await Assert.That(frozen).IsTrue();
        await Assert.That(detached).IsTrue();
        await Assert.That(metadataValue).IsSameReferenceAs(valid);
        await Assert.That(ownerValue).IsSameReferenceAs(valid);
        await Assert.That(veto).IsTypeOf<ArgumentException>();
        await Assert.That(ordinary).IsTypeOf<ArgumentException>();
    }

    /// <summary>A throwing default freeze cannot replace existing metadata or discard its default value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MetadataOverrideFailureKeepsPriorMetadataIdentity()
    {
        var original = new GraphNode { Value = 1 };
        var property = DependencyProperty.Register("StableDefault", typeof(GraphNode), typeof(DefaultOwner), new(original));
        var before = property.GetMetadata(typeof(DefaultOwner));
        var expected = new InvalidOperationException("The replacement default preparation failed.");
        var replacement = new GraphNode { FreezeBehavior = checking => checking || ThrowPreparation(expected) };
        var failure = CaptureFailure(() => property.OverrideMetadata(typeof(DefaultOwner), new(replacement)));
        var after = property.GetMetadata(typeof(DefaultOwner));
        var replacementFrozen = replacement.IsFrozen;
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(after).IsSameReferenceAs(before);
        await Assert.That(after.DefaultValue).IsSameReferenceAs(original);
        await Assert.That(replacementFrozen).IsFalse();
    }

    /// <summary>An unrelated attached default registered after freezing remains readable when its value is pre-frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LateAttachedFrozenDefaultCanBeReadOnAnotherThread()
    {
        var root = new GraphNode();
        root.Freeze();
        var value = new GraphNode { Scalar = ScalarValue };
        var attached = DependencyProperty.RegisterAttached("LateAttached", typeof(GraphNode), typeof(DefaultOwner), new(value));
        var read = RunOnNewThread(() => root.GetValue(attached));
        var childValue = RunOnNewThread(() => ((GraphNode)read!).Scalar);
        await Assert.That(read).IsSameReferenceAs(value);
        await Assert.That(childValue).IsEqualTo(ScalarValue);
        await Assert.That(value.IsFrozen).IsTrue();
    }

    /// <summary>Freezing clears inactive Changed subscriptions that could otherwise retain an abandoned owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGraphReleasesInactiveChangedHandlerTargets()
    {
        var root = new GraphNode();
        var captured = AttachCapturedOwner(root);
        root.Freeze();
        CollectOwners();
        var collected = !captured.TryGetTarget(out _);
        GC.KeepAlive(root);
        await Assert.That(collected).IsTrue();
    }

    /// <summary>A shareable frozen object does not retain its terminated creator dispatcher.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGraphReleasesCreatorDispatcher()
    {
        var observation = RunOnNewThread(CreateDetachedGraph);
        CollectOwners();
        var collected = !observation.Dispatcher.TryGetTarget(out _);
        var detached = observation.Node.Dispatcher is null;
        var frozenValue = observation.Node.Value;
        GC.KeepAlive(observation.Node);
        await Assert.That(collected).IsTrue();
        await Assert.That(detached).IsTrue();
        await Assert.That(frozenValue).IsEqualTo(1);
    }

    /// <summary>Invokes a requested public copy variant.</summary>
    /// <param name="source">The source object.</param>
    /// <param name="kind">The requested variant.</param>
    /// <returns>The completed typed copy.</returns>
    private static GraphNode Copy(GraphNode source, string kind) => (GraphNode)(kind switch
    {
        BaseCopy => source.Clone(),
        CurrentCopy => source.CloneCurrentValue(),
        FrozenBaseCopy => source.GetAsFrozen(),
        FrozenCurrentCopy => source.GetCurrentValueAsFrozen(),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    });

    /// <summary>Throws a distinct preparation error without adding fixture branch ambiguity.</summary>
    /// <param name="failure">The exact expected failure.</param>
    /// <returns>No value because the preparation fails.</returns>
    private static bool ThrowPreparation(Exception failure) => throw failure;

    /// <summary>Reads authored base storage independently of the public coerced value.</summary>
    /// <param name="node">The captured node.</param>
    /// <param name="property">The property identity.</param>
    /// <returns>The explicit base assignment.</returns>
    private static object? LocalValue(GraphNode node, DependencyProperty property) => node.ReadLocalValue(property);

    /// <summary>Reads the internal weak context without exposing a new public API.</summary>
    /// <param name="node">The child object.</param>
    /// <returns>The unique context owner.</returns>
    private static DependencyObject? GetContext(GraphNode node) =>
        (DependencyObject?)typeof(Freezable).GetProperty("InheritanceContext", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(node);

    /// <summary>Captures frozen values and write rejection entirely on the reading thread.</summary>
    /// <param name="node">The immutable source.</param>
    /// <returns>The captured foreign-thread facts.</returns>
    private static FrozenObservation ObserveFrozen(GraphNode node)
    {
        var clone = node.Clone();
        return new(
            node.Value,
            node.Scalar,
            node.First!.Value,
            node.ReadonlyValue,
            node.CheckAccess(),
            node.CanFreeze,
            !clone.IsFrozen && clone.CheckAccess(),
            CountRejectedWrites(node),
            node.Dispatcher is null);
    }

    /// <summary>Lists independent dependency and CLR mutation paths, including authorization-key operations.</summary>
    /// <param name="node">The immutable target.</param>
    /// <returns>The attempted mutations.</returns>
    private static Action[] WriteAttempts(GraphNode node) =>
    [
        () => node.Value = 1,
        () => node.Scalar = 1,
        () => node.First = null,
        () => node.ManualChild = null,
        () => node.SetCurrentValue(GraphNode.ValueProperty, 1),
        () => node.ClearValue(GraphNode.ValueProperty),
        () => node.CoerceValue(GraphNode.ValueProperty),
        () => node.SetTemplateValue(GraphNode.ValueProperty, 1),
        () => node.ClearTemplateValue(GraphNode.ValueProperty),
        () => node.SetStyledChild(null),
        node.ClearStyledChild,
        () => node.AssignReadonly(AssignedReadonly),
        node.ClearReadonly,
        () => _ = node.ObserveChanges(GraphNode.ValueProperty),
        () => _ = node.ObserveValue(GraphNode.ValueProperty),
        () => node.Changed += IgnoreChanged,
        () => node.Changed -= IgnoreChanged,
    ];

    /// <summary>Counts rejected mutations without checking any dispatcher-owned state afterward.</summary>
    /// <param name="node">The immutable target.</param>
    /// <returns>The number of InvalidOperationException failures.</returns>
    private static int CountRejectedWrites(GraphNode node)
    {
        var rejected = 0;
        foreach (var attempt in WriteAttempts(node))
        {
            if (CaptureFailure(attempt) is InvalidOperationException)
            {
                rejected++;
            }
        }

        return rejected;
    }

    /// <summary>Provides a handler identity for frozen subscription mutation attempts.</summary>
    /// <param name="sender">The changed sender.</param>
    /// <param name="args">The event arguments.</param>
    private static void IgnoreChanged(object? sender, EventArgs args) =>
        throw new InvalidOperationException("A frozen object must not deliver a Changed callback.");

    /// <summary>Captures expected failures before asynchronous assertions start.</summary>
    /// <param name="operation">The observed operation.</param>
    /// <returns>The failure, or null if the operation succeeds.</returns>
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

    /// <summary>Runs an owner-thread observation and reads its result only after thread completion.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="observe">The observation to execute.</param>
    /// <returns>The completed observation.</returns>
    private static T RunOnNewThread<T>(Func<T> observe)
    {
        T? result = default;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                result = observe();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds)))
        {
            throw new TimeoutException("The Freezable owner-thread observation did not finish.");
        }

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return result!;
    }

    /// <summary>Allocates a parent outside the collecting method's local lifetimes.</summary>
    /// <param name="child">The live shared child.</param>
    /// <returns>The weak abandoned owner.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<GraphNode> AttachAbandonedOwner(GraphNode child)
    {
        var parent = new GraphNode { First = child };
        return new(parent);
    }

    /// <summary>Attaches a strong event capture outside the collecting method's local lifetimes.</summary>
    /// <param name="root">The live mutable event source.</param>
    /// <returns>The weak captured object.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<object> AttachCapturedOwner(GraphNode root)
    {
        var owner = new object();
        root.Changed += (_, _) => GC.KeepAlive(owner);
        return new(owner);
    }

    /// <summary>Captures creator affinity before freezing on a dedicated thread.</summary>
    /// <returns>The retained graph and weak creator dispatcher.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (GraphNode Node, WeakReference<Dispatcher> Dispatcher) CreateDetachedGraph()
    {
        var node = new GraphNode { Value = 1 };
        var dispatcher = new WeakReference<Dispatcher>(node.Dispatcher);
        node.Freeze();
        return (node, dispatcher);
    }

    /// <summary>Collects after allocation helpers returned while a shared child remains alive.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies weak reverse ownership releases abandoned parents of a live child.")]
    private static void CollectOwners()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
    }

    /// <summary>Counts all observable deliveries without retaining their values.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    private sealed class ObserverProbe<T> : IObserver<T>
    {
        /// <summary>Gets the number of delivered callbacks.</summary>
        internal int Notifications { get; private set; }

        /// <inheritdoc/>
        public void OnCompleted() => Notifications++;

        /// <inheritdoc/>
        public void OnError(Exception error) => Notifications++;

        /// <inheritdoc/>
        public void OnNext(T value) => Notifications++;
    }

    /// <summary>Models a real value modifier without introducing animation-clock API stubs.</summary>
    private sealed class ModifierNode : Freezable
    {
        /// <summary>Identifies the default-valued fixture property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(int), typeof(ModifierNode), new(0));

        /// <summary>Stores whether a modifier contributes the current origin.</summary>
        private bool _modifier;

        /// <summary>Activates and initializes a default-valued current modifier.</summary>
        internal void EnableModifier()
        {
            WritePreamble();
            _modifier = true;
            InvalidateEffectiveValue(ValueProperty);
        }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ModifierNode();

        /// <inheritdoc/>
        protected override bool HasEffectiveValueModifier(DependencyProperty dependencyProperty) => _modifier && ReferenceEquals(dependencyProperty, ValueProperty);

        /// <inheritdoc/>
        protected override object? EvaluateEffectiveValue(DependencyProperty dependencyProperty, object? baseValue) =>
            HasEffectiveValueModifier(dependencyProperty) ? 0 : baseValue;
    }

    /// <summary>Exercises the protected static helper before a documented later parent veto.</summary>
    private sealed class FreezeProbe : Freezable
    {
        /// <summary>Identifies an acyclic owned child.</summary>
        private static readonly DependencyProperty ChildProperty = DependencyProperty.Register(nameof(Child), typeof(GraphNode), typeof(FreezeProbe));

        /// <summary>Gets or sets the owned child.</summary>
        internal GraphNode? Child { get => (GraphNode?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

        /// <summary>Gets whether the static helper immediately published the frozen child.</summary>
        internal bool ObservedChildFrozen { get; private set; }

        /// <summary>Gets whether child publication already released its dispatcher.</summary>
        internal bool ObservedChildDetached { get; private set; }

        /// <summary>Gets whether child writes were rejected before the parent veto.</summary>
        internal bool ObservedWriteRejected { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FreezeProbe();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return Freeze(Child, true);
            }

            var child = Child!;
            if (!Freeze(child, false))
            {
                return false;
            }

            ObservedChildFrozen = child.IsFrozen;
            ObservedChildDetached = child.Dispatcher is null;
            ObservedWriteRejected = CaptureFailure(() => child.Value = DistinctChildValue) is InvalidOperationException;
            return false;
        }
    }

    /// <summary>Records ordinary dependency-object metadata changes from an owned child.</summary>
    private sealed class DependencyOwner : DependencyObject
    {
        /// <summary>Identifies the owned Freezable value.</summary>
        private static readonly DependencyProperty ChildProperty = DependencyProperty.Register(
            nameof(Child),
            typeof(GraphNode),
            typeof(DependencyOwner),
            new(null, static (owner, args) => ((DependencyOwner)owner).Record(args)));

        /// <summary>Gets or sets the owned child.</summary>
        internal GraphNode? Child { get => (GraphNode?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

        /// <summary>Gets or sets an expected metadata callback failure.</summary>
        internal Exception? Failure { get; set; }

        /// <summary>Gets the observed metadata notifications.</summary>
        internal int Notifications { get; private set; }

        /// <summary>Gets whether old/new values refer to the same changed child.</summary>
        internal bool SameValueNotification { get; private set; }

        /// <summary>Starts an observation after the initial real property assignment.</summary>
        internal void ResetNotifications()
        {
            VerifyAccess();
            Notifications = 0;
            SameValueNotification = false;
        }

        /// <summary>Records a metadata callback before propagating its expected error.</summary>
        /// <param name="args">The property or subproperty notification.</param>
        private void Record(DependencyPropertyChangedEventArgs args)
        {
            Notifications++;
            SameValueNotification = ReferenceEquals(args.OldValue, args.NewValue);
            if (Failure is not { } failure)
            {
                return;
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    /// <summary>Owns fixture metadata identities without adding instance state.</summary>
    private sealed class DefaultOwner : DependencyObject;

    /// <summary>Supplies an unread mutable metadata child belonging only to this owner type.</summary>
    private sealed class DefaultNode : Freezable
    {
        /// <summary>Identifies the fixture's previously unread default.</summary>
        internal static readonly DependencyProperty DefaultChildProperty = DependencyProperty.Register(
            nameof(DefaultChildProperty),
            typeof(GraphNode),
            typeof(DefaultNode),
            new(new GraphNode()));

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new DefaultNode();
    }

    /// <summary>Models shared DP/CLR children, readonly state, coercion and overridable copy/freeze hooks.</summary>
    private sealed class GraphNode : Freezable
    {
        /// <summary>Identifies the coerced integer value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(GraphNode),
            new(0, null, static (_, value) => Math.Min((int)value!, CoercedValue)));

        /// <summary>Identifies the first child.</summary>
        internal static readonly DependencyProperty FirstProperty = DependencyProperty.Register(nameof(First), typeof(GraphNode), typeof(GraphNode));

        /// <summary>Identifies the shared second child.</summary>
        private static readonly DependencyProperty SecondProperty = DependencyProperty.Register(nameof(Second), typeof(GraphNode), typeof(GraphNode));

        /// <summary>Identifies an unsupported ordinary dependency-object payload.</summary>
        private static readonly DependencyProperty PayloadProperty = DependencyProperty.Register(nameof(Payload), typeof(DependencyObject), typeof(GraphNode));

        /// <summary>Authorizes readonly fixture updates.</summary>
        private static readonly DependencyPropertyKey ReadonlyKey = DependencyProperty.RegisterReadOnly(nameof(ReadonlyValue), typeof(int), typeof(GraphNode), new(0));

        /// <summary>Authorizes a readonly child fixture update.</summary>
        private static readonly DependencyPropertyKey ReadonlyChildKey = DependencyProperty.RegisterReadOnly("ReadonlyChild", typeof(GraphNode), typeof(GraphNode), new(null));

        /// <summary>Stores a manually owned child.</summary>
        private GraphNode? _manualChild;

        /// <summary>Stores a CLR value requiring the public preamble protocol.</summary>
        private int _scalar;

        /// <summary>Stores the fixture's freeze hook.</summary>
        private Func<bool, bool>? _freezeBehavior;

        /// <summary>Stores a fixture callback installed only on fresh copies.</summary>
        private Action<GraphNode>? _copyCallback;

        /// <summary>Initializes a new instance of the <see cref="GraphNode"/> class.</summary>
        internal GraphNode() => SetValue(ReadonlyKey, InitialReadonly);

        /// <summary>Gets or sets a requested base value whose current value is coerced.</summary>
        internal int Value { get => (int)GetValue(ValueProperty)!; set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets the first dependency-property child.</summary>
        internal GraphNode? First { get => (GraphNode?)GetValue(FirstProperty); set => SetValue(FirstProperty, value); }

        /// <summary>Gets or sets the shared second child.</summary>
        internal GraphNode? Second { get => (GraphNode?)GetValue(SecondProperty); set => SetValue(SecondProperty, value); }

        /// <summary>Gets or sets an ordinary dependency-object payload.</summary>
        internal DependencyObject? Payload { get => (DependencyObject?)GetValue(PayloadProperty); set => SetValue(PayloadProperty, value); }

        /// <summary>Gets the readonly constructor or explicitly assigned value.</summary>
        internal int ReadonlyValue => (int)GetValue(ReadonlyKey.DependencyProperty)!;

        /// <summary>Gets or sets a guarded CLR field.</summary>
        internal int Scalar
        {
            get
            {
                ReadPreamble();
                return _scalar;
            }

            set
            {
                WritePreamble();
                _scalar = value;
                WritePostscript();
            }
        }

        /// <summary>Gets or sets a manually owned child before field publication.</summary>
        internal GraphNode? ManualChild
        {
            get
            {
                ReadPreamble();
                return _manualChild;
            }

            set
            {
                WritePreamble();
                OnFreezablePropertyChanged(_manualChild, value);
                _manualChild = value;
                WritePostscript();
            }
        }

        /// <summary>Gets or sets a freeze-policy fixture callback.</summary>
        internal Func<bool, bool>? FreezeBehavior
        {
            get => _freezeBehavior;
            set
            {
                WritePreamble();
                _freezeBehavior = value;
            }
        }

        /// <summary>Gets or sets a property callback used to detect source mutation attempts.</summary>
        internal Action<GraphNode>? CopyCallback
        {
            get => _copyCallback;
            set
            {
                WritePreamble();
                _copyCallback = value;
            }
        }

        /// <summary>Updates readonly state through its real authorization key.</summary>
        /// <param name="value">The fixture value.</param>
        internal void AssignReadonly(int value) => SetValue(ReadonlyKey, value);

        /// <summary>Clears readonly state through its real authorization key.</summary>
        internal void ClearReadonly() => ClearValue(ReadonlyKey);

        /// <summary>Assigns a readonly child.</summary>
        /// <param name="child">The owned child.</param>
        internal void AssignReadonlyChild(GraphNode child) => SetValue(ReadonlyChildKey, child);

        /// <summary>Assigns a child hidden underneath the local layer.</summary>
        /// <param name="child">The style-layer child.</param>
        internal void SetStyledChild(GraphNode? child) => SetStyleValue(FirstProperty, child);

        /// <summary>Removes the hidden style layer.</summary>
        internal void ClearStyledChild() => ClearStyleValue(FirstProperty);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new GraphNode { CopyCallback = _copyCallback };

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking) =>
            (_freezeBehavior?.Invoke(isChecking) ?? true) && base.FreezeCore(isChecking);

        /// <inheritdoc/>
        protected override void CloneCore(Freezable sourceFreezable)
        {
            base.CloneCore(sourceFreezable);
            CopyFields((GraphNode)sourceFreezable, static child => child.Clone());
        }

        /// <inheritdoc/>
        protected override void CloneCurrentValueCore(Freezable sourceFreezable)
        {
            base.CloneCurrentValueCore(sourceFreezable);
            CopyFields((GraphNode)sourceFreezable, static child => child.CloneCurrentValue());
        }

        /// <inheritdoc/>
        protected override void GetAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetAsFrozenCore(sourceFreezable);
            CopyFields((GraphNode)sourceFreezable, static child => child.GetAsFrozen());
        }

        /// <inheritdoc/>
        protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
        {
            base.GetCurrentValueAsFrozenCore(sourceFreezable);
            CopyFields((GraphNode)sourceFreezable, static child => child.GetCurrentValueAsFrozen());
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
        {
            _copyCallback?.Invoke(this);
            base.OnPropertyChanged(args);
        }

        /// <summary>Copies custom fields through the matching graph-aware public copy method.</summary>
        /// <param name="source">The source object.</param>
        /// <param name="copy">The current public copy variant.</param>
        private void CopyFields(GraphNode source, Func<GraphNode, Freezable> copy)
        {
            _scalar = source._scalar;
            ManualChild = source._manualChild is { } child ? (GraphNode)copy(child) : null;
        }
    }

    /// <summary>Contains foreign-thread facts without retaining dispatcher-owned mutable clones.</summary>
    /// <param name="Value">The frozen effective value.</param>
    /// <param name="Scalar">The frozen CLR value.</param>
    /// <param name="ChildValue">The frozen child value.</param>
    /// <param name="ReadonlyValue">The frozen readonly value.</param>
    /// <param name="CanAccess">Whether access verification succeeds.</param>
    /// <param name="CanFreeze">Whether the immutable graph remains eligible.</param>
    /// <param name="CloneIsMutable">Whether the reading thread owns its fresh mutable clone.</param>
    /// <param name="RejectedWrites">The number of rejected mutation paths.</param>
    /// <param name="DispatcherDetached">Whether the frozen source released its dispatcher.</param>
    private sealed record FrozenObservation(
        int Value,
        int Scalar,
        int ChildValue,
        int ReadonlyValue,
        bool CanAccess,
        bool CanFreeze,
        bool CloneIsMutable,
        int RejectedWrites,
        bool DispatcherDetached);
}
