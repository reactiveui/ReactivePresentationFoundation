// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the explicit geometry clip and its publication through layout.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class UIElementClipTests
{
    /// <summary>The size of the arranged clipping host.</summary>
    private const int Extent = 40;

    /// <summary>The initial radius of the clip.</summary>
    private const int Radius = 10;

    /// <summary>The sample point covered by the initial clip.</summary>
    private static readonly Point Center = new(20, 20);

    /// <summary>A point within the clip's bounding rectangle but outside its elliptical fill.</summary>
    private static readonly Point OutsideFill = new(11, 11);

    /// <summary>The rectangle used to compare retained clip identity.</summary>
    private static readonly Rect Rectangle = new(2, 4, 16, 18);

#if NATIVE_WPF
    /// <summary>Checks that the oracle loaded the pinned WindowsDesktop implementation.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OracleUsesWindowsDesktopTenPointZeroPointThirteen() =>
        await Assert.That(typeof(UIElement).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationCore.dll");
#endif

    /// <summary>Verifies that the public dependency property stores the explicit geometry and defaults to null.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipPropertyExposesExplicitGeometry()
    {
        var element = new Border();
        var property = UIElement.ClipProperty;
        var initial = element.Clip;
        var clip = new EllipseGeometry(Center, Radius, Radius);
        element.SetValue(property, clip);
        var assigned = element.Clip;
        element.ClearValue(property);
        var cleared = element.Clip;

        await Assert.That(property.Name).IsEqualTo(nameof(UIElement.Clip));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(Geometry));
        await Assert.That(property.GetMetadata(typeof(UIElement)).DefaultValue).IsNull();
        await Assert.That(initial).IsNull();
        await Assert.That(assigned).IsSameReferenceAs(clip);
        await Assert.That(cleared).IsNull();
    }

    /// <summary>Verifies that arranging publishes, replaces, and clears the clip while measure remains valid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipChangesPublishOnlyOnArrange()
    {
        var element = new Border();
        var first = new RectangleGeometry(Rectangle);
        var second = new EllipseGeometry(Center, Radius, Radius);
        element.Clip = first;
        var beforeMeasure = VisualTreeHelper.GetClip(element);
        element.Measure(new(Extent, Extent));
        var afterMeasure = VisualTreeHelper.GetClip(element);
        Arrange(element);
        var firstRetained = VisualTreeHelper.GetClip(element);
        element.Clip = second;
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        var replacementPending = VisualTreeHelper.GetClip(element);
        Arrange(element);
        var secondRetained = VisualTreeHelper.GetClip(element);
        element.Clip = null;
        var clearPending = VisualTreeHelper.GetClip(element);
        Arrange(element);
        var cleared = VisualTreeHelper.GetClip(element);

        await Assert.That(beforeMeasure).IsNull();
        await Assert.That(afterMeasure).IsNull();
        await Assert.That(firstRetained).IsSameReferenceAs(first);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(replacementPending).IsSameReferenceAs(first);
        await Assert.That(secondRetained).IsSameReferenceAs(second);
        await Assert.That(clearPending).IsSameReferenceAs(second);
        await Assert.That(cleared).IsNull();
    }

    /// <summary>Verifies that publishing a clip at the same size preserves the retained drawing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipOnlyLayoutUpdatePreservesRetainedDrawing()
    {
        var element = new CountingRenderElement { Width = Extent, Height = Extent };
        element.Measure(new(Extent, Extent));
        Arrange(element);
        element.UpdateLayout();
        var initialDrawing = ReadDrawing(element);
        var initialRenderCount = element.RenderCount;
        var initialRenderSize = element.RenderSize;

        var clip = new EllipseGeometry(Center, Radius, Radius);
        element.Clip = clip;
        element.UpdateLayout();
        var retainedClip = VisualTreeHelper.GetClip(element);
        var updatedDrawing = ReadDrawing(element);
        var updatedRenderCount = element.RenderCount;
        var updatedRenderSize = element.RenderSize;

        await Assert.That(initialDrawing).IsNotNull();
        await Assert.That(initialRenderCount).IsEqualTo(1);
        await Assert.That(retainedClip).IsSameReferenceAs(clip);
        await Assert.That(updatedRenderSize).IsEqualTo(initialRenderSize);
        await Assert.That(updatedDrawing?.Bounds).IsEqualTo(initialDrawing?.Bounds);
        await Assert.That(updatedRenderCount).IsEqualTo(initialRenderCount);
    }

#if !NATIVE_WPF
    /// <summary>Verifies that a reentrant clip request from a visual invalidation handler queues another arrange.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipReplacementDuringPublicationIsAppliedOnNextArrange()
    {
        var element = new Border();
        element.Measure(new(Extent, Extent));
        Arrange(element);

        var first = new RectangleGeometry(Rectangle);
        var replacement = new EllipseGeometry(Center, Radius, Radius);
        var replaced = false;
        element.Invalidated += (_, _) =>
        {
            if (replaced || !ReferenceEquals(VisualTreeHelper.GetClip(element), first))
            {
                return;
            }

            replaced = true;
            element.Clip = replacement;
        };

        element.Clip = first;
        Arrange(element);
        var requested = element.Clip;
        var published = VisualTreeHelper.GetClip(element);
        var arrangeValid = element.IsArrangeValid;
        element.UpdateLayout();
        var publishedAfterUpdate = VisualTreeHelper.GetClip(element);
        var arrangeValidAfterUpdate = element.IsArrangeValid;

        await Assert.That(replaced).IsTrue();
        await Assert.That(requested).IsSameReferenceAs(replacement);
        await Assert.That(published).IsSameReferenceAs(first);
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(publishedAfterUpdate).IsSameReferenceAs(replacement);
        await Assert.That(arrangeValidAfterUpdate).IsTrue();
    }
#endif

    /// <summary>Verifies that a failing arrange override leaves the previous visual clip until arrange succeeds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailingArrangeOverrideLeavesPreviousClipPublished()
    {
        var first = new RectangleGeometry(Rectangle);
        var second = new EllipseGeometry(Center, Radius, Radius);
        var element = new ThrowingArrangeElement { Clip = first };
        element.Measure(new(Extent, Extent));
        Arrange(element);
        element.Clip = second;
        element.FailArrange = true;
        var failure = CaptureArrangeFailure(element);
        var retainedAfterFailure = VisualTreeHelper.GetClip(element);
        element.FailArrange = false;
        Arrange(element);
        var retainedAfterSuccess = VisualTreeHelper.GetClip(element);

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retainedAfterFailure).IsSameReferenceAs(first);
        await Assert.That(retainedAfterSuccess).IsSameReferenceAs(second);
    }

    /// <summary>Verifies that a close rectangle is retained until the replacement differs in transform identity or frozen state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseRectangleReplacementRetainsPreviousVisualGeometry()
    {
        var element = new Border();
        var initial = new RectangleGeometry(Rectangle);
        element.Clip = initial;
        element.Measure(new(Extent, Extent));
        Arrange(element);

        var closeBounds = new Rect(Math.BitIncrement(Rectangle.X), Rectangle.Y, Rectangle.Width, Rectangle.Height);
        var close = new RectangleGeometry(closeBounds);
        element.Clip = close;
        Arrange(element);
        var assigned = element.Clip;
        var closeRetained = VisualTreeHelper.GetClip(element);

        var transformed = new RectangleGeometry(closeBounds) { Transform = new TranslateTransform() };
        element.Clip = transformed;
        Arrange(element);
        var transformedRetained = VisualTreeHelper.GetClip(element);

        var frozen = new RectangleGeometry(closeBounds) { Transform = transformed.Transform };
        frozen.Freeze();
        element.Clip = frozen;
        Arrange(element);
        var frozenRetained = VisualTreeHelper.GetClip(element);

        await Assert.That(assigned).IsSameReferenceAs(close);
        await Assert.That(closeRetained).IsSameReferenceAs(initial);
        await Assert.That(transformedRetained).IsSameReferenceAs(transformed);
        await Assert.That(frozenRetained).IsSameReferenceAs(frozen);
    }

    /// <summary>Verifies that the retained ellipse clips descendants and follows live geometry edits until replacement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MutableEllipseMasksDescendantHitsUntilReplacement()
    {
        var child = new Border { Background = Brushes.Red };
        var element = new Border { Child = child };
        element.Measure(new(Extent, Extent));
        Arrange(element);
        var initial = VisualTreeHelper.HitTest(element, OutsideFill)?.VisualHit;
        var clip = new EllipseGeometry(Center, Radius, Radius);
        element.Clip = clip;
        Arrange(element);
        var inside = VisualTreeHelper.HitTest(element, Center)?.VisualHit;
        var outside = VisualTreeHelper.HitTest(element, OutsideFill);

        clip.Center = OutsideFill;
        var afterMutation = VisualTreeHelper.HitTest(element, OutsideFill)?.VisualHit;
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        element.Clip = new RectangleGeometry(Rect.Empty);
        var replacementPending = VisualTreeHelper.HitTest(element, OutsideFill)?.VisualHit;
        Arrange(element);
        clip.Center = Center;
        var afterReplacement = VisualTreeHelper.HitTest(element, OutsideFill);
        var arrangeValidAfterRetiredEdit = element.IsArrangeValid;

        await Assert.That(initial).IsSameReferenceAs(child);
        await Assert.That(inside).IsSameReferenceAs(child);
        await Assert.That(outside).IsNull();
        await Assert.That(afterMutation).IsSameReferenceAs(child);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(replacementPending).IsSameReferenceAs(child);
        await Assert.That(afterReplacement).IsNull();
        await Assert.That(arrangeValidAfterRetiredEdit).IsTrue();
    }

    /// <summary>Arranges the element into its fixed test slot.</summary>
    /// <param name="element">The element to arrange.</param>
    private static void Arrange(UIElement element) => element.Arrange(new(0, 0, Extent, Extent));

    /// <summary>Reads the retained drawing after any deferred recording is complete.</summary>
    /// <param name="element">The element whose drawing is read.</param>
    /// <returns>The retained drawing, if present.</returns>
    private static DrawingGroup? ReadDrawing(UIElement element)
    {
#if !NATIVE_WPF
        using var recorder = new DrawingRecorder();
        element.RenderDrawing(recorder);
#endif
        return VisualTreeHelper.GetDrawing(element);
    }

    /// <summary>Captures an arrange error before the test performs asynchronous assertions.</summary>
    /// <param name="element">The element to arrange.</param>
    /// <returns>The failure, if arrange throws.</returns>
    private static InvalidOperationException? CaptureArrangeFailure(UIElement element)
    {
        try
        {
            Arrange(element);
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Counts how often the element records its local drawing.</summary>
    private sealed class CountingRenderElement : FrameworkElement
    {
        /// <summary>Gets the number of render callbacks.</summary>
        public int RenderCount { get; private set; }

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext)
        {
            RenderCount++;
            drawingContext.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        }
    }

    /// <summary>Allows the test to exercise the arrange failure path.</summary>
    private sealed class ThrowingArrangeElement : FrameworkElement
    {
        /// <summary>Gets or sets a value indicating whether arranging should throw.</summary>
        public bool FailArrange { get; set; }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) =>
            FailArrange ? throw new InvalidOperationException("Arrange test failure.") : finalSize;
    }
}
