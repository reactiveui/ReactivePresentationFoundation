// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies retained layout and invalidation.</summary>
[NotInParallel]
public sealed class UIElementLayoutTests
{
    /// <summary>Stores the layout extent.</summary>
    private const int LayoutExtent = 100;

    /// <summary>Stores the expected callback count after two layout passes.</summary>
    private const int ExpectedTwoCallbacks = 2;

    /// <summary>Stores the common layout constraint.</summary>
    private static readonly Size Available = new(LayoutExtent, LayoutExtent);

    /// <summary>Stores the common layout rectangle.</summary>
    private static readonly Rect FinalRect = new(0, 0, LayoutExtent, LayoutExtent);

    /// <summary>The measurement service restored after each layout test.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs deterministic text measurement for layout regressions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new LayoutTextMeasurer();
    }

    /// <summary>Restores the previous text measurement service.</summary>
    [After(Test)]
    public void AfterTest() => TextServices.Measurer = _previousMeasurer;

    /// <summary>Verifies unchanged layout skips callbacks.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task UnchangedLayoutRetainsMeasureAndArrange()
    {
        const int available = 100;
        var element = new CountingElement();
        element.Measure(new(available, available));
        element.Arrange(new(0, 0, available, available));
        element.Measure(new(available, available));
        element.Arrange(new(0, 0, available, available));
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Verifies arrange invalidation preserves measurement.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangeInvalidationPreservesMeasurement()
    {
        var element = new CountingElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.InvalidateArrange();
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        element.Arrange(FinalRect);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(ExpectedTwoCallbacks);
    }

    /// <summary>Verifies constraint and rectangle changes rerun callbacks.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task LayoutInputChangesRerunCallbacks()
    {
        var element = new CountingElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.Measure(new(Available.Width + 1, Available.Height));
        element.Arrange(FinalRect);
        element.Arrange(new(1, 0, FinalRect.Width, FinalRect.Height));
        await Assert.That(element.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
        const int arrangements = 3;
        await Assert.That(element.ArrangeCount).IsEqualTo(arrangements);
        await Assert.That(element.Bounds.X).IsEqualTo(1);
    }

    /// <summary>Verifies native child queue settlement retains its clean parent and unchanged sibling.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChildInvalidationRemainsLocalAndRetainsSibling()
    {
        var parent = new CountingElement();
        var child = new CountingElement();
        var sibling = new CountingElement();
        parent.Add(child);
        parent.Add(sibling);
        parent.Measure(Available);
        parent.Arrange(FinalRect);
        child.InvalidateMeasure();
        var parentValid = parent.IsMeasureValid;
        parent.Measure(Available);
        parent.Arrange(FinalRect);
        var childMeasuresBeforeFlush = child.MeasureCount;
        parent.UpdateLayout();
        await Assert.That(parentValid).IsTrue();
        await Assert.That(childMeasuresBeforeFlush).IsEqualTo(1);
        await Assert.That(parent.MeasureCount).IsEqualTo(1);
        await Assert.That(child.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
        await Assert.That(sibling.MeasureCount).IsEqualTo(1);
        await Assert.That(sibling.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Verifies child collection changes invalidate layout.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ChildAttachmentAndDetachmentInvalidateLayout()
    {
        var parent = new CountingElement();
        parent.Measure(Available);
        var child = new CountingElement();
        parent.Add(child);
        var attachedValid = parent.IsMeasureValid;
        parent.Measure(Available);
        parent.Remove(child);
        await Assert.That(attachedValid).IsFalse();
        await Assert.That(parent.IsMeasureValid).IsFalse();
    }

    /// <summary>Verifies independent desired size changes invalidate parents.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task IndependentChildMeasurementInvalidatesParent()
    {
        var parent = new CountingElement();
        var child = new CountingElement { UseAvailableSize = true };
        parent.Add(child);
        parent.Measure(Available);
        child.Measure(new(Available.Width + 1, Available.Height));
        await Assert.That(parent.IsMeasureValid).IsFalse();
    }

    /// <summary>Verifies native same-phase callback invalidation waits for a later explicit request.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SamePhaseCallbackInvalidationIsIgnoredUntilExplicitRequest()
    {
        var element = new CountingElement { InvalidateDuringMeasure = true };
        element.Measure(Available);
        var measureValid = element.IsMeasureValid;
        element.InvalidateDuringMeasure = false;
        element.Measure(Available);
        element.InvalidateDuringArrange = true;
        element.Arrange(FinalRect);
        var arrangeValid = element.IsArrangeValid;
        element.InvalidateDuringArrange = false;
        element.Arrange(FinalRect);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsTrue();
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        element.InvalidateMeasure();
        element.Measure(Available);
        element.Arrange(FinalRect);
        await Assert.That(element.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
        await Assert.That(element.ArrangeCount).IsEqualTo(ExpectedTwoCallbacks);
    }

    /// <summary>Verifies collapsed elements retain accepted caches until a separate explicit measurement request.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CollapseAndRestoreRetainsAcceptedMeasurement()
    {
        var element = new CountingElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.Visibility = Visibility.Collapsed;
        element.Measure(Available);
        element.Arrange(FinalRect);
        var collapsedDesired = element.DesiredSize;
        var collapsedRender = element.RenderSize;
        element.Visibility = Visibility.Visible;
        element.Measure(Available);
        element.Arrange(FinalRect);
        await Assert.That(collapsedDesired).IsEqualTo(default(Size));
        await Assert.That(collapsedRender).IsEqualTo(default(Size));
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(ExpectedTwoCallbacks);
        element.InvalidateMeasure();
        element.Measure(Available);
        element.Arrange(FinalRect);
        await Assert.That(element.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
        await Assert.That(element.ArrangeCount).IsEqualTo(ExpectedTwoCallbacks + 1);
    }

    /// <summary>Verifies margin does not accumulate on retained measurements.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task FrameworkMarginDoesNotAccumulateAndWidthInvalidates()
    {
        const int width = 20;
        var element = new FrameworkElement { Margin = new(1), Width = width, Height = width };
        element.Measure(Available);
        var desired = element.DesiredSize;
        element.Measure(Available);
        var retained = element.DesiredSize;
        element.Width = width + 1;
        var valid = element.IsMeasureValid;
        element.Measure(Available);
        await Assert.That(retained).IsEqualTo(desired);
        await Assert.That(valid).IsFalse();
        await Assert.That(element.DesiredSize.Width).IsEqualTo(desired.Width + 1);
    }

    /// <summary>Verifies dependency property changes invalidate measured text.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task DependencyPropertyTextChangeInvalidatesLayout()
    {
        var text = new TextBlock { Text = "a" };
        text.Measure(Available);
        var desired = text.DesiredSize;
        text.SetValue(TextBlock.TextProperty, "a longer string");
        var valid = text.IsMeasureValid;
        text.Measure(Available);
        await Assert.That(valid).IsFalse();
        await Assert.That(text.DesiredSize.Width).IsGreaterThan(desired.Width);
    }

    /// <summary>Verifies render metadata preserves measurement and requests native arrangement.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RenderMetadataInvalidatesArrangementOnly()
    {
        var element = new MetadataElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.SetValue(MetadataElement.RenderProperty, 1);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsFalse();
        element.Arrange(FinalRect);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Verifies arrange metadata preserves desired size.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangeMetadataPreservesMeasurement()
    {
        var element = new MetadataElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.SetValue(MetadataElement.ArrangeProperty, 1);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsFalse();
    }

    /// <summary>Verifies attached property metadata invalidates parent layout.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ParentMeasureMetadataInvalidatesParent()
    {
        var parent = new Grid();
        var child = new MetadataElement();
        _ = parent.Children.Add(child);
        parent.Measure(Available);
        parent.Arrange(FinalRect);
        child.SetValue(MetadataElement.ParentMeasureProperty, 1);
        await Assert.That(parent.IsMeasureValid).IsFalse();
        await Assert.That(child.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies measure metadata requests measurement before arrangement becomes dirty.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MeasureMetadataInvalidatesLayout()
    {
        var element = new MetadataElement();
        element.Measure(Available);
        element.Arrange(FinalRect);
        element.SetValue(MetadataElement.MeasureProperty, 1);
        await Assert.That(element.IsMeasureValid).IsFalse();
        await Assert.That(element.IsArrangeValid).IsTrue();
        element.Measure(Available);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsFalse();
        element.Arrange(FinalRect);
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Verifies parent arrange metadata preserves measurements.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ParentArrangeMetadataPreservesMeasurement()
    {
        var parent = new Grid();
        var child = new MetadataElement();
        _ = parent.Children.Add(child);
        parent.Measure(Available);
        parent.Arrange(FinalRect);
        child.SetValue(MetadataElement.ParentArrangeProperty, 1);
        await Assert.That(parent.IsMeasureValid).IsTrue();
        await Assert.That(parent.IsArrangeValid).IsFalse();
        await Assert.That(child.IsArrangeValid).IsTrue();
    }

    /// <summary>Verifies orientation changes invalidate cached panel geometry.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task StackOrientationChangeInvalidatesLayout()
    {
        const int width = 20;
        const int height = 10;
        var panel = new StackPanel();
        _ = panel.Children.Add(new FrameworkElement { Width = width, Height = height });
        _ = panel.Children.Add(new FrameworkElement { Width = width, Height = height });
        panel.Measure(Available);
        var vertical = panel.DesiredSize;
        panel.Orientation = Orientation.Horizontal;
        var valid = panel.IsMeasureValid;
        panel.Measure(Available);
        await Assert.That(valid).IsFalse();
        const int childCount = ExpectedTwoCallbacks;
        await Assert.That(panel.DesiredSize.Width).IsEqualTo(vertical.Width * childCount);
        await Assert.That(panel.DesiredSize.Height).IsEqualTo((double)height);
    }

    /// <summary>Verifies failed measurements remain invalid and can be retried.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task MeasurementExceptionLeavesLayoutInvalid()
    {
        var element = new CountingElement { ThrowDuringMeasure = true };
        await Assert.That(() => element.Measure(Available)).Throws<InvalidOperationException>();
        var valid = element.IsMeasureValid;
        element.ThrowDuringMeasure = false;
        element.Measure(Available);
        await Assert.That(valid).IsFalse();
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
    }

    /// <summary>Verifies failed arrangements remain invalid and can be retried.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangementExceptionLeavesLayoutInvalid()
    {
        var element = new CountingElement { ThrowDuringArrange = true };
        element.Measure(Available);
        await Assert.That(() => element.Arrange(FinalRect)).Throws<InvalidOperationException>();
        var valid = element.IsArrangeValid;
        element.ThrowDuringArrange = false;
        element.Arrange(FinalRect);
        await Assert.That(valid).IsFalse();
        await Assert.That(element.IsArrangeValid).IsTrue();
        await Assert.That(element.ArrangeCount).IsEqualTo(ExpectedTwoCallbacks);
    }

    /// <summary>Verifies direct arrangement first measures its layout constraint.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ArrangementBeforeMeasurementMeasuresContent()
    {
        var element = new CountingElement { UseAvailableSize = true };
        element.Arrange(FinalRect);
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        await Assert.That(element.DesiredSize).IsEqualTo(Available);
    }

    /// <summary>Verifies clean reattachment retains accepted measurement until an actual invalidation.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ReparentingRetainsCleanChildLayoutUntilInvalidated()
    {
        var first = new CountingElement();
        var second = new CountingElement();
        var child = new CountingElement();
        first.Add(child);
        first.Measure(Available);
        first.Remove(child);
        second.Add(child);
        var valid = child.IsMeasureValid;
        second.Measure(Available);
        await Assert.That(valid).IsTrue();
        await Assert.That(child.MeasureCount).IsEqualTo(1);
        await Assert.That(child.VisualParent).IsSameReferenceAs(second);
        child.InvalidateMeasure();
        second.UpdateLayout();
        await Assert.That(child.MeasureCount).IsEqualTo(ExpectedTwoCallbacks);
        await Assert.That(child.IsMeasureValid).IsTrue();
    }

    /// <summary>Verifies item mutations invalidate generated container layout.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ItemCollectionMutationInvalidatesLayout()
    {
        var items = new ItemsControl();
        _ = items.Items.Add("first");
        items.Measure(Available);
        items.Arrange(FinalRect);
        var desired = items.DesiredSize;
        _ = items.Items.Add("second");
        var valid = items.IsMeasureValid;
        items.Measure(Available);
        await Assert.That(valid).IsFalse();
        await Assert.That(items.DesiredSize.Height).IsGreaterThan(desired.Height);
    }

    /// <summary>Verifies recursive layout callbacks cannot enter themselves.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RecursiveCallbacksDoNotReenterLayout()
    {
        var element = new CountingElement { ReenterLayout = true };
        element.Measure(Available);
        element.Arrange(FinalRect);
        await Assert.That(element.MeasureCount).IsEqualTo(1);
        await Assert.That(element.ArrangeCount).IsEqualTo(1);
        await Assert.That(element.IsMeasureValid).IsTrue();
        await Assert.That(element.IsArrangeValid).IsTrue();
    }

    /// <summary>Provides explicit layout metadata.</summary>
    private sealed class LayoutTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides dependency properties with explicit layout effects.</summary>
    private sealed class MetadataElement : FrameworkElement
    {
        /// <summary>Identifies a measure change.</summary>
        public static readonly DependencyProperty MeasureProperty = DependencyProperty.Register(
            "Measurement",
            typeof(int),
            typeof(MetadataElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsMeasure));

        /// <summary>Identifies a render change.</summary>
        public static readonly DependencyProperty RenderProperty = DependencyProperty.Register(
            "Render",
            typeof(int),
            typeof(MetadataElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

        /// <summary>Identifies an arrange change.</summary>
        public static readonly DependencyProperty ArrangeProperty = DependencyProperty.Register(
            "Arrangement",
            typeof(int),
            typeof(MetadataElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsArrange));

        /// <summary>Identifies a parent measure change.</summary>
        public static readonly DependencyProperty ParentMeasureProperty = DependencyProperty.RegisterAttached(
            "ParentMeasure",
            typeof(int),
            typeof(MetadataElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure));

        /// <summary>Identifies a parent arrange change.</summary>
        public static readonly DependencyProperty ParentArrangeProperty = DependencyProperty.RegisterAttached(
            "ParentArrange",
            typeof(int),
            typeof(MetadataElement),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentArrange));
    }

    /// <summary>Counts layout callbacks.</summary>
    private sealed class CountingElement : UIElement
    {
        /// <summary>Gets measure calls.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets arrange calls.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Gets or sets whether measurement invalidates itself.</summary>
        public bool InvalidateDuringMeasure { get; set; }

        /// <summary>Gets or sets whether arrangement invalidates itself.</summary>
        public bool InvalidateDuringArrange { get; set; }

        /// <summary>Gets or sets whether the desired size follows its constraint.</summary>
        public bool UseAvailableSize { get; set; }

        /// <summary>Gets or sets whether measurement throws.</summary>
        public bool ThrowDuringMeasure { get; set; }

        /// <summary>Gets or sets whether arrangement throws.</summary>
        public bool ThrowDuringArrange { get; set; }

        /// <summary>Gets or sets whether callbacks recursively request layout.</summary>
        public bool ReenterLayout { get; set; }

        /// <summary>Attaches a child.</summary>
        /// <param name="child">The child.</param>
        public void Add(CountingElement child) => AttachVisual(child);

        /// <summary>Detaches a child.</summary>
        /// <param name="child">The child.</param>
        public void Remove(CountingElement child) => DetachVisual(child);

        protected override Size MeasureCore(Size availableSize)
        {
            MeasureCount++;
            if (ThrowDuringMeasure)
            {
                throw new InvalidOperationException("Measurement failed.");
            }

            foreach (var visual in VisualChildren)
            {
                ((UIElement)visual).Measure(availableSize);
            }

            if (InvalidateDuringMeasure)
            {
                InvalidateMeasure();
            }

            if (ReenterLayout)
            {
                Measure(availableSize);
            }

            const int desired = 10;
            return UseAvailableSize ? availableSize : new(desired, desired);
        }

        protected override void ArrangeCore(Size finalSize)
        {
            ArrangeCount++;
            if (ThrowDuringArrange)
            {
                throw new InvalidOperationException("Arrangement failed.");
            }

            foreach (var visual in VisualChildren)
            {
                ((UIElement)visual).Arrange(new(0, 0, finalSize.Width, finalSize.Height));
            }

            if (InvalidateDuringArrange)
            {
                InvalidateArrange();
            }

            if (!ReenterLayout)
            {
                return;
            }

            Arrange(new(0, 0, finalSize.Width, finalSize.Height));
        }
    }
}
