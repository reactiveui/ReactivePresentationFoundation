// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF-compatible linear-gradient metadata, ownership, cloning, and freezing.</summary>
public sealed class GradientBrushTests
{
    /// <summary>The number of stops created by two-color constructors.</summary>
    private const int TwoStops = 2;

    /// <summary>The initial capacity used by collection contract checks.</summary>
    private const int InitialCapacity = 2;

    /// <summary>The minimum number of expected collection change notifications.</summary>
    private const int MinimumCollectionChanges = 4;

    /// <summary>The angle used to verify unit-circle endpoint projection.</summary>
    private const double RightAngle = 90;

    /// <summary>The tolerance used for trigonometric comparisons.</summary>
    private const double PointTolerance = 0.0000001;

    /// <summary>The stop offset used by clone and mutation checks.</summary>
    private const double QuarterOffset = 0.25;

    /// <summary>The midpoint stop offset.</summary>
    private const double HalfOffset = 0.5;

    /// <summary>The second inherited stop offset used after reparenting.</summary>
    private const double ThreeQuarterOffset = 0.75;

    /// <summary>An undefined enum backing value.</summary>
    private const int UndefinedEnumValue = 99;

    /// <summary>A private identity used for nested DynamicResource checks.</summary>
    private static readonly object DynamicAccentKey = new();

    /// <summary>The explicit constructor start point.</summary>
    private static readonly Point ExplicitStart = new(0.2, 0.3);

    /// <summary>The explicit constructor end point.</summary>
    private static readonly Point ExplicitEnd = new(0.8, 0.7);

    /// <summary>Checks documented defaults and the owner-specific mutable stop collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsUseOwnerSpecificMutableStopCollections()
    {
        var metadataDefault = (GradientStopCollection)GradientBrush.GradientStopsProperty.GetMetadata(typeof(GradientBrush)).DefaultValue!;
        var first = new LinearGradientBrush();
        var second = new LinearGradientBrush();
        await Assert.That(metadataDefault.IsFrozen).IsTrue();
        await Assert.That(first.MappingMode).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
        await Assert.That(first.SpreadMethod).IsEqualTo(GradientSpreadMethod.Pad);
        await Assert.That(first.ColorInterpolationMode).IsEqualTo(ColorInterpolationMode.SRgbLinearInterpolation);
        await Assert.That(first.StartPoint).IsEqualTo(new(0, 0));
        await Assert.That(first.EndPoint).IsEqualTo(new(1, 1));
        await Assert.That(first.GradientStops).IsNotSameReferenceAs(second.GradientStops);
        await Assert.That(first.GradientStops.IsFrozen).IsFalse();
        await Assert.That(first.HasLocalValue(GradientBrush.GradientStopsProperty)).IsFalse();

        first.GradientStops.Add(new(Colors.Red, 0));

        await Assert.That(first.HasLocalValue(GradientBrush.GradientStopsProperty)).IsTrue();
        await Assert.That(first.GradientStops.Count).IsEqualTo(1);
        await Assert.That(second.GradientStops.Count).IsEqualTo(0);
    }

    /// <summary>Checks every public constructor family and WPF angle projection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsPreserveStopsAndEndpoints()
    {
        var angled = new LinearGradientBrush(Colors.Red, Colors.Blue, RightAngle);
        var stops = new GradientStopCollection([new(Colors.White, 0), new(Colors.Black, 1)]);
        var explicitPoints = new LinearGradientBrush(stops, ExplicitStart, ExplicitEnd);
        await Assert.That(angled.GradientStops.Count).IsEqualTo(TwoStops);
        await Assert.That(angled.GradientStops[0].Color).IsEqualTo(Colors.Red);
        await Assert.That(angled.GradientStops[1].Color).IsEqualTo(Colors.Blue);
        await Assert.That(Math.Abs(angled.EndPoint.X)).IsLessThan(PointTolerance);
        await Assert.That(Math.Abs(angled.EndPoint.Y - 1)).IsLessThan(PointTolerance);
        await Assert.That(explicitPoints.GradientStops).IsSameReferenceAs(stops);
        await Assert.That(explicitPoints.StartPoint).IsEqualTo(ExplicitStart);
        await Assert.That(explicitPoints.EndPoint).IsEqualTo(ExplicitEnd);
    }

    /// <summary>Checks nested changes flow through the graph and copies remain independent.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedStopsInvalidateAndCloneAsIndependentGraph()
    {
        var sourceStop = new GradientStop(Colors.Red, 0);
        var sourceStops = new GradientStopCollection([sourceStop]);
        var source = new LinearGradientBrush(sourceStops, new(0, 0), new(1, 0));
        var changes = 0;
        source.Changed += (_, _) => changes++;

        sourceStop.Color = Colors.Blue;
        sourceStop.Offset = QuarterOffset;
        var clone = source.Clone();
        clone.GradientStops[0].Color = Colors.White;

        await Assert.That(changes).IsEqualTo(TwoStops);
        await Assert.That(clone.GradientStops).IsNotSameReferenceAs(source.GradientStops);
        await Assert.That(clone.GradientStops[0]).IsNotSameReferenceAs(sourceStop);
        await Assert.That(sourceStop.Color).IsEqualTo(Colors.Blue);
        await Assert.That(sourceStop.Offset).IsEqualTo(QuarterOffset);
    }

    /// <summary>Checks nested stops refresh inherited values when the shared brush graph is detached and reparented.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedStopsFollowBrushInheritanceContextAcrossOwners()
    {
        var stop = new GradientStop(Colors.Red, 0);
        var brush = new LinearGradientBrush(new GradientStopCollection([stop]), new(0, 0), new(1, 0));
        var firstContext = new { Value = QuarterOffset };
        var secondContext = new { Value = ThreeQuarterOffset };
        _ = BindingOperations.SetBinding(stop, GradientStop.OffsetProperty, new Binding(nameof(firstContext.Value)));
        var first = new Border { DataContext = firstContext, Background = brush };

        var inheritedFirst = stop.Offset;
        first.DataContext = null;
        var nullContext = stop.Offset;
        first.DataContext = firstContext;
        var restoredContext = stop.Offset;
        first.Background = null;
        var detached = stop.Offset;
        var second = new Border { DataContext = secondContext, Background = brush };
        var inheritedSecond = stop.Offset;

        await Assert.That(inheritedFirst).IsEqualTo(QuarterOffset);
        await Assert.That(nullContext).IsEqualTo(default(double));
        await Assert.That(restoredContext).IsEqualTo(QuarterOffset);
        await Assert.That(detached).IsEqualTo(QuarterOffset);
        await Assert.That(inheritedSecond).IsEqualTo(ThreeQuarterOffset);
        GC.KeepAlive(second);
    }

    /// <summary>Checks WPF binding participation in Freezable freeze and copy operations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BoundStopsBlockFreezeAndCloneAccordingToWpf()
    {
        var source = new OffsetSource(QuarterOffset);
        var stop = new GradientStop(Colors.Red, 0);
        _ = BindingOperations.SetBinding(
            stop,
            GradientStop.OffsetProperty,
            new Binding(nameof(OffsetSource.Value)) { Source = source });

        var clone = stop.Clone();
        var currentClone = stop.CloneCurrentValue();
        var currentFrozen = (GradientStop)stop.GetCurrentValueAsFrozen();
        source.Value = ThreeQuarterOffset;

        await Assert.That(stop.CanFreeze).IsFalse();
        await Assert.That(() => stop.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(() => stop.GetAsFrozen()).Throws<InvalidOperationException>();
        await Assert.That(BindingOperations.IsDataBound(clone, GradientStop.OffsetProperty)).IsTrue();
        await Assert.That(BindingOperations.IsDataBound(currentClone, GradientStop.OffsetProperty)).IsFalse();
        await Assert.That(BindingOperations.IsDataBound(currentFrozen, GradientStop.OffsetProperty)).IsFalse();
        await Assert.That(clone.Offset).IsEqualTo(ThreeQuarterOffset);
        await Assert.That(currentClone.Offset).IsEqualTo(QuarterOffset);
        await Assert.That(currentFrozen.Offset).IsEqualTo(QuarterOffset);
        await Assert.That(clone.CanFreeze).IsFalse();
        await Assert.That(currentClone.CanFreeze).IsTrue();
        await Assert.That(currentFrozen.IsFrozen).IsTrue();
    }

    /// <summary>Checks a stop resolves DynamicResource through its brush owner and tracks owner changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceStopsFollowBrushOwnerScopesAndReparenting()
    {
        var stop = CreateDynamicResourceStop();
        var brush = new LinearGradientBrush(new GradientStopCollection([stop]), new(0, 0), new(1, 0));
        var first = new Border();
        first.Resources[DynamicAccentKey] = Colors.Red;
        first.Background = brush;

        var firstValue = stop.Color;
        first.Resources[DynamicAccentKey] = Colors.LimeGreen;
        var firstReplacement = stop.Color;
        first.Background = null;
        var detached = stop.Color;
        first.Resources[DynamicAccentKey] = Colors.Yellow;
        var detachedAfterMutation = stop.Color;

        var second = new Border();
        second.Resources[DynamicAccentKey] = Colors.Blue;
        second.Background = brush;
        var secondValue = stop.Color;
        second.Resources[DynamicAccentKey] = Colors.Orange;
        var secondReplacement = stop.Color;

        await Assert.That(firstValue).IsEqualTo(Colors.Red);
        await Assert.That(firstReplacement).IsEqualTo(Colors.LimeGreen);
        await Assert.That(detached).IsEqualTo(Colors.Transparent);
        await Assert.That(detachedAfterMutation).IsEqualTo(Colors.Transparent);
        await Assert.That(secondValue).IsEqualTo(Colors.Blue);
        await Assert.That(secondReplacement).IsEqualTo(Colors.Orange);
    }

    /// <summary>Checks DynamicResource expressions follow WPF clone, current-value, and freeze semantics.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourceStopsCloneAndFreezeAccordingToWpf()
    {
        var sourceStop = CreateDynamicResourceStop();
        var source = new LinearGradientBrush(new GradientStopCollection([sourceStop]), new(0, 0), new(1, 0));
        var sourceOwner = new Border();
        sourceOwner.Resources[DynamicAccentKey] = Colors.Blue;
        sourceOwner.Background = source;
        _ = sourceStop.Color;

        var clone = source.Clone();
        var currentClone = source.CloneCurrentValue();
        var currentFrozen = (LinearGradientBrush)source.GetCurrentValueAsFrozen();
        var cloneStop = clone.GradientStops[0];
        var currentCloneStop = currentClone.GradientStops[0];
        var currentFrozenStop = currentFrozen.GradientStops[0];

        var cloneDetached = cloneStop.Color;
        var currentSnapshot = currentCloneStop.Color;
        var cloneOwner = new Border();
        cloneOwner.Resources[DynamicAccentKey] = Colors.Purple;
        cloneOwner.Background = clone;
        var cloneAttached = cloneStop.Color;
        cloneOwner.Resources[DynamicAccentKey] = Colors.DeepSkyBlue;
        var cloneReplacement = cloneStop.Color;

        sourceOwner.Resources[DynamicAccentKey] = Colors.Orange;
        var sourceReplacement = sourceStop.Color;

        await Assert.That(cloneDetached).IsEqualTo(Colors.Transparent);
        await Assert.That(currentSnapshot).IsEqualTo(Colors.Blue);
        await Assert.That(cloneAttached).IsEqualTo(Colors.Purple);
        await Assert.That(cloneReplacement).IsEqualTo(Colors.DeepSkyBlue);
        await Assert.That(sourceReplacement).IsEqualTo(Colors.Orange);
        await Assert.That(currentCloneStop.Color).IsEqualTo(Colors.Blue);
        await Assert.That(currentFrozenStop.Color).IsEqualTo(Colors.Blue);
        await Assert.That(source.CanFreeze).IsFalse();
        await Assert.That(clone.CanFreeze).IsFalse();
        await Assert.That(() => source.Freeze()).Throws<InvalidOperationException>();
        await Assert.That(() => source.GetAsFrozen()).Throws<InvalidOperationException>();
        await Assert.That(currentClone.CanFreeze).IsTrue();
        await Assert.That(currentFrozen.IsFrozen).IsTrue();
        currentClone.Freeze();
        await Assert.That(currentClone.IsFrozen).IsTrue();
    }

    /// <summary>Checks volatile nested resources reevaluate on reads without mutating freeze feasibility checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VolatileDynamicResourceStopReevaluatesOutsideFreezeSnapshots()
    {
        var dictionary = new VolatileResourceDictionary
        {
            [DynamicAccentKey] = Colors.Black,
            Replacement = Colors.Red,
        };
        var stop = CreateDynamicResourceStop();
        var brush = new LinearGradientBrush(new GradientStopCollection([stop]), new(0, 0), new(1, 0));
        var owner = new Border { Background = brush };
        owner.Resources.MergedDictionaries.Add(dictionary);

        var first = stop.Color;
        dictionary.Replacement = Colors.Blue;
        var second = stop.Color;
        var callsBeforeFreezeCheck = dictionary.Calls;
        var canFreeze = brush.CanFreeze;

        await Assert.That(first).IsEqualTo(Colors.Red);
        await Assert.That(second).IsEqualTo(Colors.Blue);
        await Assert.That(dictionary.Calls).IsEqualTo(callsBeforeFreezeCheck);
        await Assert.That(canFreeze).IsFalse();
    }

    /// <summary>Checks graph freezing reaches the collection and every nested stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezePublishesEntireGradientGraph()
    {
        var brush = new LinearGradientBrush(Colors.Red, Colors.Blue, new(0, 0), new(1, 0));
        brush.Freeze();
        await Assert.That(brush.IsFrozen).IsTrue();
        await Assert.That(brush.GradientStops.IsFrozen).IsTrue();
        await Assert.That(brush.GradientStops[0].IsFrozen).IsTrue();
        await Assert.That(() => brush.GradientStops[0].Color = Colors.White).Throws<InvalidOperationException>();
        await Assert.That(() => brush.GradientStops.Add(new(Colors.Black, HalfOffset))).Throws<InvalidOperationException>();
    }

    /// <summary>Checks enum dependency properties reject undefined values without changing state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EnumDependencyPropertiesRejectUndefinedValues()
    {
        var brush = new LinearGradientBrush();
        await Assert.That(() => brush.MappingMode = (BrushMappingMode)UndefinedEnumValue).Throws<ArgumentException>();
        await Assert.That(() => brush.SpreadMethod = (GradientSpreadMethod)UndefinedEnumValue).Throws<ArgumentException>();
        await Assert.That(() => brush.ColorInterpolationMode = (ColorInterpolationMode)UndefinedEnumValue).Throws<ArgumentException>();
        await Assert.That(brush.MappingMode).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
        await Assert.That(brush.SpreadMethod).IsEqualTo(GradientSpreadMethod.Pad);
        await Assert.That(brush.ColorInterpolationMode).IsEqualTo(ColorInterpolationMode.SRgbLinearInterpolation);
    }

    /// <summary>Checks WPF invariant formatting and both accepted stop-separator forms.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionFormattingRoundTripsInvariantWpfSyntax()
    {
        var stops = new GradientStopCollection([new(Colors.Red, QuarterOffset), new(Colors.Blue, 1)]);

        var text = stops.ToString(CultureInfo.InvariantCulture);
        var parsed = GradientStopCollection.Parse(text);
        var whitespaceParsed = GradientStopCollection.Parse("Red 0.25 Blue,1");
        var commaParsed = GradientStopCollection.Parse("Red,0.25,Blue,1");

        await Assert.That(text).IsEqualTo("#FFFF0000,0.25 #FF0000FF,1");
        await Assert.That(parsed.Count).IsEqualTo(TwoStops);
        await Assert.That(parsed[0].Color).IsEqualTo(stops[0].Color);
        await Assert.That(parsed[0].Offset).IsEqualTo(QuarterOffset);
        await Assert.That(parsed[1].Color).IsEqualTo(Colors.Blue);
        await Assert.That(whitespaceParsed.Count).IsEqualTo(TwoStops);
        await Assert.That(whitespaceParsed[0].Color).IsEqualTo(Colors.Red);
        await Assert.That(whitespaceParsed[0].Offset).IsEqualTo(QuarterOffset);
        await Assert.That(commaParsed.Count).IsEqualTo(TwoStops);
        await Assert.That(commaParsed[1].Color).IsEqualTo(Colors.Blue);
        await Assert.That(static () => GradientStopCollection.Parse("Red")).Throws<FormatException>();
    }

    /// <summary>Checks generic collection edits, notifications, copying, and enumerator invalidation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenericCollectionContractMatchesOwnedFreezableBehavior()
    {
        var first = new GradientStop(Colors.Red, 0);
        var replacement = new GradientStop(Colors.Blue, HalfOffset);
        var stops = new GradientStopCollection(InitialCapacity);
        var changes = 0;
        stops.Changed += (_, _) => changes++;

        stops.Add(first);
        stops.Insert(0, replacement);
        var enumerator = stops.GetEnumerator();
        await Assert.That(enumerator.MoveNext()).IsTrue();
        await Assert.That(enumerator.Current).IsSameReferenceAs(replacement);
        stops[0] = first;

        await Assert.That(stops.Contains(first)).IsTrue();
        await Assert.That(stops.IndexOf(first)).IsEqualTo(0);
        await Assert.That(() => enumerator.MoveNext()).Throws<InvalidOperationException>();

        var copied = new GradientStop[TwoStops];
        stops.CopyTo(copied, 0);
        await Assert.That(copied[0]).IsSameReferenceAs(first);
        await Assert.That(stops.Remove(first)).IsTrue();
        await Assert.That(stops.Remove(replacement)).IsFalse();
        stops.Clear();
        await Assert.That(stops.Count).IsEqualTo(0);
        await Assert.That(changes).IsGreaterThanOrEqualTo(MinimumCollectionChanges);
    }

    /// <summary>Checks the non-generic WPF collection facade and its validation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage("Performance", "PSH1020", Justification = "Invalid rank requires a multidimensional array.")]
    public async Task NonGenericCollectionFacadeValidatesAndCopiesValues()
    {
        IList list = new GradientStopCollection();
        ICollection collection = list;
        var stop = new GradientStop(Colors.White, 0);
        var index = list.Add(stop);

        await Assert.That(index).IsEqualTo(0);
        await Assert.That(list.Contains(stop)).IsTrue();
        await Assert.That(list.IndexOf(stop)).IsEqualTo(0);
        await Assert.That(list.IsReadOnly).IsFalse();
        await Assert.That(list.IsFixedSize).IsFalse();
        await Assert.That(collection.SyncRoot).IsSameReferenceAs(list);
        await Assert.That(collection.IsSynchronized).IsTrue();

        var copied = new object[1];
        collection.CopyTo(copied, 0);
        await Assert.That(copied[0]).IsSameReferenceAs(stop);
        await Assert.That(() => list.Add("not a stop")).Throws<ArgumentException>();
        await Assert.That(() => list.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => collection.CopyTo(new object[1, 1], 0)).Throws<ArgumentException>();
    }

    /// <summary>Checks all typed Freezable copy families create independent owned graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CollectionCopyFamiliesAreDeepAndPreserveFrozenState()
    {
        var source = new GradientStopCollection([new(Colors.Red, QuarterOffset)]);
        var clone = source.Clone();
        var currentClone = source.CloneCurrentValue();
        var frozen = (GradientStopCollection)source.GetAsFrozen();
        var currentFrozen = (GradientStopCollection)source.GetCurrentValueAsFrozen();

        await Assert.That(clone[0]).IsNotSameReferenceAs(source[0]);
        await Assert.That(currentClone[0]).IsNotSameReferenceAs(source[0]);
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(frozen[0].IsFrozen).IsTrue();
        await Assert.That(currentFrozen.IsFrozen).IsTrue();
        await Assert.That(currentFrozen[0].IsFrozen).IsTrue();
    }

    /// <summary>Creates a stop whose color is supplied by an unattached DynamicResource expression.</summary>
    /// <returns>The expression-bearing stop.</returns>
    private static GradientStop CreateDynamicResourceStop()
    {
        var stop = new GradientStop(Colors.Black, 0);
        stop.SetValue(GradientStop.ColorProperty, new DynamicResourceExtension(DynamicAccentKey).ProvideValue(null!));
        return stop;
    }

    /// <summary>Returns a new color for every request and forbids consumer caching.</summary>
    private sealed class VolatileResourceDictionary : ResourceDictionary
    {
        /// <summary>Gets or sets the value returned by the resource hook.</summary>
        internal object Replacement { get; set; } = Colors.Transparent;

        /// <summary>Gets the number of materialized requests.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        protected override void OnGettingValue(object key, ref object value, out bool canCache)
        {
            Calls++;
            value = Replacement;
            canCache = false;
        }
    }

    /// <summary>Supplies a live explicit source for Freezable binding-copy checks.</summary>
    private sealed class OffsetSource : INotifyPropertyChanged
    {
        /// <summary>Stores the live stop offset.</summary>
        private double _value;

        /// <summary>Initializes a new instance of the <see cref="OffsetSource"/> class.</summary>
        /// <param name="value">The initial stop offset.</param>
        internal OffsetSource(double value) => _value = value;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the live stop offset.</summary>
        public double Value
        {
            get => _value;
            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }
}
