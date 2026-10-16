// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies cached layout bounds include effective explicit dimension values.</summary>
public sealed class EffectiveDimensionBoundsCacheTests
{
    /// <summary>The derived metadata maximum width.</summary>
    private const double MetadataMaximumWidth = 60;

    /// <summary>The derived metadata maximum height.</summary>
    private const double MetadataMaximumHeight = 50;

    /// <summary>The explicit width used by the metadata default case.</summary>
    private const double MetadataExplicitWidth = 80;

    /// <summary>The explicit height used by the metadata default case.</summary>
    private const double MetadataExplicitHeight = 70;

    /// <summary>The width supplied by a style.</summary>
    private const double StyleWidth = 50;

    /// <summary>The width supplied by a template.</summary>
    private const double TemplateWidth = 70;

    /// <summary>The width supplied locally.</summary>
    private const double LocalWidth = 90;

    /// <summary>The explicit width assigned by a nested callback.</summary>
    private const double NestedExplicitWidth = 140;

    /// <summary>The maximum width assigned by a nested callback.</summary>
    private const double NestedMaximumWidth = 95;

    /// <summary>The width assigned before the property callback throws.</summary>
    private const double CallbackWidth = 85;

    /// <summary>The natural content width measured by the probe.</summary>
    private const double NaturalWidth = 20;

    /// <summary>The available size used by every layout pass.</summary>
    private static readonly Size Available = new(200, 200);

    /// <summary>Verifies explicit dimensions are bounded by derived metadata defaults.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureCombinesExplicitDimensionsWithDerivedMetadataDefaults()
    {
        var element = new DerivedDimensionDefaultsElement
        {
            Width = MetadataExplicitWidth,
            Height = MetadataExplicitHeight,
        };

        Layout(element);

        await Assert.That(element.MeasureConstraint).IsEqualTo(new(MetadataMaximumWidth, MetadataMaximumHeight));
        await Assert.That(element.DesiredSize).IsEqualTo(new(MetadataMaximumWidth, MetadataMaximumHeight));
    }

    /// <summary>Verifies explicit width observes style, template, and local value precedence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureTracksExplicitWidthPrecedenceChanges()
    {
        var style = new Style(typeof(LayoutElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, StyleWidth));
        var element = new LayoutElement { Style = style };
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(StyleWidth);

        element.SetTemplateValue(FrameworkElement.WidthProperty, TemplateWidth);
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(TemplateWidth);

        element.Width = LocalWidth;
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(LocalWidth);

        element.ClearValue(FrameworkElement.WidthProperty);
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(TemplateWidth);

        element.ClearTemplateValue(FrameworkElement.WidthProperty);
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(StyleWidth);
    }

    /// <summary>Verifies a nested maximum-width change is used while the explicit-width callback measures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUsesNestedMaximumWidthDuringExplicitWidthCallback()
    {
        var element = CreateWarmedNestedExplicitDimensionElement();

        element.SetExplicitWidth(NestedExplicitWidth);

        await Assert.That(element.CallbackMeasureConstraint.Width).IsEqualTo(NestedMaximumWidth);
        await Assert.That(element.CallbackDesiredWidth).IsEqualTo(NestedMaximumWidth);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(NestedMaximumWidth);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(NestedMaximumWidth);
    }

    /// <summary>Verifies layout observes old and new explicit widths across property change hooks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureObservesOldAndNewExplicitWidthAcrossPropertyChange()
    {
        var element = new ObservedExplicitDimensionElement { Width = NaturalWidth };
        Layout(element);

        element.Width = LocalWidth;

        await Assert.That(element.WidthDuringBegin).IsEqualTo(NaturalWidth);
        await Assert.That(element.WidthDuringChange).IsEqualTo(LocalWidth);
    }

    /// <summary>Verifies a throwing explicit-dimension callback leaves a valid layout for the next pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUsesExplicitWidthAfterMetadataCallbackThrows()
    {
        var element = new ThrowingExplicitDimensionElement();

        await Assert.That(() => element.Width = CallbackWidth).Throws<InvalidOperationException>();

        Layout(element);
        await Assert.That(element.Width).IsEqualTo(CallbackWidth);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(CallbackWidth);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(CallbackWidth);
    }

    /// <summary>Measures and arranges an element in the shared available size.</summary>
    /// <param name="element">The element under test.</param>
    private static void Layout(LayoutElement element)
    {
        element.Measure(Available);
        element.Arrange(new(0, 0, Available.Width, Available.Height));
    }

    /// <summary>Creates an element whose default dimension bounds have already been measured.</summary>
    /// <returns>A warmed element ready for an explicit-width change.</returns>
    private static NestedExplicitDimensionElement CreateWarmedNestedExplicitDimensionElement()
    {
        var element = new NestedExplicitDimensionElement();
        Layout(element);
        return element;
    }

    /// <summary>Returns fixed natural content dimensions and records the measurement constraint.</summary>
    private class LayoutElement : FrameworkElement
    {
        /// <summary>The natural content height measured by the probe.</summary>
        private const double NaturalHeight = 25;

        /// <summary>Gets the constraint supplied to the latest content measurement.</summary>
        public Size MeasureConstraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureConstraint = availableSize;
            return new(NaturalWidth, NaturalHeight);
        }
    }

    /// <summary>Overrides minimum and maximum dimension metadata defaults.</summary>
    private sealed class DerivedDimensionDefaultsElement : LayoutElement
    {
        /// <summary>The derived metadata minimum width.</summary>
        private const double MetadataMinimumWidth = 40;

        /// <summary>The derived metadata minimum height.</summary>
        private const double MetadataMinimumHeight = 30;

        /// <summary>Initializes derived minimum and maximum dimension defaults.</summary>
        static DerivedDimensionDefaultsElement()
        {
            FrameworkElement.MinWidthProperty.OverrideMetadata(typeof(DerivedDimensionDefaultsElement), new FrameworkPropertyMetadata(MetadataMinimumWidth));
            FrameworkElement.MaxWidthProperty.OverrideMetadata(typeof(DerivedDimensionDefaultsElement), new FrameworkPropertyMetadata(MetadataMaximumWidth));
            FrameworkElement.MinHeightProperty.OverrideMetadata(typeof(DerivedDimensionDefaultsElement), new FrameworkPropertyMetadata(MetadataMinimumHeight));
            FrameworkElement.MaxHeightProperty.OverrideMetadata(typeof(DerivedDimensionDefaultsElement), new FrameworkPropertyMetadata(MetadataMaximumHeight));
        }
    }

    /// <summary>Assigns a maximum width and measures during the explicit-width metadata callback.</summary>
    private sealed class NestedExplicitDimensionElement : LayoutElement
    {
        /// <summary>Initializes the explicit-width metadata callback.</summary>
        static NestedExplicitDimensionElement() => FrameworkElement.WidthProperty.OverrideMetadata(
            typeof(NestedExplicitDimensionElement),
            new FrameworkPropertyMetadata(double.NaN)
            {
                PropertyChangedCallback = static (owner, _) =>
                {
                    var element = (NestedExplicitDimensionElement)owner;
                    element.MaxWidth = NestedMaximumWidth;
                    element.Measure(Available);
                    element.CallbackMeasureConstraint = element.MeasureConstraint;
                    element.CallbackDesiredWidth = element.DesiredSize.Width;
                },
            });

        /// <summary>Gets the constraint measured by the metadata callback.</summary>
        public Size CallbackMeasureConstraint { get; private set; }

        /// <summary>Gets the desired width measured by the metadata callback.</summary>
        public double CallbackDesiredWidth { get; private set; }

        /// <summary>Sets the explicit width after the test has warmed layout.</summary>
        /// <param name="width">The explicit width to assign.</param>
        public void SetExplicitWidth(double width) => SetValue(FrameworkElement.WidthProperty, width);
    }

    /// <summary>Measures layout before and after an explicit-width change.</summary>
    private sealed class ObservedExplicitDimensionElement : LayoutElement
    {
        /// <summary>Gets the width measured before the explicit width commits.</summary>
        public double WidthDuringBegin { get; private set; }

        /// <summary>Gets the width measured after the explicit width commits.</summary>
        public double WidthDuringChange { get; private set; }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var state = base.BeginPropertyChange(args);
            if (ReferenceEquals(args.Property, FrameworkElement.WidthProperty))
            {
                InvalidateMeasure();
                Measure(Available);
                WidthDuringBegin = MeasureConstraint.Width;
            }

            return state;
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
        {
            base.OnPropertyChanged(args);
            if (!ReferenceEquals(args.Property, FrameworkElement.WidthProperty))
            {
                return;
            }

            InvalidateMeasure();
            Measure(Available);
            WidthDuringChange = MeasureConstraint.Width;
        }
    }

    /// <summary>Throws after an explicit width has been committed.</summary>
    private sealed class ThrowingExplicitDimensionElement : LayoutElement
    {
        /// <summary>Initializes a metadata callback that throws for explicit width changes.</summary>
        static ThrowingExplicitDimensionElement() => FrameworkElement.WidthProperty.OverrideMetadata(
            typeof(ThrowingExplicitDimensionElement),
            new FrameworkPropertyMetadata(double.NaN)
            {
                PropertyChangedCallback = static (_, _) => throw new InvalidOperationException(),
            });
    }
}
