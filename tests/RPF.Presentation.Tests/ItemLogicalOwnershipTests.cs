// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.Specialized;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks local item logical adoption and the generated host's split ownership.</summary>
public sealed class ItemLogicalOwnershipTests
{
    /// <summary>The finite layout constraint.</summary>
    private const double LayoutExtent = 100;

    /// <summary>The exception raised during item initialization.</summary>
    private const string InitializationFailure = "item initialization failed";

    /// <summary>The first item slot.</summary>
    private const int FirstIndex = 0;

    /// <summary>The populated item count.</summary>
    private const int SingleItemCount = 1;

    /// <summary>The generated child collection capacity requested by a forbidden mutation.</summary>
    private const int RequestedCapacity = 8;

    /// <summary>The number of source transitions and protected source-hook parameters.</summary>
    private const int PairCount = 2;

    /// <summary>Initialization observes the inserted item and parent before collection publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectItemInitializationPrecedesCollectionNotification()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        var initialized = false;
        var published = false;
        var coherentInitialization = false;
        var coherentPublication = false;
        child.Initialized += (_, _) =>
        {
            initialized = true;
            coherentInitialization = !published && owner.Items.Count == SingleItemCount &&
                ReferenceEquals(owner.Items[FirstIndex], child) && ReferenceEquals(child.Parent, owner);
        };
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, args) =>
        {
            published = true;
            coherentPublication = initialized && args.Action == NotifyCollectionChangedAction.Add &&
                ReferenceEquals(child.Parent, owner);
        };

        _ = owner.Items.Add(child);

        await Assert.That(coherentInitialization && coherentPublication).IsTrue();
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Failed add rolls back membership and parenting but permits the initialized child to be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitializationFailureRollsBackAddAndAllowsRetry()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        var notifications = 0;
        child.Initialized += static (_, _) => throw new InvalidOperationException(InitializationFailure);
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => notifications++;

        var error = await Assert.That(() => owner.Items.Add(child)).Throws<InvalidOperationException>();

        await Assert.That(error?.Message).IsEqualTo(InitializationFailure);
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        await Assert.That(child.Parent).IsNull();
        await Assert.That(notifications).IsEqualTo(0);
        _ = owner.Items.Add(child);
        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(notifications).IsEqualTo(SingleItemCount);
    }

    /// <summary>Duplicate and foreign children fail before either collection publishes a change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DuplicateAndForeignItemsAreRejectedBeforePublication()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        _ = owner.Items.Add(child);
        var other = new ItemsControl { OverridesDefaultStyle = true };
        var notifications = 0;
        ((INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => notifications++;
        ((INotifyCollectionChanged)other.Items).CollectionChanged += (_, _) => notifications++;

        await Assert.That(() => owner.Items.Add(child)).Throws<InvalidOperationException>();
        await Assert.That(() => other.Items.Add(child)).Throws<InvalidOperationException>();

        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(owner.Items[FirstIndex]).IsSameReferenceAs(child);
        await Assert.That(other.Items.Count).IsEqualTo(0);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(notifications).IsEqualTo(0);
    }

    /// <summary>Assigning a locally parented child to its existing slot follows native validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameItemReplacementIsRejected()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        _ = owner.Items.Add(child);

        await Assert.That(() => owner.Items[FirstIndex] = child).Throws<InvalidOperationException>();

        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(owner.Items[FirstIndex]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Failed replacement retains the old slot and both logical parents, matching native behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedReplacementRetainsOldSlotAndNewLogicalParent()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var previous = new Border();
        var next = new Border();
        _ = owner.Items.Add(previous);
        next.Initialized += static (_, _) => throw new InvalidOperationException(InitializationFailure);

        var error = await Assert.That(() => owner.Items[FirstIndex] = next).Throws<InvalidOperationException>();

        await Assert.That(error?.Message).IsEqualTo(InitializationFailure);
        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(owner.Items[FirstIndex]).IsSameReferenceAs(previous);
        await Assert.That(previous.Parent).IsSameReferenceAs(owner);
        await Assert.That(next.Parent).IsSameReferenceAs(owner);
        await Assert.That(next.VisualParent).IsNull();
    }

    /// <summary>Source membership and realization do not adopt source items logically.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceItemRemainsWithoutLogicalParentAfterMeasure()
    {
        var child = new Border();
        var owner = new ItemsControl { OverridesDefaultStyle = true, ItemsSource = new object[] { child } };

        owner.Measure(new(LayoutExtent, LayoutExtent));

        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(child.Parent).IsNull();
    }

    /// <summary>Rejecting a source preserves local membership and the public source wrapper.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonemptyLocalItemsRejectSourceAssignment()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        _ = owner.Items.Add(child);

        await Assert.That(() => owner.ItemsSource = new object[] { new object() }).Throws<InvalidOperationException>();

        await Assert.That(owner.ItemsSource is null).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
        await Assert.That(owner.Items[FirstIndex]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>A rejected source remains in DP storage while the wrapper reports the applied local view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RejectedSourceRequiresARealValueTransitionBeforeRetry()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        _ = owner.Items.Add(new());
        object[] source = [new()];
        await Assert.That(() => owner.ItemsSource = source).Throws<InvalidOperationException>();
        await Assert.That(owner.ItemsSource is null).IsTrue();
        await Assert.That(owner.GetValue(ItemsControl.ItemsSourceProperty)).IsSameReferenceAs(source);
        owner.Items.Clear();
        owner.ItemsSource = source;
        await Assert.That(owner.ItemsSource is null).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        owner.ItemsSource = null;
        owner.ItemsSource = source;
        await Assert.That(ReferenceEquals(owner.ItemsSource, source)).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(SingleItemCount);
    }

    /// <summary>The source identity is registered through native framework metadata and a protected virtual hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceMetadataAndHookMatchNative()
    {
        var metadata = ItemsControl.ItemsSourceProperty.GetMetadata(typeof(ItemsControl));
        var method = typeof(ItemsControl).GetMethod("OnItemsSourceChanged", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)!;
        var parameters = method.GetParameters();
        await Assert.That(metadata).IsTypeOf<FrameworkPropertyMetadata>();
        await Assert.That(metadata.PropertyChangedCallback?.Method.Name).IsEqualTo("OnItemsSourceChanged");
        await Assert.That(metadata.CoerceValueCallback).IsNull();
        await Assert.That(method is { IsFamily: true, IsVirtual: true, IsFinal: false }).IsTrue();
        await Assert.That(parameters.Length).IsEqualTo(PairCount);
        await Assert.That(parameters[0].Name).IsEqualTo("oldValue");
        await Assert.That(parameters[1].Name).IsEqualTo("newValue");
    }

    /// <summary>The source hook sees the applied item view and public wrapper for each successful transition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceHookObservesTheAppliedView()
    {
        object[] source = [new(), new()];
        var owner = new SourceProbe { ItemsSource = source };
        await Assert.That(owner.SourceChanges).IsEqualTo(1);
        await Assert.That(owner.Items.Count).IsEqualTo(PairCount);
        await Assert.That(owner.Coherent).IsTrue();
        owner.ItemsSource = null;
        await Assert.That(owner.SourceChanges).IsEqualTo(PairCount);
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        await Assert.That(owner.Coherent).IsTrue();
    }

    /// <summary>The generated host owns visuals while the items control owns direct logical children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedHostPreservesSplitOwnershipAndRejectsPublicMutation()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var child = new Border();
        _ = owner.Items.Add(child);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var host = (Panel)owner.VisualChildren[FirstIndex];

        await Assert.That(host.IsItemsHost).IsTrue();
        await Assert.That(ItemsControl.GetItemsOwner(host)).IsSameReferenceAs(owner);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(child.VisualParent).IsSameReferenceAs(host);
        await Assert.That(((IList)host.Children).IsReadOnly).IsFalse();
        await Assert.That(() => host.Children.Add(new Border())).Throws<InvalidOperationException>();
        await Assert.That(() => host.Children.Capacity = RequestedCapacity).Throws<InvalidOperationException>();
        await Assert.That(host.Children.Count).IsEqualTo(SingleItemCount);
        await Assert.That(host.Children[FirstIndex]).IsSameReferenceAs(child);
    }

    /// <summary>A collection cached before generation is cleared and remains guarded through its visual owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PrecachedManualCollectionCannotBypassGeneratedOwnership()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var host = (Panel)owner.VisualChildren[FirstIndex];
        var manual = host.Children;
        var previous = new Border();
        _ = manual.Add(previous);
        var item = new Border();
        _ = owner.Items.Add(item);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        await Assert.That(manual.Count).IsEqualTo(0);
        await Assert.That(previous.Parent is null && previous.VisualParent is null).IsTrue();
        await Assert.That(!ReferenceEquals(manual, host.Children)).IsTrue();
        await Assert.That(() => manual.Add(new Border())).Throws<InvalidOperationException>();
        await Assert.That(item.Parent).IsSameReferenceAs(owner);
        await Assert.That(item.VisualParent).IsSameReferenceAs(host);
    }

    /// <summary>Disabling a connected host retains its visual-only collection and permits public mutations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisabledGeneratedHostRetainsVisualOnlyCollection()
    {
        var owner = new ItemsControl { OverridesDefaultStyle = true };
        var item = new Border();
        _ = owner.Items.Add(item);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        var host = (Panel)owner.VisualChildren[FirstIndex];
        var children = host.Children;
        host.IsItemsHost = false;
        await Assert.That(host.Children).IsSameReferenceAs(children);
        await Assert.That(children.Count).IsEqualTo(0);
        await Assert.That(item.Parent).IsSameReferenceAs(owner);
        await Assert.That(item.VisualParent).IsNull();
        var manual = new Border();
        _ = children.Add(manual);
        await Assert.That(manual.Parent).IsNull();
        await Assert.That(manual.VisualParent).IsSameReferenceAs(host);
        await Assert.That(ItemsControl.GetItemsOwner(host)).IsNull();
    }

    /// <summary>Captures only the protected source hook's ordinary accepted state.</summary>
    private sealed class SourceProbe : ItemsControl
    {
        /// <summary>Gets the number of successful source transitions.</summary>
        internal int SourceChanges { get; private set; }

        /// <summary>Gets whether every hook observed the currently applied view.</summary>
        internal bool Coherent { get; private set; } = true;

        /// <inheritdoc/>
        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            SourceChanges++;
            Coherent &= ReferenceEquals(ItemsSource, newValue) && ((IList)Items).IsReadOnly == (newValue is not null);
            base.OnItemsSourceChanged(oldValue, newValue);
        }
    }
}
