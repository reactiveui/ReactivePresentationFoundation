// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible synchronization between selector state and collection-view currency.</summary>
public sealed class SelectorCurrencyTests
{
    /// <summary>Explicit synchronization adopts view currency and then remains bidirectional.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitSynchronizationCoordinatesSelectionAndCurrency()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(1);
        var selector = new ComboBox
        {
            IsSynchronizedWithCurrentItem = true,
            ItemsSource = view,
        };

        var adoptedIndex = selector.SelectedIndex;
        selector.SelectedIndex = 0;
        var currencyAfterSelection = view.CurrentPosition;
        _ = view.MoveCurrentToPosition(1);

        await Assert.That(adoptedIndex).IsEqualTo(1);
        await Assert.That(currencyAfterSelection).IsEqualTo(0);
        await Assert.That(selector.SelectedIndex).IsEqualTo(1);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(second);
    }

    /// <summary>ListBox, ComboBox and TabControl share the same selector currency contract.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SelectorControlsUseSharedCurrencyCoordinator()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(0);
        Selector[] selectors =
        [
            new ListBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view },
            new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view },
            new TabControl { IsSynchronizedWithCurrentItem = true, ItemsSource = view },
        ];

        _ = view.MoveCurrentToPosition(1);
        foreach (var selector in selectors)
        {
            await Assert.That(selector.SelectedIndex).IsEqualTo(1);
            await Assert.That(selector.SelectedItem).IsSameReferenceAs(second);
        }

        selectors[^1].SelectedIndex = 0;
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
        await Assert.That(selectors[0].SelectedItem).IsSameReferenceAs(first);
        await Assert.That(selectors[1].SelectedItem).IsSameReferenceAs(first);
    }

    /// <summary>A selection established before synchronization takes authority over existing currency.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnablingSynchronizationPrefersEstablishedSelection()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(1);
        var selector = new ComboBox
        {
            IsSynchronizedWithCurrentItem = false,
            ItemsSource = view,
            SelectedIndex = 0,
        };

        selector.IsSynchronizedWithCurrentItem = true;

        await Assert.That(selector.SelectedItem).IsSameReferenceAs(first);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(first);
    }

    /// <summary>Disabled synchronization leaves selection and currency independent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisabledSynchronizationLeavesStatesIndependent()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(0);
        var selector = new ComboBox
        {
            IsSynchronizedWithCurrentItem = false,
            ItemsSource = view,
        };

        selector.SelectedIndex = 1;
        var currencyAfterSelection = view.CurrentPosition;
        _ = view.MoveCurrentToPosition(0);

        await Assert.That(currencyAfterSelection).IsEqualTo(0);
        await Assert.That(selector.SelectedIndex).IsEqualTo(1);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(second);
    }

    /// <summary>The nullable mode synchronizes explicit views but not shared default views.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullableSynchronizationOnlyCoordinatesExplicitView()
    {
        var first = new object();
        var second = new object();
        var explicitView = CreateView(first, second);
        _ = explicitView.MoveCurrentToPosition(1);
        var explicitSelector = new ComboBox { ItemsSource = explicitView };

        var source = new ObservableCollection<object> { first, second };
        var defaultView = CollectionViewSource.GetDefaultView(source);
        _ = defaultView.MoveCurrentToPosition(0);
        var defaultSelector = new ComboBox { ItemsSource = source };
        _ = defaultView.MoveCurrentToPosition(1);

        await Assert.That(explicitSelector.SelectedIndex).IsEqualTo(1);
        await Assert.That(explicitSelector.SelectedItem).IsSameReferenceAs(second);
        await Assert.That(defaultSelector.SelectedIndex).IsEqualTo(-1);
        await Assert.That(defaultSelector.SelectedItem).IsNull();
    }

    /// <summary>Selectors using the same raw source share its default view when synchronization is explicit.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RawSourceSelectorsShareDefaultViewCurrency()
    {
        var first = new object();
        var second = new object();
        var source = new ObservableCollection<object> { first, second };
        var view = CollectionViewSource.GetDefaultView(source);
        _ = view.MoveCurrentToPosition(0);
        var firstSelector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = source };
        var secondSelector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = source };

        firstSelector.SelectedIndex = 1;

        await Assert.That(view.CurrentPosition).IsEqualTo(1);
        await Assert.That(secondSelector.SelectedIndex).IsEqualTo(1);
        await Assert.That(secondSelector.SelectedItem).IsSameReferenceAs(second);
    }

    /// <summary>Currency updates preserve a two-way selected-index binding for later source updates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CurrencySynchronizationPreservesSelectedIndexBinding()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(0);
        var bindingSource = new ComboBox();
        _ = bindingSource.Items.Add(first);
        _ = bindingSource.Items.Add(second);
        bindingSource.SelectedIndex = 0;
        var selector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view };
        using var expression = selector.SetBinding(
            Selector.SelectedIndexProperty,
            new Binding(nameof(Selector.SelectedIndex)) { Source = bindingSource });

        _ = view.MoveCurrentToPosition(1);
        var sourceAfterCurrency = bindingSource.SelectedIndex;
        bindingSource.SelectedIndex = 0;

        await Assert.That(sourceAfterCurrency).IsEqualTo(1);
        await Assert.That(selector.SelectedIndex).IsEqualTo(0);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>Replacing an active view detaches old currency and adopts the replacement's currency.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReplacingViewTransfersSynchronizationSubscription()
    {
        var firstView = CreateView(new object(), new object());
        var replacementFirst = new object();
        var replacementSecond = new object();
        var replacementView = CreateView(replacementFirst, replacementSecond);
        _ = firstView.MoveCurrentToPosition(1);
        _ = replacementView.MoveCurrentToPosition(0);
        var selector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = firstView };

        selector.ItemsSource = replacementView;
        _ = firstView.MoveCurrentToPosition(0);
        var selectedAfterOldViewMove = selector.SelectedItem;
        _ = replacementView.MoveCurrentToPosition(1);

        await Assert.That(selectedAfterOldViewMove).IsSameReferenceAs(replacementFirst);
        await Assert.That(selector.SelectedIndex).IsEqualTo(1);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(replacementSecond);
    }

    /// <summary>A cancelled currency change does not roll back an independently committed selection.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledCurrencyMovePreservesCommittedSelection()
    {
        var first = new object();
        var second = new object();
        var view = CreateView(first, second);
        _ = view.MoveCurrentToPosition(0);
        var selector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view };
        view.CurrentChanging += static (_, args) => args.Cancel = true;

        selector.SelectedIndex = 1;

        await Assert.That(selector.SelectedIndex).IsEqualTo(1);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(second);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
        await Assert.That(view.CurrentItem).IsSameReferenceAs(first);
    }

    /// <summary>Selector attachment adopts WPF's first equal occurrence after the view refreshes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DuplicateItemsSynchronizeByOccurrencePosition()
    {
        var duplicate = new object();
        var view = CreateView(duplicate, duplicate);
        _ = view.MoveCurrentToPosition(1);
        var positionBeforeAttachment = view.CurrentPosition;
        var selector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view };
        var adoptedPosition = selector.SelectedIndex;

        selector.SelectedIndex = 0;

        await Assert.That(positionBeforeAttachment).IsEqualTo(1);
        await Assert.That(adoptedPosition).IsEqualTo(0);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(duplicate);
        await Assert.That(view.CurrentPosition).IsEqualTo(0);
    }

    /// <summary>Filtering a selected item reconciles selection with the surviving view currency.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FilteringSelectedItemAdoptsSurvivingCurrency()
    {
        var first = new object();
        var filtered = new object();
        var last = new object();
        var view = CreateView(first, filtered, last);
        _ = view.MoveCurrentToPosition(1);
        var selector = new ComboBox { IsSynchronizedWithCurrentItem = true, ItemsSource = view };

        view.Filter = item => !ReferenceEquals(item, filtered);
        view.Refresh();

        await Assert.That(selector.SelectedIndex).IsEqualTo(view.CurrentPosition);
        await Assert.That(selector.SelectedItem).IsSameReferenceAs(view.CurrentItem);
        await Assert.That(selector.Items.Contains(filtered)).IsFalse();
    }

    /// <summary>Creates a notifying list view over the supplied item occurrences.</summary>
    /// <param name="items">The item occurrences exposed by the view.</param>
    /// <returns>The collection view.</returns>
    private static ListCollectionView CreateView(params object[] items) => new(new ArrayList(items));
}
