// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks validation adorner reference alignment and measurement reuse.</summary>
[NotInParallel]
public sealed class TemplatedAdornerTransformTests
{
    /// <summary>The width of the adorned element.</summary>
    private const double TargetWidth = 80;

    /// <summary>The height of the adorned element.</summary>
    private const double TargetHeight = 30;

    /// <summary>A singular adorner transform must not prevent inversion of its own reference subtree.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SingularExternalTransformPreservesReferenceAlignment()
    {
        const double HorizontalOffset = 7;
        const double VerticalOffset = 11;
        const double HorizontalScale = 2;
        const double VerticalScale = 3;
        const double Rotation = 90;
        const double IncomingX = 20;
        const double IncomingY = 30;
        const double ComparisonTolerance = 0.000000001;
        var placeholderFactory = new FrameworkElementFactory(typeof(AdornedElementPlaceholder));
        var rootFactory = new FrameworkElementFactory(typeof(Border));
        rootFactory.SetValue(Border.PaddingProperty, new Thickness(HorizontalOffset, VerticalOffset, 0, 0));
        rootFactory.AppendChild(placeholderFactory);
        var target = new Border { Width = TargetWidth, Height = TargetHeight };
        var decorator = new AdornerDecorator { Child = target };
        using var connection = new PresentationConnection(decorator);
        Validation.SetErrorTemplate(target, new(typeof(Control)) { VisualTree = rootFactory });
        var expression = target.SetBinding(FrameworkElement.TagProperty, new Binding { Source = "value" });
        Validation.MarkInvalid(expression, new(new ExceptionValidationRule(), expression));
        target.Measure(new(TargetWidth, TargetHeight));
        target.Arrange(new(new Size(TargetWidth, TargetHeight)));
        var adorner = decorator.AdornerLayer.GetAdorners(target)[0];
        adorner.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        adorner.Arrange(new(adorner.DesiredSize));
        var owner = (Control)VisualTreeHelper.GetChild(adorner, 0);
        var border = (Border)VisualTreeHelper.GetChild(owner, 0);
        var placeholder = (AdornedElementPlaceholder)border.Child;
        SetTransform(border, new RotateTransform(Rotation));
        SetTransform(placeholder, new ScaleTransform(HorizontalScale, VerticalScale));
        var incoming = new TranslateTransform(IncomingX, IncomingY);
        Point probe = new(VerticalScale, HorizontalScale);
        var before = adorner.GetDesiredTransform(incoming).Transform(probe);
        SetTransform(adorner, new ScaleTransform(0, 1));
        var after = adorner.GetDesiredTransform(incoming).Transform(probe);
        Point expected = new(
            (probe.Y + IncomingY - HorizontalOffset) / HorizontalScale,
            -(probe.X + IncomingX + VerticalOffset) / VerticalScale);

        await Assert.That(Math.Abs(before.X - expected.X)).IsLessThan(ComparisonTolerance);
        await Assert.That(Math.Abs(before.Y - expected.Y)).IsLessThan(ComparisonTolerance);
        await Assert.That(Math.Abs(after.X - expected.X)).IsLessThan(ComparisonTolerance);
        await Assert.That(Math.Abs(after.Y - expected.Y)).IsLessThan(ComparisonTolerance);

        Validation.ClearInvalid(expression);
        await Assert.That(() => adorner.GetDesiredTransform(incoming)).Throws<InvalidOperationException>();
    }

    /// <summary>Reference layout tolerates a one-ULP size difference while remeasuring a one-DIP difference.</summary>
    /// <param name="meaningfulDelta">Whether the render width differs by one DIP instead of one ULP.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReferenceMeasureComparisonUsesFloatingPointTolerance(bool meaningfulDelta)
    {
        var width = meaningfulDelta ? TargetWidth + 1 : double.BitIncrement(TargetWidth);
        var target = new Border { Child = new Border { Width = TargetWidth, Height = TargetHeight } };
        var decorator = new AdornerDecorator { Child = target };
        using var connection = new PresentationConnection(decorator);
        target.Measure(new(width, TargetHeight));
        target.Arrange(new(new Size(width, TargetHeight)));
        var factory = new FrameworkElementFactory(typeof(CountingPlaceholder));
        Validation.SetErrorTemplate(target, new(typeof(Control)) { VisualTree = factory });
        var expression = target.SetBinding(FrameworkElement.TagProperty, new Binding { Source = "value" });
        Validation.MarkInvalid(expression, new(new ExceptionValidationRule(), expression));

        // Complete target layout after binding setup so the reference reuse check
        // runs against a valid adorned element, as in a settled presentation source.
        target.Measure(new(width, TargetHeight));
        target.Arrange(new(new Size(width, TargetHeight)));
        var adorner = decorator.AdornerLayer.GetAdorners(target)[0];
        Size available = new(double.PositiveInfinity, double.PositiveInfinity);
        adorner.Measure(available);
        var owner = (Control)VisualTreeHelper.GetChild(adorner, 0);
        var placeholder = (CountingPlaceholder)VisualTreeHelper.GetChild(owner, 0);
        var referenceWidth = placeholder.DesiredSize.Width;
        var originalCount = placeholder.MeasureCount;
        owner.InvalidateMeasure();
        adorner.InvalidateMeasure();
        adorner.Measure(available);
        var finalCount = placeholder.MeasureCount;
        var desiredWidth = target.DesiredSize.Width;
        var renderWidth = target.RenderSize.Width;
        var isMeasureValid = target.IsMeasureValid;
        Validation.ClearInvalid(expression);

        await Assert.That(desiredWidth).IsEqualTo(TargetWidth);
        await Assert.That(renderWidth).IsEqualTo(width);
        await Assert.That(referenceWidth).IsEqualTo(width);
        await Assert.That(isMeasureValid).IsTrue();
        await Assert.That(finalCount).IsEqualTo(originalCount + (meaningfulDelta ? 1 : 0));
    }

    /// <summary>Changes the existing retained transform without adding a public rendering API.</summary>
    /// <param name="visual">The visual whose local coordinate space changes.</param>
    /// <param name="transform">The retained affine transform.</param>
    private static void SetTransform(Visual visual, Transform transform)
    {
        var property = typeof(Visual).GetProperty("LocalTransform", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The retained visual transform seam is missing.");
        property.SetValue(visual, transform);
    }

    /// <summary>Counts genuine placeholder measurement without changing its sizing behavior.</summary>
    public sealed class CountingPlaceholder : AdornedElementPlaceholder
    {
        /// <summary>Gets the number of measurement override invocations.</summary>
        public int MeasureCount { get; private set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size constraint)
        {
            MeasureCount++;
            return base.MeasureOverride(constraint);
        }
    }

    /// <summary>Provides the existing presentation-root connection required by adorner visibility updates.</summary>
    private sealed class PresentationConnection : IDisposable
    {
        /// <summary>Stores the root whose connection is limited to this test scope.</summary>
        private readonly FrameworkElement _root;

        /// <summary>Initializes a new instance of the <see cref="PresentationConnection"/> class.</summary>
        /// <param name="root">The presentation root to connect.</param>
        internal PresentationConnection(FrameworkElement root)
        {
            _root = root;
            SetConnected(true);
        }

        /// <summary>Disconnects the presentation root when the test scope completes.</summary>
        public void Dispose() => SetConnected(false);

        /// <summary>Updates the framework's existing presentation connection seam.</summary>
        /// <param name="connected">Whether the root belongs to a presentation source.</param>
        private void SetConnected(bool connected)
        {
            var method = typeof(FrameworkElement).GetMethod("SetPresentationConnected", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("The presentation-root connection seam is missing.");
            _ = method.Invoke(_root, [connected]);
        }
    }
}
