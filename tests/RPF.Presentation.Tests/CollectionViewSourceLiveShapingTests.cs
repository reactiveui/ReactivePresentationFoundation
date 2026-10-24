// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical source-level live-shaping configuration and publication.</summary>
public sealed class CollectionViewSourceLiveShapingTests
{
    /// <summary>The first configured property.</summary>
    private const string FirstProperty = "Name";

    /// <summary>The second configured property.</summary>
    private const string SecondProperty = "Category";

    /// <summary>The third configured property.</summary>
    private const string ThirdProperty = "Rank";

    /// <summary>The property initially installed directly on a view.</summary>
    private const string ExistingProperty = "Existing";

    /// <summary>The number of configured property names.</summary>
    private const int PairCount = 2;

    /// <summary>The initial, disabled, and enabled setter calls.</summary>
    private const int ToggleAssignmentCount = 3;

    /// <summary>The property-list serialization separator.</summary>
    private const string PropertySeparator = ",";

    /// <summary>The number of exercised collection mutations.</summary>
    private const int MutationCount = 5;

    /// <summary>The distinct canonical live-shaping modes.</summary>
    public enum LiveMode
    {
        /// <summary>Live sorting.</summary>
        Sorting,

        /// <summary>Live filtering.</summary>
        Filtering,

        /// <summary>Live grouping.</summary>
        Grouping,
    }

    /// <summary>Dependency properties retain canonical names, types, owners, defaults, and write access.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task DependencyPropertiesHaveCanonicalMetadata(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var requested = RequestedProperty(mode);
        var capability = CapabilityProperty(mode);
        var actual = ActualProperty(mode);
        await CheckProperty(requested, $"IsLive{mode}Requested", typeof(bool), false, false);
        await CheckProperty(capability, $"CanChangeLive{mode}", typeof(bool), false, true);
        await CheckProperty(actual, $"IsLive{mode}", typeof(bool?), null, true);
        await Assert.That(ReadRequested(source, mode)).IsFalse();
        await Assert.That(ReadCapability(source, mode)).IsFalse();
        await Assert.That(ReadActual(source, mode)).IsNull();
        await Assert.That(() => source.SetValue(capability, true)).Throws<InvalidOperationException>();
        await Assert.That(() => source.SetValue(actual, true)).Throws<InvalidOperationException>();
        await Assert.That(() => source.ClearValue(capability)).Throws<InvalidOperationException>();
        await Assert.That(() => source.ClearValue(actual)).Throws<InvalidOperationException>();
        source.SetValue(requested, true);
        await Assert.That(ReadRequested(source, mode)).IsTrue();
        source.ClearValue(requested);
        await Assert.That(ReadRequested(source, mode)).IsFalse();
    }

    /// <summary>Property-name collections are stable, initially empty, and independent for each owner and mode.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task PropertyCollectionsHaveIndependentStableIdentity(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var other = new CollectionViewSource();
        var properties = SourceProperties(source, mode);
        await Assert.That(properties.Count).IsEqualTo(0);
        await Assert.That((object)SourceProperties(source, mode)).IsSameReferenceAs(properties);
        await Assert.That(ReferenceEquals(properties, SourceProperties(other, mode))).IsFalse();
        properties.Add(FirstProperty);
        await Assert.That(SourceProperties(other, mode).Count).IsEqualTo(0);
        await Assert.That(source.LiveSortingProperties.Count + source.LiveFilteringProperties.Count + source.LiveGroupingProperties.Count).IsEqualTo(1);
        await Assert.That(typeof(CollectionViewSource).GetProperty($"Live{mode}Properties")!.PropertyType).IsEqualTo(typeof(ObservableCollection<string>));
        await Assert.That(typeof(CollectionViewSource).GetField($"Live{mode}PropertiesProperty")).IsNull();
    }

    /// <summary>Requested configuration is copied and disabling it clears only the view's property list.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task RequestedModesCopyNamesAndClearThemWhenDisabled(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var state = ViewState(factory.View, mode);
        state.Properties.Add(ExistingProperty);
        SourceProperties(source, mode).Add(FirstProperty);
        SourceProperties(source, mode).Add(SecondProperty);
        SetRequested(source, mode, true);
        source.Source = factory;
        await Assert.That(state.LastRequested).IsTrue();
        await Assert.That(string.Join(PropertySeparator, state.Properties)).IsEqualTo($"{FirstProperty},{SecondProperty}");
        await Assert.That(ReadCapability(source, mode)).IsTrue();
        await Assert.That(ReadActual(source, mode)).IsFalse();
        SetRequested(source, mode, false);
        await Assert.That(state.LastRequested).IsFalse();
        await Assert.That(state.Properties.Count).IsEqualTo(0);
        await Assert.That(SourceProperties(source, mode).Count).IsEqualTo(PairCount);
        SetRequested(source, mode, true);
        await Assert.That(state.Properties.Count).IsEqualTo(PairCount);
        await Assert.That(state.Assignments).IsEqualTo(ToggleAssignmentCount);
    }

    /// <summary>A locked mode publishes its actual state without modifying its setter or property names.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <param name="actual">The actual state reported by the locked view.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting, null)]
    [Arguments(LiveMode.Sorting, true)]
    [Arguments(LiveMode.Sorting, false)]
    [Arguments(LiveMode.Filtering, null)]
    [Arguments(LiveMode.Filtering, true)]
    [Arguments(LiveMode.Filtering, false)]
    [Arguments(LiveMode.Grouping, null)]
    [Arguments(LiveMode.Grouping, true)]
    [Arguments(LiveMode.Grouping, false)]
    public async Task LockedModesPublishActualStateWithoutConfiguration(LiveMode mode, bool? actual)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var state = ViewState(factory.View, mode);
        state.CanChange = false;
        state.Actual = actual;
        state.Properties.Add(ExistingProperty);
        SourceProperties(source, mode).Add(FirstProperty);
        SetRequested(source, mode, true);
        source.Source = factory;
        await Assert.That(ReadCapability(source, mode)).IsFalse();
        await Assert.That(ReadActual(source, mode)).IsEqualTo(actual);
        await Assert.That(state.Assignments).IsEqualTo(0);
        await Assert.That(string.Join(PropertySeparator, state.Properties)).IsEqualTo(ExistingProperty);
    }

    /// <summary>A changeable view can report an unknown state independently of its requested setting.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task ChangeableModesPublishNullableActualState(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var state = ViewState(factory.View, mode);
        state.Actual = null;
        SetRequested(source, mode, true);
        source.Source = factory;
        await Assert.That(ReadRequested(source, mode)).IsTrue();
        await Assert.That(ReadCapability(source, mode)).IsTrue();
        await Assert.That(ReadActual(source, mode)).IsNull();
        await Assert.That(state.Assignments).IsEqualTo(1);
    }

    /// <summary>An ordinary view resets published capability and actual state while preserving requested configuration.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task OrdinaryViewsResetPublishedLiveState(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        ViewState(factory.View, mode).Actual = true;
        SetRequested(source, mode, true);
        SourceProperties(source, mode).Add(FirstProperty);
        source.Source = factory;
        await Assert.That(ReadActual(source, mode)).IsTrue();
        source.Source = new ArrayList { FirstProperty };
        await Assert.That(ReadCapability(source, mode)).IsFalse();
        await Assert.That(ReadActual(source, mode)).IsNull();
        await Assert.That(ReadRequested(source, mode)).IsTrue();
        await Assert.That(SourceProperties(source, mode).Count).IsEqualTo(1);
    }

    /// <summary>All observable property-list mutations immediately forward configuration.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task CollectionMutationsForwardEachConfigurationChange(LiveMode mode)
    {
        var source = new CollectionViewSource();
        SetRequested(source, mode, true);
        var properties = SourceProperties(source, mode);
        properties.Add(FirstProperty);
        properties.Add(SecondProperty);
        var factory = new LiveFactory();
        source.Source = factory;
        var state = ViewState(factory.View, mode);
        var initial = state.Assignments;
        properties.Add(ThirdProperty);
        properties[0] = ExistingProperty;
        properties.Move(0, 1);
        properties.RemoveAt(0);
        properties.Clear();
        await Assert.That(state.Assignments).IsEqualTo(initial + MutationCount);
        await Assert.That(state.Properties.Count).IsEqualTo(0);
        await Assert.That((object)source.View).IsSameReferenceAs(factory.View);
    }

    /// <summary>Source deferral coalesces requested and property-list changes into a single application.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task DeferredChangesApplyOnceAtTheOutermostBoundary(LiveMode mode)
    {
        var factory = new LiveFactory();
        var source = new CollectionViewSource { Source = factory };
        var state = ViewState(factory.View, mode);
        var initial = state.Assignments;
        using (source.DeferRefresh())
        {
            SetRequested(source, mode, true);
            using (source.DeferRefresh())
            {
                SourceProperties(source, mode).Add(FirstProperty);
                SourceProperties(source, mode).Add(SecondProperty);
            }

            await Assert.That(state.Assignments).IsEqualTo(initial);
            await Assert.That(state.Properties.Count).IsEqualTo(0);
        }

        await Assert.That(state.Assignments).IsEqualTo(initial + 1);
        await Assert.That(string.Join(PropertySeparator, state.Properties)).IsEqualTo($"{FirstProperty},{SecondProperty}");
    }

    /// <summary>Returning to an owner-cached view reapplies the newer property-list configuration.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task CachedViewsReceiveConfigurationChangesMadeWhileAway(LiveMode mode)
    {
        var first = new LiveFactory();
        var second = new LiveFactory();
        var source = new CollectionViewSource();
        SetRequested(source, mode, true);
        SourceProperties(source, mode).Add(FirstProperty);
        source.Source = first;
        var state = ViewState(first.View, mode);
        var initial = state.Assignments;
        source.Source = second;
        SourceProperties(source, mode).Add(SecondProperty);
        await Assert.That(state.Assignments).IsEqualTo(initial);
        source.Source = first;
        await Assert.That((object)source.View).IsSameReferenceAs(first.View);
        await Assert.That(first.Calls).IsEqualTo(1);
        await Assert.That(state.Assignments).IsEqualTo(initial + 1);
        await Assert.That(string.Join(PropertySeparator, state.Properties)).IsEqualTo($"{FirstProperty},{SecondProperty}");
    }

    /// <summary>A throwing live setter leaves its candidate unpublished and its own actual state untouched.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task SetterFailureOccursBeforeViewAndModeStatePublication(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var expected = new InvalidOperationException("live setter failure");
        ViewState(factory.View, mode).Configuring = () => throw expected;
        SetRequested(source, mode, true);
        var failure = await Assert.That(() => source.Source = factory).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsNull();
        await Assert.That(ReadCapability(source, mode)).IsFalse();
        await Assert.That(ReadActual(source, mode)).IsNull();
    }

    /// <summary>A throwing property-list callback prevents publishing the candidate and its mode's actual state.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task PropertyListFailureOccursBeforePublication(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var expected = new InvalidOperationException("live properties failure");
        ViewState(factory.View, mode).Properties.CollectionChanged += (_, _) => throw expected;
        var failure = await Assert.That(() => source.Source = factory).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.GetValue(CollectionViewSource.ViewProperty)).IsNull();
        await Assert.That(ReadCapability(source, mode)).IsFalse();
        await Assert.That(ReadActual(source, mode)).IsNull();
    }

    /// <summary>Actual state is published after configuring each mode and before disposing the view defer token.</summary>
    /// <param name="mode">The live-shaping mode.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(LiveMode.Sorting)]
    [Arguments(LiveMode.Filtering)]
    [Arguments(LiveMode.Grouping)]
    public async Task ActualStatePublishesInsideViewDeferralBeforeViewPublication(LiveMode mode)
    {
        var source = new CollectionViewSource();
        var factory = new LiveFactory();
        var state = ViewState(factory.View, mode);
        var actualDuringSetter = (bool?)true;
        var actualAtDispose = (bool?)true;
        var publishedDuringSetter = true;
        var publishedAtDispose = true;
        state.Configuring = () =>
        {
            actualDuringSetter = ReadActual(source, mode);
            publishedDuringSetter = source.GetValue(CollectionViewSource.ViewProperty) is not null;
        };
        factory.View.EndingDefer = () =>
        {
            actualAtDispose = ReadActual(source, mode);
            publishedAtDispose = source.GetValue(CollectionViewSource.ViewProperty) is not null;
        };
        SetRequested(source, mode, true);
        source.Source = factory;
        await Assert.That(actualDuringSetter).IsNull();
        await Assert.That(publishedDuringSetter).IsFalse();
        await Assert.That(actualAtDispose).IsFalse();
        await Assert.That(publishedAtDispose).IsFalse();
        await Assert.That((object)source.View).IsSameReferenceAs(factory.View);
    }

    /// <summary>Checks a live dependency property's complete registration metadata.</summary>
    /// <param name="property">The registered property.</param>
    /// <param name="name">The canonical name.</param>
    /// <param name="type">The canonical value type.</param>
    /// <param name="value">The default value.</param>
    /// <param name="readOnly">Whether writes require a private key.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CheckProperty(DependencyProperty property, string name, Type type, object? value, bool readOnly)
    {
        await Assert.That(property.Name).IsEqualTo(name);
        await Assert.That(property.PropertyType).IsEqualTo(type);
        await Assert.That(property.OwnerType).IsEqualTo(typeof(CollectionViewSource));
        await Assert.That(property.DefaultMetadata.DefaultValue).IsEqualTo(value);
        await Assert.That(property.ReadOnly).IsEqualTo(readOnly);
        await Assert.That(typeof(CollectionViewSource).GetProperty(name)!.PropertyType).IsEqualTo(type);
    }

    /// <summary>Returns a mode's requested dependency property.</summary>
    /// <param name="mode">The live mode.</param>
    /// <returns>The requested property.</returns>
    private static DependencyProperty RequestedProperty(LiveMode mode) => mode switch
    {
        LiveMode.Sorting => CollectionViewSource.IsLiveSortingRequestedProperty,
        LiveMode.Filtering => CollectionViewSource.IsLiveFilteringRequestedProperty,
        _ => CollectionViewSource.IsLiveGroupingRequestedProperty,
    };

    /// <summary>Returns a mode's capability dependency property.</summary>
    /// <param name="mode">The live mode.</param>
    /// <returns>The capability property.</returns>
    private static DependencyProperty CapabilityProperty(LiveMode mode) => mode switch
    {
        LiveMode.Sorting => CollectionViewSource.CanChangeLiveSortingProperty,
        LiveMode.Filtering => CollectionViewSource.CanChangeLiveFilteringProperty,
        _ => CollectionViewSource.CanChangeLiveGroupingProperty,
    };

    /// <summary>Returns a mode's actual-state dependency property.</summary>
    /// <param name="mode">The live mode.</param>
    /// <returns>The actual-state property.</returns>
    private static DependencyProperty ActualProperty(LiveMode mode) => mode switch
    {
        LiveMode.Sorting => CollectionViewSource.IsLiveSortingProperty,
        LiveMode.Filtering => CollectionViewSource.IsLiveFilteringProperty,
        _ => CollectionViewSource.IsLiveGroupingProperty,
    };

    /// <summary>Reads the requested state through its CLR wrapper.</summary>
    /// <param name="source">The configured owner.</param>
    /// <param name="mode">The live mode.</param>
    /// <returns>The requested state.</returns>
    private static bool ReadRequested(CollectionViewSource source, LiveMode mode) => mode switch
    {
        LiveMode.Sorting => source.IsLiveSortingRequested,
        LiveMode.Filtering => source.IsLiveFilteringRequested,
        _ => source.IsLiveGroupingRequested,
    };

    /// <summary>Reads capability through its CLR wrapper.</summary>
    /// <param name="source">The configured owner.</param>
    /// <param name="mode">The live mode.</param>
    /// <returns>The published capability.</returns>
    private static bool ReadCapability(CollectionViewSource source, LiveMode mode) => mode switch
    {
        LiveMode.Sorting => source.CanChangeLiveSorting,
        LiveMode.Filtering => source.CanChangeLiveFiltering,
        _ => source.CanChangeLiveGrouping,
    };

    /// <summary>Reads actual state through its CLR wrapper.</summary>
    /// <param name="source">The configured owner.</param>
    /// <param name="mode">The live mode.</param>
    /// <returns>The published actual state.</returns>
    private static bool? ReadActual(CollectionViewSource source, LiveMode mode) => mode switch
    {
        LiveMode.Sorting => source.IsLiveSorting,
        LiveMode.Filtering => source.IsLiveFiltering,
        _ => source.IsLiveGrouping,
    };

    /// <summary>Writes requested state through its CLR wrapper.</summary>
    /// <param name="source">The configured owner.</param>
    /// <param name="mode">The live mode.</param>
    /// <param name="value">The requested value.</param>
    private static void SetRequested(CollectionViewSource source, LiveMode mode, bool value)
    {
        if (mode == LiveMode.Sorting)
        {
            source.IsLiveSortingRequested = value;
            return;
        }

        if (mode == LiveMode.Filtering)
        {
            source.IsLiveFilteringRequested = value;
            return;
        }

        source.IsLiveGroupingRequested = value;
    }

    /// <summary>Gets source property names through the CLR collection getter.</summary>
    /// <param name="source">The configured owner.</param>
    /// <param name="mode">The live mode.</param>
    /// <returns>The stable collection.</returns>
    private static ObservableCollection<string> SourceProperties(CollectionViewSource source, LiveMode mode) => mode switch
    {
        LiveMode.Sorting => source.LiveSortingProperties,
        LiveMode.Filtering => source.LiveFilteringProperties,
        _ => source.LiveGroupingProperties,
    };

    /// <summary>Gets the independently controlled view mode state.</summary>
    /// <param name="view">The fixture view.</param>
    /// <param name="mode">The live mode.</param>
    /// <returns>The mode state.</returns>
    private static LiveState ViewState(CountingLiveView view, LiveMode mode) => mode switch
    {
        LiveMode.Sorting => view.Sorting,
        LiveMode.Filtering => view.Filtering,
        _ => view.Grouping,
    };

    /// <summary>Stores controllable capabilities, actual states, and configuration observations.</summary>
    private sealed class LiveState
    {
        /// <summary>Initializes a new instance of the <see cref="LiveState"/> class with a reported false state.</summary>
        public LiveState()
        {
            Actual = false;
        }

        /// <summary>Gets or sets whether the view mode accepts configuration.</summary>
        public bool CanChange { get; set; } = true;

        /// <summary>Gets or sets the actual value independently of the requested value.</summary>
        public bool? Actual { get; set; }

        /// <summary>Gets the last value assigned to the live setter.</summary>
        public bool? LastRequested { get; private set; }

        /// <summary>Gets the number of live setter calls.</summary>
        public int Assignments { get; private set; }

        /// <summary>Gets the destination property list.</summary>
        public ObservableCollection<string> Properties { get; } = [];

        /// <summary>Gets or sets the callback invoked by the live setter.</summary>
        public Action? Configuring { get; set; }

        /// <summary>Records a live setter invocation without changing the reported actual value.</summary>
        /// <param name="value">The requested value.</param>
        public void Configure(bool? value)
        {
            Configuring?.Invoke();
            LastRequested = value;
            Assignments++;
        }
    }

    /// <summary>An enumerable factory admitted by the source contract.</summary>
    private sealed class LiveFactory : IEnumerable, ICollectionViewFactory
    {
        /// <summary>Gets the factory's stable view.</summary>
        public CountingLiveView View { get; } = new();

        /// <summary>Gets the number of actual factory calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public ICollectionView CreateView()
        {
            Calls++;
            return View;
        }

        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => View.SourceCollection.GetEnumerator();
    }

    /// <summary>A real collection view implementing the canonical live-shaping interface.</summary>
    private sealed class CountingLiveView : CollectionView, ICollectionViewLiveShaping
    {
        /// <summary>Initializes a new instance of the <see cref="CountingLiveView"/> class.</summary>
        public CountingLiveView()
            : base(new ArrayList { FirstProperty })
        {
        }

        /// <summary>Gets the sorting mode state.</summary>
        public LiveState Sorting { get; } = new();

        /// <summary>Gets the filtering mode state.</summary>
        public LiveState Filtering { get; } = new();

        /// <summary>Gets the grouping mode state.</summary>
        public LiveState Grouping { get; } = new();

        /// <summary>Gets or sets the callback invoked before the underlying defer token is disposed.</summary>
        public Action? EndingDefer { get; set; }

        /// <inheritdoc/>
        public bool CanChangeLiveSorting => Sorting.CanChange;

        /// <inheritdoc/>
        public bool CanChangeLiveFiltering => Filtering.CanChange;

        /// <inheritdoc/>
        public bool CanChangeLiveGrouping => Grouping.CanChange;

        /// <inheritdoc/>
        public bool? IsLiveSorting
        {
            get => Sorting.Actual;
            set => Sorting.Configure(value);
        }

        /// <inheritdoc/>
        public bool? IsLiveFiltering
        {
            get => Filtering.Actual;
            set => Filtering.Configure(value);
        }

        /// <inheritdoc/>
        public bool? IsLiveGrouping
        {
            get => Grouping.Actual;
            set => Grouping.Configure(value);
        }

        /// <inheritdoc/>
        public ObservableCollection<string> LiveSortingProperties => Sorting.Properties;

        /// <inheritdoc/>
        public ObservableCollection<string> LiveFilteringProperties => Filtering.Properties;

        /// <inheritdoc/>
        public ObservableCollection<string> LiveGroupingProperties => Grouping.Properties;

        /// <inheritdoc/>
        public override IDisposable DeferRefresh() => new ObservedDefer(base.DeferRefresh(), EndingDefer);
    }

    /// <summary>Observes the canonical live-state publication point inside the view deferral.</summary>
    /// <param name="inner">The real view's defer token.</param>
    /// <param name="ending">The optional observation callback.</param>
    private sealed class ObservedDefer(IDisposable inner, Action? ending) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose()
        {
            ending?.Invoke();
            inner.Dispose();
        }
    }
}
