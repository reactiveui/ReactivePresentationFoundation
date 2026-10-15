// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies layout keeps observing effective dimension constraints after its first pass.</summary>
public sealed class DimensionConstraintCacheTests
{
    /// <summary>The minimum width used by derived metadata.</summary>
    private const double DerivedMinimumWidth = 40;

    /// <summary>The maximum width used by derived metadata.</summary>
    private const double DerivedMaximumWidth = 60;

    /// <summary>The local minimum width used in layout tests.</summary>
    private const double LocalMinimumWidth = 75;

    /// <summary>The style minimum width used in precedence cases.</summary>
    private const double StyleMinimumWidth = 30;

    /// <summary>The template minimum width used in precedence cases.</summary>
    private const double TemplateMinimumWidth = 90;

    /// <summary>The minimum width requested before coercion.</summary>
    private const double RequestedMinimumWidth = 85;

    /// <summary>The minimum width returned by coercion.</summary>
    private const double CoercedMinimumWidth = 45;

    /// <summary>The minimum width that throws from its metadata callback.</summary>
    private const double CallbackMinimumWidth = 65;

    /// <summary>The minimum width assigned during the reentrant layout case.</summary>
    private const double ReentrantMinimumWidth = 70;

    /// <summary>The nested maximum width assigned by the minimum-width callback.</summary>
    private const double NestedMaximumWidth = 95;

    /// <summary>The nested minimum width that triggers a maximum-width update.</summary>
    private const double NestedMinimumWidth = 50;

    /// <summary>The natural content width reported by the layout probe.</summary>
    private const double NaturalWidth = 20;

    /// <summary>The width and height available to each layout pass.</summary>
    private static readonly Size Available = new(200, 200);

    /// <summary>Verifies derived metadata defaults are observed after a base element warmed layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUsesDerivedMetadataDefaultsAfterBaseLayout()
    {
        var baseElement = new LayoutElement();
        Layout(baseElement);

        var element = new DerivedDefaultsElement();
        Layout(element);

        await Assert.That(element.MinWidth).IsEqualTo(DerivedMinimumWidth);
        await Assert.That(element.MaxWidth).IsEqualTo(DerivedMaximumWidth);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(DerivedMaximumWidth);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(DerivedMinimumWidth);
    }

    /// <summary>Verifies local assignments and clearing update constraints after layout has been measured.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUpdatesAfterLocalConstraintSetAndClear()
    {
        var element = new LayoutElement();
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(Available.Width);

        element.MinWidth = LocalMinimumWidth;
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(Available.Width);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(LocalMinimumWidth);

        element.ClearValue(FrameworkElement.MinWidthProperty);
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(Available.Width);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(NaturalWidth);
    }

    /// <summary>Verifies template values outrank style values and local values outrank both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureTracksStyleTemplateAndLocalPrecedenceChanges()
    {
        var style = new Style(typeof(LayoutElement));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, StyleMinimumWidth));
        var element = new LayoutElement { Style = style };
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(StyleMinimumWidth);

        element.SetTemplateValue(FrameworkElement.MinWidthProperty, TemplateMinimumWidth);
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(TemplateMinimumWidth);

        element.MinWidth = LocalMinimumWidth;
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(LocalMinimumWidth);

        element.ClearValue(FrameworkElement.MinWidthProperty);
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(TemplateMinimumWidth);

        element.ClearTemplateValue(FrameworkElement.MinWidthProperty);
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(StyleMinimumWidth);
    }

    /// <summary>Verifies a replaced implicit resource style is reflected in later layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureTracksReplacedImplicitResourceStyle()
    {
        var element = new LayoutElement();
        element.Resources[typeof(LayoutElement)] = CreateMinimumWidthStyle(StyleMinimumWidth);
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(StyleMinimumWidth);

        element.Resources[typeof(LayoutElement)] = CreateMinimumWidthStyle(TemplateMinimumWidth);
        Layout(element);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(TemplateMinimumWidth);
    }

    /// <summary>Verifies layout uses the value returned by derived metadata coercion.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUsesCoercedConstraintValue()
    {
        var element = new CoercedConstraintElement { MinWidth = RequestedMinimumWidth };
        Layout(element);

        await Assert.That(element.MinWidth).IsEqualTo(CoercedMinimumWidth);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(Available.Width);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(CoercedMinimumWidth);
    }

    /// <summary>Verifies a throwing metadata callback leaves the committed value visible to a fresh layout pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureUsesCommittedConstraintAfterMetadataCallbackThrows()
    {
        var element = new ThrowingCallbackElement();
        Layout(element);

        await Assert.That(() => element.MinWidth = CallbackMinimumWidth).Throws<InvalidOperationException>();
        await Assert.That(element.MinWidth).IsEqualTo(CallbackMinimumWidth);

        element.InvalidateMeasure();
        Layout(element);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(Available.Width);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(CallbackMinimumWidth);
    }

    /// <summary>Verifies reentrant layout from the precommit hook sees the old value and the metadata callback sees the new one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureReentrantLayoutObservesPrecommitAndCommittedConstraints()
    {
        var element = new ReentrantConstraintElement();
        Layout(element);
        element.InvalidateMeasure();

        element.MinWidth = ReentrantMinimumWidth;

        await Assert.That(element.BeginDesiredWidth).IsEqualTo(NaturalWidth);
        await Assert.That(element.CallbackDesiredWidth).IsEqualTo(ReentrantMinimumWidth);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(ReentrantMinimumWidth);
    }

    /// <summary>Verifies a nested constraint change is visible during the outer metadata callback's layout.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MeasureReentrantNestedConstraintChangeUsesLatestValues()
    {
        var element = new NestedConstraintElement();
        Layout(element);

        element.MinWidth = NestedMinimumWidth;

        await Assert.That(element.MaxWidth).IsEqualTo(NestedMaximumWidth);
        await Assert.That(element.MeasureConstraint.Width).IsEqualTo(NestedMaximumWidth);
        await Assert.That(element.DesiredSize.Width).IsEqualTo(NestedMinimumWidth);
    }

    /// <summary>Verifies construction does not dispatch virtual property reads before the derived object is initialized.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConstructorDoesNotReadDependencyPropertiesVirtually()
    {
        var element = new ConstructorReadElement();

        await Assert.That(element.ConstructorReadCount).IsEqualTo(0);
    }

    /// <summary>Creates a style that supplies a minimum width.</summary>
    /// <param name="minimumWidth">The width supplied by the style.</param>
    /// <returns>A style with one minimum-width setter.</returns>
    private static Style CreateMinimumWidthStyle(double minimumWidth)
    {
        var style = new Style(typeof(LayoutElement));
        style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, minimumWidth));
        return style;
    }

    /// <summary>Measures and arranges an element in the shared available size.</summary>
    /// <param name="element">The element under test.</param>
    private static void Layout(LayoutElement element)
    {
        element.Measure(Available);
        element.Arrange(new(0, 0, Available.Width, Available.Height));
    }

    /// <summary>Returns a fixed natural content size and records measure inputs.</summary>
    private class LayoutElement : FrameworkElement
    {
        /// <summary>Gets the size supplied to the most recent content measurement.</summary>
        public Size MeasureConstraint { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureConstraint = availableSize;
            return new(NaturalWidth, NaturalWidth);
        }
    }

    /// <summary>Uses overridden minimum and maximum metadata defaults.</summary>
    private sealed class DerivedDefaultsElement : LayoutElement
    {
        /// <summary>Initializes metadata for the derived element.</summary>
        static DerivedDefaultsElement()
        {
            FrameworkElement.MinWidthProperty.OverrideMetadata(typeof(DerivedDefaultsElement), new FrameworkPropertyMetadata(DerivedMinimumWidth));
            FrameworkElement.MaxWidthProperty.OverrideMetadata(typeof(DerivedDefaultsElement), new FrameworkPropertyMetadata(DerivedMaximumWidth));
        }
    }

    /// <summary>Coerces minimum width to the supported maximum.</summary>
    private sealed class CoercedConstraintElement : LayoutElement
    {
        /// <summary>Initializes metadata for the derived element.</summary>
        static CoercedConstraintElement() => FrameworkElement.MinWidthProperty.OverrideMetadata(
            typeof(CoercedConstraintElement),
            new FrameworkPropertyMetadata(0.0)
            {
                CoerceValueCallback = static (_, value) => Math.Min((double)value!, CoercedMinimumWidth),
            });
    }

    /// <summary>Throws after the requested minimum width is committed.</summary>
    private sealed class ThrowingCallbackElement : LayoutElement
    {
        /// <summary>Initializes metadata for the derived element.</summary>
        static ThrowingCallbackElement() => FrameworkElement.MinWidthProperty.OverrideMetadata(
            typeof(ThrowingCallbackElement),
            new FrameworkPropertyMetadata(0.0)
            {
                PropertyChangedCallback = static (_, _) => throw new InvalidOperationException(),
            });
    }

    /// <summary>Measures once before and once after a minimum-width metadata callback.</summary>
    private sealed class ReentrantConstraintElement : LayoutElement
    {
        /// <summary>Initializes metadata for the derived element.</summary>
        static ReentrantConstraintElement() => FrameworkElement.MinWidthProperty.OverrideMetadata(
            typeof(ReentrantConstraintElement),
            new FrameworkPropertyMetadata(0.0)
            {
                PropertyChangedCallback = static (owner, _) =>
                {
                    var element = (ReentrantConstraintElement)owner;
                    element.InvalidateMeasure();
                    element.Measure(Available);
                    element.CallbackDesiredWidth = element.DesiredSize.Width;
                },
            });

        /// <summary>Gets the constraint measured by the precommit hook.</summary>
        public double BeginDesiredWidth { get; private set; }

        /// <summary>Gets the constraint measured by the metadata callback.</summary>
        public double CallbackDesiredWidth { get; private set; }

        /// <inheritdoc/>
        protected override object? BeginPropertyChange(DependencyPropertyChangedEventArgs args)
        {
            var state = base.BeginPropertyChange(args);
            if (ReferenceEquals(args.Property, FrameworkElement.MinWidthProperty))
            {
                InvalidateMeasure();
                Measure(Available);
                BeginDesiredWidth = DesiredSize.Width;
            }

            return state;
        }
    }

    /// <summary>Updates maximum width from the minimum-width callback and measures the nested result.</summary>
    private sealed class NestedConstraintElement : LayoutElement
    {
        /// <summary>Initializes metadata for the derived element.</summary>
        static NestedConstraintElement() => FrameworkElement.MinWidthProperty.OverrideMetadata(
            typeof(NestedConstraintElement),
            new FrameworkPropertyMetadata(0.0)
            {
                PropertyChangedCallback = static (owner, _) =>
                {
                    var element = (NestedConstraintElement)owner;
                    element.MaxWidth = NestedMaximumWidth;
                    Layout(element);
                },
            });
    }

    /// <summary>Counts virtual dependency-property reads occurring before its constructor completes.</summary>
    private sealed class ConstructorReadElement : FrameworkElement
    {
        /// <summary>Tracks whether the derived constructor has completed.</summary>
        private readonly bool _constructorComplete;

        /// <summary>Initializes a new instance of the <see cref="ConstructorReadElement"/> class.</summary>
        public ConstructorReadElement() => _constructorComplete = true;

        /// <summary>Gets the number of property reads dispatched before construction completed.</summary>
        public int ConstructorReadCount { get; private set; }

        /// <inheritdoc/>
        public override object? GetValue(DependencyProperty dependencyProperty)
        {
            if (!_constructorComplete)
            {
                ConstructorReadCount++;
            }

            return base.GetValue(dependencyProperty);
        }
    }
}
