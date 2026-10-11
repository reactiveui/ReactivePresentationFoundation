// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks native applied-source mode independently of the source object's null value.</summary>
public sealed class ItemSourceModeTests
{
    /// <summary>The original external item.</summary>
    private const string OriginalItem = "original";

    /// <summary>The retained owner culture.</summary>
    private const string CultureName = "fr-FR";

    /// <summary>The count and value used in the two-item source.</summary>
    private const int TwoItems = 2;

    /// <summary>A position before any valid or sentinel slot.</summary>
    private const int BeforeEmptyRange = -2;

    /// <summary>A position beyond the empty projection.</summary>
    private const int BeyondEmptyRange = 10;

    /// <summary>The native source-mode rejection prefix, which precedes dispatcher access.</summary>
    private const string SourceModeRejection = "Operation is not valid while ItemsSource is in use.";

    /// <summary>The upper bound for the synchronous foreign-thread control.</summary>
    private const int ForeignJoinSeconds = 5;

    /// <summary>Unequal text lengths for live shaping.</summary>
    private static readonly string[] ShapingItems = ["a", "bb", "ccc"];

    /// <summary>Replacement text lengths for incoming shaping.</summary>
    private static readonly string[] ReplacementShapingItems = ["a", "bbb"];

    /// <summary>An effective bound-null transition has no view and does not expose local capabilities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundNullRetainsReadOnlyModeWithoutManufacturingView()
    {
        var (owner, _) = CreateBoundNull();
        var view = owner.Items;
        var editable = (IEditableCollectionView)owner.Items;
        await Assert.That(((IList)owner.Items).IsReadOnly && ((IList)owner.Items).IsFixedSize).IsTrue();
        await Assert.That(owner.ItemsSource is null).IsTrue();
        await Assert.That(view.SourceCollection is null).IsTrue();
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        await Assert.That(view.IsEmpty && !owner.HasItems).IsTrue();
        await Assert.That(view.CurrentItem).IsNull();
        await Assert.That(view.CurrentPosition).IsEqualTo(-1);
        await Assert.That(view.IsCurrentBeforeFirst || view.IsCurrentAfterLast).IsFalse();
        await Assert.That(view.CanFilter && view.CanSort && !view.CanGroup).IsTrue();
        await Assert.That(view.Groups is null).IsTrue();
        await Assert.That(editable.CanAddNew || editable.CanRemove || editable.IsAddingNew || editable.IsEditingItem).IsFalse();
        await Assert.That(view.MoveCurrentToPosition(BeforeEmptyRange) || view.MoveCurrentToPosition(BeyondEmptyRange)).IsFalse();
        await Assert.That(() => editable.AddNew()).Throws<InvalidOperationException>();
        await Assert.That(() => owner.Items[0]).Throws<InvalidOperationException>();
    }

    /// <summary>An unchanged initial null binding leaves direct items mutable and parented.</summary>
    /// <param name="populated">Whether direct model membership already exists.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialNullBindingDoesNotEnterSourceMode(bool populated)
    {
        var owner = new SourceProbe();
        var child = new Border();
        if (populated)
        {
            _ = owner.Items.Add(child);
        }

        _ = owner.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = new Border() });
        PumpBindings();
        await Assert.That(BindingOperations.IsDataBound(owner, ItemsControl.ItemsSourceProperty)).IsTrue();
        await Assert.That(((IList)owner.Items).IsReadOnly || ((IList)owner.Items).IsFixedSize).IsFalse();
        await Assert.That(owner.SourceChanges).IsEqualTo(0);
        await Assert.That((object)((ICollectionView)owner.Items).SourceCollection).IsSameReferenceAs((object)owner.Items);
        await Assert.That(child.Parent).IsSameReferenceAs(populated ? owner : null);
        _ = owner.Items.Add(OriginalItem);
        await Assert.That(owner.Items.Count).IsEqualTo(populated ? TwoItems : 1);
    }

    /// <summary>Clearing an unchanged null binding preserves the last applied source mode.</summary>
    /// <param name="operation">The standard binding-removal entry point.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ClearingSameNullBindingPreservesAppliedMode(int operation)
    {
        var (owner, _) = CreateBoundNull();
        if (operation == 0)
        {
            BindingOperations.ClearBinding(owner, ItemsControl.ItemsSourceProperty);
        }
        else if (operation == 1)
        {
            owner.ClearValue(ItemsControl.ItemsSourceProperty);
        }
        else
        {
            BindingOperations.ClearAllBindings(owner);
        }

        await Assert.That(BindingOperations.IsDataBound(owner, ItemsControl.ItemsSourceProperty)).IsFalse();
        await Assert.That(((IList)owner.Items).IsReadOnly && ((IList)owner.Items).IsFixedSize).IsTrue();
        await Assert.That(((ICollectionView)owner.Items).SourceCollection is null).IsTrue();
        await Assert.That(() => owner.Items.Add(OriginalItem)).Throws<InvalidOperationException>();
    }

    /// <summary>Real bound transitions retain source mode; clearing a nonnull expression restores local mode.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundPublisherTransitionsAndNonnullClearUseActualValueChanges()
    {
        var (owner, publisher) = CreateBoundNull();
        var source = new[] { OriginalItem };
        publisher.Tag = source;
        PumpBindings();
        await Assert.That(owner.ItemsSource).IsSameReferenceAs(source);
        await Assert.That(owner.Items.Count).IsEqualTo(1);
        publisher.Tag = null;
        PumpBindings();
        await Assert.That(owner.ItemsSource is null).IsTrue();
        await Assert.That(owner.Items.IsEmpty).IsTrue();
        await Assert.That(((IList)owner.Items).IsReadOnly).IsTrue();
        publisher.Tag = source;
        PumpBindings();
        BindingOperations.ClearBinding(owner, ItemsControl.ItemsSourceProperty);
        await Assert.That(((IList)owner.Items).IsReadOnly).IsFalse();
        await Assert.That(owner.Items.IsEmpty).IsTrue();
    }

    /// <summary>Owner descriptor identity and shaping survive the absence and replacement of an inner view.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingShapingAndCultureSurviveViewTransitions()
    {
        var (owner, _) = CreateBoundNull();
        var view = owner.Items;
        var sort = view.SortDescriptions;
        var group = view.GroupDescriptions;
        Predicate<object> hidden = static _ => false;
        await Assert.That(view.Culture).IsNull();
        view.Culture = new(CultureName);
        view.Filter = hidden;
        sort.Add(new(string.Empty, ListSortDirection.Descending));
        owner.ItemsSource = new[] { 1, TwoItems };
        await Assert.That(view.SortDescriptions).IsSameReferenceAs(sort);
        await Assert.That(view.GroupDescriptions).IsSameReferenceAs(group);
        await Assert.That(view.Filter).IsSameReferenceAs(hidden);
        await Assert.That(owner.Items.IsEmpty).IsTrue();
        await Assert.That(view.Culture.Name).IsEqualTo(CultureName);
        view.Filter = null!;
        await Assert.That(owner.Items[0]).IsEqualTo(TwoItems);
        owner.ItemsSource = null;
        await Assert.That(view.SortDescriptions).IsSameReferenceAs(sort);
        await Assert.That(view.GroupDescriptions).IsSameReferenceAs(group);
        await Assert.That(((IList)owner.Items).IsReadOnly).IsFalse();
        await Assert.That(() => view.Culture = null!).Throws<ArgumentNullException>();
    }

    /// <summary>Owner deferral remains effective when it starts with no view and receives a real source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullViewDeferralSurvivesSourceReplacementAndNestedDisposal()
    {
        var (owner, _) = CreateBoundNull();
        var view = owner.Items;
        using var outer = view.DeferRefresh();
        using var inner = view.DeferRefresh();
        await Assert.That(owner.Items.Count).IsEqualTo(0);
        await Assert.That(view.IsEmpty).IsTrue();
        await Assert.That(view.MoveCurrentToPosition(0)).IsFalse();
        owner.ItemsSource = new[] { OriginalItem };
        await Assert.That(() => owner.Items.Count).Throws<InvalidOperationException>();
        outer.Dispose();
        await Assert.That(() => view.IsEmpty).Throws<InvalidOperationException>();
        inner.Dispose();
        await Assert.That(owner.Items.Count).IsEqualTo(1);
        await Assert.That(owner.HasItems).IsTrue();
    }

    /// <summary>Source-mode validation precedes index validation and missing-item lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceMutabilityGuardsMatchNativeInterfaceAndMethodShape()
    {
        var (owner, _) = CreateBoundNull();
        var list = (IList)owner.Items;
        await Assert.That(list.IsReadOnly).IsTrue();
        await Assert.That(typeof(ItemCollection).GetProperty(nameof(IList.IsReadOnly))).IsNull();
        var remove = typeof(ItemCollection).GetMethod(nameof(ItemCollection.Remove), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(remove.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(() => owner.Items.Remove(new())).Throws<InvalidOperationException>();
        await Assert.That(() => list.Remove(new())).Throws<InvalidOperationException>();
        await Assert.That(() => owner.Items.RemoveAt(-1)).Throws<InvalidOperationException>();
        await Assert.That(() => list.Insert(-1, OriginalItem)).Throws<InvalidOperationException>();
        await Assert.That(() => list.Clear()).Throws<InvalidOperationException>();
        await Assert.That(() => list[0] = OriginalItem).Throws<InvalidOperationException>();
    }

    /// <summary>No-view fast paths retain native foreign access and consume a failing defer token.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundNullForeignFastPathsAndDeferFailureMatchNative()
    {
        var (owner, _) = CreateBoundNull();
        var observed = false;
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                observed = ObserveForeignNoView(owner);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        worker.Start();
        var completed = worker.Join(TimeSpan.FromSeconds(ForeignJoinSeconds));
        owner.ItemsSource = new[] { OriginalItem };
        var recoveredCount = owner.Items.Count;
        await Assert.That(completed && observed).IsTrue();
        await Assert.That(failure).IsNull();
        await Assert.That(recoveredCount).IsEqualTo(1);
    }

    /// <summary>A null requested filter does not override a replacement view's existing predicate.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitNullFilterPreservesIncomingViewFilter()
    {
        var (owner, _) = CreateBoundNull();
        owner.Items.Filter = null!;
        Predicate<object> hidden = static _ => false;
        owner.ItemsSource = new ListCollectionView(new ArrayList { OriginalItem }) { Filter = hidden };
        await Assert.That(owner.Items.Filter).IsSameReferenceAs(hidden);
        await Assert.That(owner.Items.IsEmpty).IsTrue();
    }

    /// <summary>Shaping failure retains the native distinction between owner-deferred and ordinary replacement.</summary>
    /// <param name="deferred">Whether the owner already has a refresh deferral.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ShapingFailureRetainsNativeDeferRecovery(bool deferred)
    {
        var (owner, _) = CreateBoundNull();
        owner.Items.Filter = static _ => true;
        using var token = deferred ? owner.Items.DeferRefresh() : null;
        var failed = new RejectingFilterView(new ArrayList { OriginalItem });
        await Assert.That(() => owner.ItemsSource = failed).Throws<InvalidOperationException>();
        await Assert.That(() => failed.Count).Throws<InvalidOperationException>();
        owner.ItemsSource = new[] { OriginalItem };
        if (deferred)
        {
            await Assert.That(failed.Count).IsEqualTo(1);
        }
        else
        {
            await Assert.That(() => failed.Count).Throws<InvalidOperationException>();
        }

        token?.Dispose();
        await Assert.That(owner.Items.Count).IsEqualTo(1);
    }

    /// <summary>External descriptor edits make the next view authoritative while retaining owner identities.</summary>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    public async Task ExternalShapingEditsAdoptReplacementDescriptors()
    {
        var (owner, _) = CreateBoundNull();
        var sorting = owner.Items.SortDescriptions;
        var grouping = owner.Items.GroupDescriptions;
        var view = new ListCollectionView(ShapingItems);
        owner.ItemsSource = view;
        sorting.Add(new(nameof(string.Length), ListSortDirection.Descending));
        grouping.Add(new PropertyGroupDescription(nameof(string.Length)));
        await Assert.That(owner.Items[0]).IsEqualTo("ccc");
        await Assert.That(view.SortDescriptions.Count).IsEqualTo(1);
        await Assert.That(view.GroupDescriptions.Count).IsEqualTo(1);
        view.SortDescriptions.Clear();
        view.GroupDescriptions.Clear();
        await Assert.That(sorting.Count).IsEqualTo(0);
        await Assert.That(grouping.Count).IsEqualTo(0);
        var replacement = new ListCollectionView(ReplacementShapingItems);
        replacement.SortDescriptions.Add(new(nameof(string.Length), ListSortDirection.Descending));
        replacement.GroupDescriptions.Add(new PropertyGroupDescription(nameof(string.Length)));
        owner.ItemsSource = replacement;
        await Assert.That(owner.Items[0]).IsEqualTo("bbb");
        await Assert.That(sorting.Count).IsEqualTo(1);
        await Assert.That(grouping.Count).IsEqualTo(1);
        await Assert.That(ReferenceEquals(sorting, owner.Items.SortDescriptions)).IsTrue();
        await Assert.That(ReferenceEquals(grouping, owner.Items.GroupDescriptions)).IsTrue();
    }

    /// <summary>Observes no-view queries and errors on a guaranteed foreign thread.</summary>
    /// <param name="owner">The original thread's control.</param>
    /// <returns>Whether the native foreign fast paths and failure ordering were observed.</returns>
    private static bool ObserveForeignNoView(SourceProbe owner)
    {
        var view = owner.Items;
        var count = view.Count;
        var coherent = count == 0 && view.IsEmpty && !view.MoveCurrentToFirst();
        _ = view.SortDescriptions;
        _ = view.GroupDescriptions;
        view.Filter = static _ => true;
        var token = view.DeferRefresh();
        var rejectedEnd = false;
        try
        {
            token.Dispose();
        }
        catch (InvalidOperationException)
        {
            rejectedEnd = true;
        }

        try
        {
            _ = view.Add(OriginalItem);
        }
        catch (InvalidOperationException exception)
        {
            return coherent && rejectedEnd && exception.Message.StartsWith(SourceModeRejection, StringComparison.Ordinal);
        }

        return false;
    }

    /// <summary>Creates an effective nonnull-to-bound-null transition without showing a window.</summary>
    /// <returns>The owner and mutable binding publisher.</returns>
    private static (SourceProbe Owner, Border Publisher) CreateBoundNull()
    {
        var owner = new SourceProbe { ItemsSource = new[] { OriginalItem } };
        var publisher = new Border();
        _ = owner.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(Border.Tag)) { Source = publisher });
        PumpBindings();
        return (owner, publisher);
    }

    /// <summary>Completes standard data-binding work through the shared native dispatcher API.</summary>
    private static void PumpBindings() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.DataBind, new Action(static () => { }));

    /// <summary>Rejects shaping before the inner defer token can normally complete.</summary>
    /// <param name="source">The shared source list.</param>
    private sealed class RejectingFilterView(IList source) : ListCollectionView(source)
    {
        /// <summary>The user view's deterministic shaping failure.</summary>
        private const string FilterFailure = "filter";

        /// <inheritdoc/>
        public override Predicate<object> Filter
        {
            get => base.Filter;
            set => throw new InvalidOperationException(FilterFailure);
        }
    }

    /// <summary>Counts only real source metadata transitions.</summary>
    private sealed class SourceProbe : ItemsControl
    {
        /// <summary>Gets the number of effective source changes.</summary>
        internal int SourceChanges { get; private set; }

        /// <inheritdoc/>
        protected override void OnItemsSourceChanged(IEnumerable oldValue, IEnumerable newValue)
        {
            SourceChanges++;
            base.OnItemsSourceChanged(oldValue, newValue);
        }
    }
}
