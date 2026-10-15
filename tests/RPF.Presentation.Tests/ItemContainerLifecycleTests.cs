// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies item container selection and lifecycle behavior.</summary>
public sealed class ItemContainerLifecycleTests
{
    /// <summary>The number of default ownership classifications.</summary>
    private const int OwnershipCaseCount = 6;

    /// <summary>The number of explicit clear callbacks in the preservation case.</summary>
    private const int PreservationClearCount = 2;

    /// <summary>The available measure size.</summary>
    private const double AvailableSize = 100;

    /// <summary>The text assigned to an item.</summary>
    private const string ItemText = "item";

    /// <summary>The content assigned before item preparation.</summary>
    private const string PreviousContent = "previous";

    /// <summary>The data context assigned before item preparation.</summary>
    private const string OriginalDataContext = "original";

    /// <summary>The disconnected item marker used by WPF.</summary>
    private const string DisconnectedItemMarker = "{DisconnectedItem}";

    /// <summary>Verifies the default container predicate distinguishes controls from data objects.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DefaultPredicateRecognizesOnlyUiContainers()
    {
        var items = new ItemsControlProbe();

        await Assert.That(items.IsOwnContainer(null!)).IsFalse();
        await Assert.That(items.IsOwnContainer(ItemText)).IsFalse();
        await Assert.That(items.IsOwnContainer(new DependencyObject())).IsFalse();
        await Assert.That(items.IsOwnContainer(new Border())).IsTrue();
        await Assert.That(items.IsOwnContainer(new ContentPresenter())).IsTrue();
        await Assert.That(items.IsOwnContainer(new ContentControl())).IsTrue();
        await Assert.That(items.OwnContainerCheckCount).IsEqualTo(OwnershipCaseCount);
    }

    /// <summary>Verifies the default factory creates a content presenter.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task DefaultFactoryCreatesContentPresenter()
    {
        var items = new ItemsControlProbe();

        await Assert.That(items.CreateContainer()).IsTypeOf<ContentPresenter>();
        await Assert.That(items.FactoryCount).IsEqualTo(1);
    }

    /// <summary>Verifies preparation sets empty presenter content without assigning data context.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PrepareSetsEmptyPresenterContentAndPreservesNullDataContext()
    {
        var items = new ItemsControlProbe();
        var presenter = new ContentPresenter();

        items.Prepare(presenter, ItemText);

        await Assert.That(presenter.Content).IsEqualTo(ItemText);
        await Assert.That(presenter.DataContext).IsNull();
    }

    /// <summary>Verifies preparation preserves locally assigned presenter content and data context.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PreparePreservesLocalPresenterValues()
    {
        var items = new ItemsControlProbe();
        var presenter = new ContentPresenter { Content = PreviousContent, DataContext = OriginalDataContext };

        items.Prepare(presenter, ItemText);

        await Assert.That(presenter.Content).IsEqualTo(PreviousContent);
        await Assert.That(presenter.DataContext).IsEqualTo(OriginalDataContext);
    }

    /// <summary>Verifies clearing disconnects empty content and retains local presenter values.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ClearDisconnectsEmptyPresenterAndPreservesLocalValues()
    {
        var items = new ItemsControlProbe();
        var emptyPresenter = new ContentPresenter();
        items.Prepare(emptyPresenter, ItemText);
        items.Clear(emptyPresenter, ItemText);
        var localPresenter = new ContentPresenter { Content = PreviousContent, DataContext = OriginalDataContext };
        items.Clear(localPresenter, ItemText);

        await Assert.That(emptyPresenter.Content?.ToString()).IsEqualTo(DisconnectedItemMarker);
        await Assert.That(localPresenter.Content).IsEqualTo(PreviousContent);
        await Assert.That(localPresenter.DataContext).IsEqualTo(OriginalDataContext);
        await Assert.That(items.ClearCount).IsEqualTo(PreservationClearCount);
    }

    /// <summary>Preserves a container template when the owner supplies no item template.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PreparePreservesTemplateWhenOwnerHasNoTemplate()
    {
        var items = new ItemsControlProbe();
        var template = new DataTemplate();
        var presenter = new ContentPresenter { ContentTemplate = template };
        items.Prepare(presenter, ItemText);
        var actualTemplate = presenter.ContentTemplate;

        await Assert.That(actualTemplate).IsSameReferenceAs(template);
    }

    /// <summary>Verifies item changes are reported before layout independently of container generation.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task LocalItemChangesRaiseCallbacksBeforeMeasure()
    {
        var items = new ItemsControlProbe();
        _ = items.Items.Add(ItemText);
        _ = items.Items.Remove(ItemText);

        await Assert.That(items.ItemChangeActions).IsEquivalentTo(
            [System.Collections.Specialized.NotifyCollectionChangedAction.Add, System.Collections.Specialized.NotifyCollectionChangedAction.Remove],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(items.PrepareCount).IsEqualTo(0);
    }

    /// <summary>Verifies generated items are prepared once across repeated measurements.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task GeneratedContainerIsPreparedOnceAcrossRepeatedMeasure()
    {
        var items = new ItemsControlProbe
        {
            ItemTemplate = new DataTemplate { Factory = static _ => new Border() }
        };
        _ = items.Items.Add(ItemText);

        items.Measure(new(AvailableSize, AvailableSize));
        var firstPrepareCount = items.PrepareCount;
        items.Measure(new(AvailableSize, AvailableSize));

        await Assert.That(firstPrepareCount).IsEqualTo(1);
        await Assert.That(items.PrepareCount).IsEqualTo(firstPrepareCount);
        await Assert.That(items.LastPreparedDataContext).IsEqualTo(ItemText);
    }

    /// <summary>Disconnects generated context and content immediately when its item is removed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemovedGeneratedContainerDisconnectsItsDataContext()
    {
        var items = new ItemsControlProbe
        {
            ItemTemplate = new DataTemplate { Factory = static _ => new Border() }
        };
        _ = items.Items.Add(ItemText);
        items.Measure(new(AvailableSize, AvailableSize));
        var presenter = (ContentPresenter)items.LastPreparedContainer!;

        _ = items.Items.Remove(ItemText);

        await Assert.That(presenter.DataContext?.ToString()).IsEqualTo(DisconnectedItemMarker);
        await Assert.That(presenter.DataContext).IsSameReferenceAs(presenter.Content);
        await Assert.That(presenter.VisualParent).IsNull();
        await Assert.That(items.ClearCountAtLastItemChange).IsEqualTo(1);
        await Assert.That(items.DataContextBeforeClear).IsEqualTo(ItemText);
        await Assert.That(items.DataContextAfterClear).IsSameReferenceAs(presenter.Content);
        presenter.Measure(new(AvailableSize, AvailableSize));
        await Assert.That(presenter.VisualChildren).IsEmpty();
    }

    /// <summary>Verifies removing an item releases its direct UI element for reuse.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task RemovedOwnContainerCanBeAttachedToAnotherPanel()
    {
        var items = new ItemsControlProbe();
        var canvas = new Canvas();
        _ = items.Items.Add(canvas);
        items.Measure(new(AvailableSize, AvailableSize));
        _ = items.Items.Remove(canvas);
        var parentAfterRemoval = canvas.VisualParent;
        var clearCountAtNotification = items.ClearCountAtLastItemChange;
        var replacement = new Canvas();

        _ = replacement.Children.Add(canvas);

        await Assert.That(canvas.VisualParent).IsSameReferenceAs(replacement);
        await Assert.That(parentAfterRemoval).IsNull();
        await Assert.That(clearCountAtNotification).IsEqualTo(1);
    }

    /// <summary>Exposes and observes the protected item container lifecycle callbacks.</summary>
    private sealed class ItemsControlProbe : ItemsControl
    {
        /// <summary>Stores the item change actions observed by the probe.</summary>
        private readonly List<System.Collections.Specialized.NotifyCollectionChangedAction> _itemChangeActions = [];

        /// <summary>Gets the observed item collection actions.</summary>
        public IReadOnlyList<System.Collections.Specialized.NotifyCollectionChangedAction> ItemChangeActions => _itemChangeActions;

        /// <summary>Gets the number of preparations observed.</summary>
        public int PrepareCount { get; private set; }

        /// <summary>Gets the number of factory calls observed.</summary>
        public int FactoryCount { get; private set; }

        /// <summary>Gets the number of ownership checks observed.</summary>
        public int OwnContainerCheckCount { get; private set; }

        /// <summary>Gets the number of clear calls observed.</summary>
        public int ClearCount { get; private set; }

        /// <summary>Gets the clear count observed before the latest item notification.</summary>
        public int ClearCountAtLastItemChange { get; private set; }

        /// <summary>Gets the context available before the latest preparation callback.</summary>
        public object? LastPreparedDataContext { get; private set; }

        /// <summary>Gets the most recently prepared container.</summary>
        public DependencyObject? LastPreparedContainer { get; private set; }

        /// <summary>Gets the context available before the latest base clear callback.</summary>
        public object? DataContextBeforeClear { get; private set; }

        /// <summary>Gets the context available after the latest base clear callback.</summary>
        public object? DataContextAfterClear { get; private set; }

        /// <summary>Creates a container through the base implementation.</summary>
        /// <returns>The created container.</returns>
        public DependencyObject CreateContainer() => GetContainerForItemOverride();

        /// <summary>Checks container ownership through the base implementation.</summary>
        /// <param name="item">The item to classify.</param>
        /// <returns>Whether the item is its own container.</returns>
        public bool IsOwnContainer(object item) => IsItemItsOwnContainerOverride(item);

        /// <summary>Prepares a container through the base implementation.</summary>
        /// <param name="element">The container to prepare.</param>
        /// <param name="item">The item to display.</param>
        public void Prepare(DependencyObject element, object item) => PrepareContainerForItemOverride(element, item);

        /// <summary>Clears a container through the base implementation.</summary>
        /// <param name="element">The container to clear.</param>
        /// <param name="item">The item previously displayed.</param>
        public void Clear(DependencyObject element, object item) => ClearContainerForItemOverride(element, item);

        /// <inheritdoc/>
        protected override DependencyObject GetContainerForItemOverride()
        {
            FactoryCount++;
            return base.GetContainerForItemOverride();
        }

        /// <inheritdoc/>
        protected override bool IsItemItsOwnContainerOverride(object item)
        {
            OwnContainerCheckCount++;
            return base.IsItemItsOwnContainerOverride(item);
        }

        /// <inheritdoc/>
        protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
        {
            LastPreparedContainer = element;
            LastPreparedDataContext = (element as FrameworkElement)?.DataContext;
            PrepareCount++;
            base.PrepareContainerForItemOverride(element, item);
        }

        /// <inheritdoc/>
        protected override void ClearContainerForItemOverride(DependencyObject element, object item)
        {
            DataContextBeforeClear = (element as FrameworkElement)?.DataContext;
            ClearCount++;
            base.ClearContainerForItemOverride(element, item);
            DataContextAfterClear = (element as FrameworkElement)?.DataContext;
        }

        /// <inheritdoc/>
        protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            ClearCountAtLastItemChange = ClearCount;
            _itemChangeActions.Add(e.Action);
            base.OnItemsChanged(e);
        }
    }
}
