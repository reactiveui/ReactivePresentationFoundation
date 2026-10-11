// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks layout clip publication and its interaction with explicit geometry.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class UIElementLayoutClipTests
{
    /// <summary>The regular layout slot.</summary>
    private static readonly Rect Slot = new(0, 0, 32, 32);

    /// <summary>The slot used to force a horizontal overflow or changed clip.</summary>
    private static readonly Rect NarrowSlot = new(0, 0, 20, 32);

    /// <summary>A sample inside both operand fills.</summary>
    private static readonly Point Intersection = new(27, 24);

    /// <summary>A sample covered only by the explicit ellipse.</summary>
    private static readonly Point OutsideSlot = new(36, 24);

    /// <summary>A sample inside the slot and ellipse bounds but outside its fill.</summary>
    private static readonly Point OutsideEllipse = new(17, 12);

    /// <summary>The center of the explicit ellipse, near the right edge of the slot.</summary>
    private static readonly Point EllipseCenter = new(30, 24);

#if !NATIVE_WPF
    /// <summary>The ink extent used to distinguish the provider from the widened layout geometry.</summary>
    private static readonly Rect WideInk = new(0, 0, 48, 32);
#endif

    /// <summary>Verifies that a virgin element can report a zero-size diagnostic clip before publishing any visual clip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VirginClipToBoundsKeepsLayoutValidityAndReportsEmptyBounds()
    {
        var element = new Border();
        var original = LayoutInformation.GetLayoutClip(element);
        element.ClipToBounds = true;
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        var layoutClip = LayoutInformation.GetLayoutClip(element);
        var layoutBounds = layoutClip?.Bounds;
        var visualClip = VisualTreeHelper.GetClip(element);

        await Assert.That(original).IsNull();
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsTrue();
        await Assert.That(layoutClip).IsTypeOf<RectangleGeometry>();
        await Assert.That(layoutBounds).IsEqualTo(new Rect(0, 0, 0, 0));
        await Assert.That(visualClip).IsNull();
    }

    /// <summary>Verifies that layout bounds publish on arrange and close rectangles retain their identity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClipToBoundsPublishesAndClearsOnlyOnArrange()
    {
        var element = new Border { ClipToBounds = true };
        var initial = VisualTreeHelper.GetClip(element);
        element.Measure(Slot.Size);
        var afterMeasure = VisualTreeHelper.GetClip(element);
        element.Arrange(Slot);
        var first = (RectangleGeometry)VisualTreeHelper.GetClip(element);
        var firstBounds = first.Rect;
        var isFrozen = first.IsFrozen;
        var explicitClip = element.Clip;
        element.InvalidateArrange();
        element.Arrange(Slot);
        var repeated = VisualTreeHelper.GetClip(element);
        first.Rect = NarrowSlot;
        var editedBounds = VisualTreeHelper.GetClip(element).Bounds;
        var arrangeValidAfterEdit = element.IsArrangeValid;
        element.InvalidateArrange();
        element.Arrange(Slot);
        var restored = VisualTreeHelper.GetClip(element);
        var restoredBounds = restored.Bounds;
        element.ClipToBounds = false;
        var pendingRemoval = VisualTreeHelper.GetClip(element);
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        element.Arrange(Slot);
        var removed = VisualTreeHelper.GetClip(element);
        element.ClipToBounds = true;
        var pendingAddition = VisualTreeHelper.GetClip(element);
        element.Arrange(NarrowSlot);
        var narrowBounds = VisualTreeHelper.GetClip(element).Bounds;

        await Assert.That(initial).IsNull();
        await Assert.That(afterMeasure).IsNull();
        await Assert.That(firstBounds).IsEqualTo(Slot);
        await Assert.That(isFrozen).IsFalse();
        await Assert.That(explicitClip).IsNull();
        await Assert.That(repeated).IsSameReferenceAs(first);
        await Assert.That(editedBounds).IsEqualTo(NarrowSlot);
        await Assert.That(arrangeValidAfterEdit).IsTrue();
        await Assert.That(ReferenceEquals(restored, first)).IsFalse();
        await Assert.That(restoredBounds).IsEqualTo(Slot);
        await Assert.That(pendingRemoval).IsSameReferenceAs(restored);
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(removed).IsNull();
        await Assert.That(pendingAddition).IsNull();
        await Assert.That(narrowBounds).IsEqualTo(NarrowSlot);
    }

    /// <summary>Verifies operand ordering, live changes and when a combined visual clip is replaced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutAndExplicitClipsPublishAsLiveIntersection()
    {
        var clip = CreateEllipse();
        var element = new Border { ClipToBounds = true, Clip = clip };
        Arrange(element);
        var first = (CombinedGeometry)VisualTreeHelper.GetClip(element);
        var firstLayout = (RectangleGeometry)first.Geometry1;
        var layoutBounds = firstLayout.Rect;
        var initialMode = first.GeometryCombineMode;
        var initialExplicit = first.Geometry2;
        var combinedFrozen = first.IsFrozen;
        var beforeMutation = first.FillContains(OutsideEllipse);
        var insideIntersection = first.FillContains(Intersection);
        var outsideLayout = first.FillContains(OutsideSlot);
        clip.Center = OutsideEllipse;
        var afterMutation = first.FillContains(OutsideEllipse);
        var measureValid = element.IsMeasureValid;
        var arrangeValid = element.IsArrangeValid;
        var pendingArrange = VisualTreeHelper.GetClip(element);
        element.Arrange(Slot);
        var second = (CombinedGeometry)VisualTreeHelper.GetClip(element);
        var secondLayout = second.Geometry1;
        var secondExplicit = second.Geometry2;
        element.Arrange(Slot);
        var repeated = VisualTreeHelper.GetClip(element);
        element.ClipToBounds = false;
        var pendingDisable = VisualTreeHelper.GetClip(element);
        element.Arrange(Slot);
        var explicitOnly = VisualTreeHelper.GetClip(element);
        element.ClipToBounds = true;
        element.Clip = null;
        var pendingLayout = VisualTreeHelper.GetClip(element);
        element.Arrange(Slot);
        var layoutOnly = VisualTreeHelper.GetClip(element);
        var layoutOnlyBounds = layoutOnly.Bounds;

        await Assert.That(initialMode).IsEqualTo(GeometryCombineMode.Intersect);
        await Assert.That(layoutBounds).IsEqualTo(Slot);
        await Assert.That(initialExplicit).IsSameReferenceAs(clip);
        await Assert.That(combinedFrozen).IsFalse();
        await Assert.That(beforeMutation).IsFalse();
        await Assert.That(insideIntersection).IsTrue();
        await Assert.That(outsideLayout).IsFalse();
        await Assert.That(afterMutation).IsTrue();
        await Assert.That(measureValid).IsTrue();
        await Assert.That(arrangeValid).IsFalse();
        await Assert.That(pendingArrange).IsSameReferenceAs(first);
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(firstLayout, secondLayout)).IsFalse();
        await Assert.That(secondExplicit).IsSameReferenceAs(clip);
        await Assert.That(repeated).IsSameReferenceAs(second);
        await Assert.That(pendingDisable).IsSameReferenceAs(second);
        await Assert.That(explicitOnly).IsSameReferenceAs(clip);
        await Assert.That(pendingLayout).IsSameReferenceAs(clip);
        await Assert.That(layoutOnly).IsTypeOf<RectangleGeometry>();
        await Assert.That(layoutOnlyBounds).IsEqualTo(Slot);
    }

    /// <summary>Verifies that a failed arrange leaves the complete old clip published.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailingArrangeRetainsBothOperandsUntilRecovery()
    {
        var clip = CreateEllipse();
        var element = new ThrowingElement { ClipToBounds = true, Clip = clip };
        Arrange(element);
        var first = (CombinedGeometry)VisualTreeHelper.GetClip(element);
        element.Clip = null;
        element.FailArrange = true;
        var failure = CaptureArrangeFailure(element);
        var afterFailure = VisualTreeHelper.GetClip(element);
        var afterFailureLayout = LayoutInformation.GetLayoutClip(element);
        var oldOperand = first.Geometry2;
        var oldBounds = first.Geometry1.Bounds;
        element.FailArrange = false;
        element.Arrange(NarrowSlot);
        var afterRecovery = VisualTreeHelper.GetClip(element);
        var newBounds = afterRecovery.Bounds;

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(afterFailure).IsSameReferenceAs(first);
        await Assert.That(afterFailureLayout).IsNull();
        await Assert.That(oldOperand).IsSameReferenceAs(clip);
        await Assert.That(oldBounds).IsEqualTo(Slot);
        await Assert.That(afterRecovery).IsTypeOf<RectangleGeometry>();
        await Assert.That(newBounds).IsEqualTo(NarrowSlot);
    }

    /// <summary>Verifies that Canvas bypasses FrameworkElement's automatic slot clip and opts into its render bounds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CanvasUsesRenderBoundsInsteadOfOverflowingSlot()
    {
        const int Width = 40;
        var element = new Canvas { Width = Width, HorizontalAlignment = HorizontalAlignment.Right };
        var framework = new Border { Width = Width, HorizontalAlignment = HorizontalAlignment.Right };
        element.Measure(NarrowSlot.Size);
        element.Arrange(NarrowSlot);
        framework.Measure(NarrowSlot.Size);
        framework.Arrange(NarrowSlot);
        var initial = VisualTreeHelper.GetClip(element);
        var frameworkBounds = VisualTreeHelper.GetClip(framework).Bounds;
        element.ClipToBounds = true;
        element.Arrange(NarrowSlot);
        var canvasClip = VisualTreeHelper.GetClip(element);
        var canvasFrozen = canvasClip.IsFrozen;
        var canvasBounds = canvasClip.Bounds;
        var layoutBounds = LayoutInformation.GetLayoutClip(element)?.Bounds;

        await Assert.That(initial).IsNull();
        await Assert.That(frameworkBounds).IsEqualTo(new(Width - NarrowSlot.Width, 0, NarrowSlot.Width, NarrowSlot.Height));
        await Assert.That(canvasClip).IsTypeOf<RectangleGeometry>();
        await Assert.That(canvasFrozen).IsFalse();
        await Assert.That(canvasBounds).IsEqualTo(new(0, 0, Width, NarrowSlot.Height));
        await Assert.That(layoutBounds).IsEqualTo(canvasBounds);
    }

    /// <summary>Verifies that overflow discovered after arrange uses the full slot on the other axis.</summary>
    /// <param name="width">The ink width returned from ArrangeOverride.</param>
    /// <param name="height">The ink height returned from ArrangeOverride.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(56, 16)]
    [Arguments(16, 56)]
    public async Task AutomaticOverflowClipUsesPostArrangeInkAndFullSlot(int width, int height)
    {
        var inkSize = new Size(width, height);
        var element = new FixedInkElement(inkSize)
        {
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Arrange(element);
        var renderSize = element.RenderSize;
        var publishedBounds = VisualTreeHelper.GetClip(element)?.Bounds;
        var reportedBounds = LayoutInformation.GetLayoutClip(element)?.Bounds;

        await Assert.That(renderSize).IsEqualTo(inkSize);
        await Assert.That(publishedBounds).IsEqualTo(Slot);
        await Assert.That(reportedBounds).IsEqualTo(Slot);
    }

    /// <summary>Verifies that a clean arrange leaves the protected query unclipped even when queried with a smaller slot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProtectedLayoutClipQueryUsesTheCompletedArrangeState()
    {
        var element = new LayoutClipProbe();
        Arrange(element);
        var renderSize = element.RenderSize;
        var queriedClip = element.QueryLayoutClip(new(1, 1));

        await Assert.That(renderSize).IsEqualTo(Slot.Size);
        await Assert.That(queriedClip).IsNull();
    }

    /// <summary>Verifies that overflow aligned outside the slot moves the local clip opposite to the visual offset.</summary>
    /// <param name="horizontal">The horizontal alignment.</param>
    /// <param name="vertical">The vertical alignment.</param>
    /// <param name="clipX">The expected local clip offset on the x axis.</param>
    /// <param name="clipY">The expected local clip offset on the y axis.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(HorizontalAlignment.Center, VerticalAlignment.Center, 12, 8)]
    [Arguments(HorizontalAlignment.Right, VerticalAlignment.Bottom, 24, 16)]
    public async Task OverflowAlignmentMovesClipInLocalCoordinates(
        HorizontalAlignment horizontal,
        VerticalAlignment vertical,
        int clipX,
        int clipY)
    {
        const int InkWidth = 56;
        const int InkHeight = 48;
        var element = new FixedInkElement(new(InkWidth, InkHeight))
        {
            HorizontalAlignment = horizontal,
            VerticalAlignment = vertical,
        };
        Arrange(element);
        var offset = VisualTreeHelper.GetOffset(element);
        var clip = VisualTreeHelper.GetClip(element);
        var bounds = clip?.Bounds;

        await Assert.That(offset).IsEqualTo(new(-clipX, -clipY));
        await Assert.That(bounds).IsEqualTo(new Rect(clipX, clipY, Slot.Width, Slot.Height));
    }

    /// <summary>Verifies that a finite maximum clips local ink and intersects any smaller layout slot.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FiniteMaxWidthClipsInkAndIntersectsSmallerSlot()
    {
        const int InkWidth = 56;
        const int InkHeight = 16;
        const int MaxWidth = 24;
        var inkSize = new Size(InkWidth, InkHeight);
        var element = new FixedInkElement(inkSize)
        {
            MaxWidth = MaxWidth,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
        };
        Arrange(element);
        var normalSize = element.RenderSize;
        var normalBounds = VisualTreeHelper.GetClip(element)?.Bounds;
        element.Arrange(NarrowSlot);
        var narrowSize = element.RenderSize;
        var narrowBounds = VisualTreeHelper.GetClip(element)?.Bounds;

        await Assert.That(normalSize).IsEqualTo(inkSize);
        await Assert.That(normalBounds).IsEqualTo(new Rect(0, 0, MaxWidth, InkHeight));
        await Assert.That(narrowSize).IsEqualTo(inkSize);
        await Assert.That(narrowBounds).IsEqualTo(new Rect(0, 0, NarrowSlot.Width, InkHeight));
    }

    /// <summary>Verifies that a maximum changed in ArrangeOverride takes effect on the next layout pass.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MaxWidthChangedDuringArrangeClipsOnTheNextLayoutPass()
    {
        var element = new ChangingMaxWidthElement { HorizontalAlignment = HorizontalAlignment.Left };
        Arrange(element);
        var firstClip = VisualTreeHelper.GetClip(element);
        var firstMeasureValid = element.IsMeasureValid;
        var firstRenderSize = element.RenderSize;
        element.UpdateLayout();
        var updatedClip = VisualTreeHelper.GetClip(element);
        var updatedBounds = updatedClip?.Bounds;
        var updatedMeasureValid = element.IsMeasureValid;
        var updatedArrangeValid = element.IsArrangeValid;
        var updatedRenderSize = element.RenderSize;

        await Assert.That(firstClip).IsNull();
        await Assert.That(firstMeasureValid).IsFalse();
        await Assert.That(firstRenderSize).IsEqualTo(Slot.Size);
        await Assert.That(updatedClip).IsTypeOf<RectangleGeometry>();
        await Assert.That(updatedBounds).IsEqualTo(new Rect(0, 0, ChangingMaxWidthElement.RequestedMaxWidth, Slot.Height));
        await Assert.That(updatedMeasureValid).IsTrue();
        await Assert.That(updatedArrangeValid).IsTrue();
        await Assert.That(updatedRenderSize).IsEqualTo(Slot.Size);
    }

    /// <summary>Verifies that the slot overflow comparison uses the maximum-clamped ink width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SlotOverflowGateComparesAgainstMaximumClampedInk()
    {
        const double InitialMaxWidth = 31.99999999999999;
        const double SlotWidth = 31.99999999999998;
        var element = new ChangingMaxWidthElement { MaxWidth = InitialMaxWidth };
        var slot = new Rect(0, 0, SlotWidth, Slot.Height);
        element.Measure(slot.Size);
        element.Arrange(slot);
        var renderSize = element.RenderSize;
        var changedMaxWidth = element.MaxWidth;
        var publishedClip = VisualTreeHelper.GetClip(element);

        await Assert.That(renderSize).IsEqualTo(Slot.Size);
        await Assert.That(changedMaxWidth).IsEqualTo((double)ChangingMaxWidthElement.RequestedMaxWidth);
        await Assert.That(publishedClip).IsNull();
    }

    /// <summary>Verifies that a margin changed during arrange affects the clip before it affects visual placement.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarginChangedDuringArrangeAffectsClipBeforePlacement()
    {
        const int FirstOffsetX = -12;
        const int UpdatedOffsetX = -10;
        const int LocalClipX = 14;
        const int ClipWidth = 28;
        var element = new ChangingMarginElement { HorizontalAlignment = HorizontalAlignment.Center };
        Arrange(element);
        var firstOffset = VisualTreeHelper.GetOffset(element);
        var firstClipBounds = VisualTreeHelper.GetClip(element)?.Bounds;
        element.UpdateLayout();
        var updatedOffset = VisualTreeHelper.GetOffset(element);
        var updatedClipBounds = VisualTreeHelper.GetClip(element)?.Bounds;

        await Assert.That(firstOffset).IsEqualTo(new(FirstOffsetX, 0));
        await Assert.That(firstClipBounds).IsEqualTo(new Rect(LocalClipX, 0, ClipWidth, Slot.Height));
        await Assert.That(updatedOffset).IsEqualTo(new(UpdatedOffsetX, 0));
        await Assert.That(updatedClipBounds).IsEqualTo(firstClipBounds);
    }

    /// <summary>Verifies that only the base element's layout rectangle can be read from a foreign thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BaseUIElementLayoutRectangleIsFrozenButFrameworkRectangleIsMutable()
    {
        var bare = new UIElement { ClipToBounds = true };
        var framework = new FrameworkElement { ClipToBounds = true };
        Arrange(bare);
        Arrange(framework);
        var bareClip = VisualTreeHelper.GetClip(bare);
        var frameworkClip = VisualTreeHelper.GetClip(framework);
        var bareFrozen = bareClip.IsFrozen;
        var frameworkFrozen = frameworkClip.IsFrozen;
        var (bareBounds, frameworkFailure) = await Task.Run(() => (bareClip.Bounds, CaptureReadFailure(() => _ = frameworkClip.Bounds)));

        await Assert.That(bareFrozen).IsTrue();
        await Assert.That(frameworkFrozen).IsFalse();
        await Assert.That(bareBounds).IsEqualTo(Slot);
        await Assert.That(frameworkFailure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Verifies that the layout diagnostic produces separate geometry and honors layout validity.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LayoutInformationReportsFreshLayoutGeometryOnlyWhenValid()
    {
        var element = new Border { ClipToBounds = true, Clip = CreateEllipse() };
        Arrange(element);
        var retained = (CombinedGeometry)VisualTreeHelper.GetClip(element);
        var first = (RectangleGeometry)LayoutInformation.GetLayoutClip(element)!;
        var second = LayoutInformation.GetLayoutClip(element);
        var bounds = first.Rect;
        var secondBounds = second?.Bounds;
        first.Rect = NarrowSlot;
        var retainedBounds = retained.Geometry1.Bounds;
        element.InvalidateArrange();
        var arrangeInvalid = LayoutInformation.GetLayoutClip(element);
        var stillPublished = VisualTreeHelper.GetClip(element);
        element.Arrange(Slot);
        element.InvalidateMeasure();
        var measureInvalid = LayoutInformation.GetLayoutClip(element);

        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(ReferenceEquals(first, retained.Geometry1)).IsFalse();
        await Assert.That(bounds).IsEqualTo(Slot);
        await Assert.That(secondBounds).IsEqualTo(Slot);
        await Assert.That(retainedBounds).IsEqualTo(Slot);
        await Assert.That(arrangeInvalid).IsNull();
        await Assert.That(stillPublished).IsSameReferenceAs(retained);
        await Assert.That(measureInvalid).IsNull();
    }

    /// <summary>Verifies that clipping a descendant masks hit tests by the intersection fill.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CombinedClipUsesBothFillsForHits()
    {
        const int ChildSize = 48;
        var clip = CreateEllipse();
        var child = new Border { Background = Brushes.Red, Width = ChildSize, Height = ChildSize };
        var element = new Canvas { ClipToBounds = true, Clip = clip, Children = { child } };
        Arrange(element);
        var insideHit = VisualTreeHelper.HitTest(element, Intersection)?.VisualHit;
        var layoutMiss = VisualTreeHelper.HitTest(element, OutsideSlot);
        var ellipseMiss = VisualTreeHelper.HitTest(element, OutsideEllipse);
        clip.Center = OutsideEllipse;
        var mutatedHit = VisualTreeHelper.HitTest(element, OutsideEllipse)?.VisualHit;

        await Assert.That(insideHit).IsSameReferenceAs(child);
        await Assert.That(layoutMiss).IsNull();
        await Assert.That(ellipseMiss).IsNull();
        await Assert.That(mutatedHit).IsSameReferenceAs(child);
    }

#if !NATIVE_WPF
    /// <summary>Verifies that a custom provider stays effective when its rectangle matches the original layout clip.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CustomUIElementProviderStillClipsAfterThePublishedRectangleChanges()
    {
        var element = new CustomProviderElement { ClipToBounds = true };
        Arrange(element);
        var root = new ContainerVisual();
        _ = root.Children.Add(element);
        var published = (RectangleGeometry)VisualTreeHelper.GetClip(element);
        var original = published.Rect;
        var initialBounds = VisualTreeHelper.GetDescendantBounds(root);
        published.Rect = WideInk;
        var current = VisualTreeHelper.GetClip(element);
        var currentBounds = current.Bounds;
        var afterMutation = VisualTreeHelper.GetDescendantBounds(root);

        await Assert.That(original).IsEqualTo(Slot);
        await Assert.That(initialBounds).IsEqualTo(Slot);
        await Assert.That(current).IsSameReferenceAs(published);
        await Assert.That(currentBounds).IsEqualTo(WideInk);
        await Assert.That(afterMutation).IsEqualTo(Slot);
    }

    /// <summary>Verifies that supplemental layout clip queries require the element's owning thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SupplementalUIElementClipRejectsForeignThreadQueries()
    {
        var element = new CustomProviderElement { ClipToBounds = true };
        Arrange(element);
        var originalReadCount = element.LayoutClipReadCount;
        InvalidOperationException? failure = null;
        Thread worker = new(() => failure = CaptureReadFailure(() => _ = IVisualLayoutClipProvider.GetSupplementalLayoutClip(element)));
        worker.Start();
        worker.Join();
        var afterWorkerReadCount = element.LayoutClipReadCount;
        var ownerClip = IVisualLayoutClipProvider.GetSupplementalLayoutClip(element);

        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(afterWorkerReadCount).IsEqualTo(originalReadCount);
        await Assert.That(ownerClip).IsEqualTo(Slot);
    }

    /// <summary>Verifies that the visual bounds walker still applies an independent provider on a raw visual.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RawVisualProviderClipsDescendantBoundsWithoutPublishingGeometry()
    {
        var visual = new CustomProviderVisual();
        using (var drawing = visual.RenderOpen())
        {
            drawing.DrawRectangle(Brushes.Red, null, WideInk);
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(visual);
        var published = VisualTreeHelper.GetClip(visual);
        var bounds = VisualTreeHelper.GetDescendantBounds(root);

        await Assert.That(published).IsNull();
        await Assert.That(bounds).IsEqualTo(NarrowSlot);
    }

    /// <summary>Verifies that a clip-to-bounds change during publication queues a follow-up arrange.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReentrantClipToBoundsToggleQueuesTheNextArrange()
    {
        var element = new Border();
        Arrange(element);
        Geometry? observed = null;
        element.Invalidated += (_, _) =>
        {
            if (observed is not null || VisualTreeHelper.GetClip(element) is not { } published)
            {
                return;
            }

            observed = published;
            element.ClipToBounds = false;
        };

        element.ClipToBounds = true;
        element.Arrange(Slot);
        var requested = element.ClipToBounds;
        var retained = VisualTreeHelper.GetClip(element);
        var arrangePending = element.IsArrangeValid;
        element.UpdateLayout();
        var afterUpdate = VisualTreeHelper.GetClip(element);
        var arrangeValid = element.IsArrangeValid;

        await Assert.That(observed).IsTypeOf<RectangleGeometry>();
        await Assert.That(requested).IsFalse();
        await Assert.That(retained).IsSameReferenceAs(observed);
        await Assert.That(arrangePending).IsFalse();
        await Assert.That(afterUpdate).IsNull();
        await Assert.That(arrangeValid).IsTrue();
    }
#endif

    /// <summary>Creates the ellipse that overlaps the right edge of the slot.</summary>
    /// <returns>A mutable ellipse clip.</returns>
    private static EllipseGeometry CreateEllipse()
    {
        const int Radius = 14;
        return new(EllipseCenter, Radius, Radius);
    }

    /// <summary>Measures and arranges an element in the regular slot.</summary>
    /// <param name="element">The element to lay out.</param>
    private static void Arrange(UIElement element)
    {
        element.Measure(Slot.Size);
        element.Arrange(Slot);
    }

    /// <summary>Captures the failure from arranging into the narrower slot.</summary>
    /// <param name="element">The element to arrange.</param>
    /// <returns>The layout failure, if any.</returns>
    private static InvalidOperationException? CaptureArrangeFailure(UIElement element)
    {
        try
        {
            element.Arrange(NarrowSlot);
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Captures any thread access violation when reading a clip.</summary>
    /// <param name="read">The clip query to invoke.</param>
    /// <returns>The access violation, if any.</returns>
    private static InvalidOperationException? CaptureReadFailure(Action read)
    {
        try
        {
            read();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

#if !NATIVE_WPF
    /// <summary>Supplies a rectangle equal to the built-in layout clip while painting a wider area.</summary>
    private sealed class CustomProviderElement : FrameworkElement, IVisualLayoutClipProvider
    {
        /// <summary>Gets the number of times the custom provider has been queried.</summary>
        public int LayoutClipReadCount { get; private set; }

        /// <inheritdoc/>
        public Rect? LayoutClip
        {
            get
            {
                LayoutClipReadCount++;
                return Slot;
            }
        }

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext drawingContext) =>
            drawingContext.DrawRectangle(Brushes.Red, null, WideInk);
    }

    /// <summary>Supplies a provider clip without UI element layout.</summary>
    private sealed class CustomProviderVisual : DrawingVisual, IVisualLayoutClipProvider
    {
        /// <inheritdoc/>
        public Rect? LayoutClip => NarrowSlot;
    }
#endif

    /// <summary>Exposes the protected layout clip query for a supplied slot size.</summary>
    private sealed class LayoutClipProbe : FrameworkElement
    {
        /// <summary>Queries the layout clip without arranging again.</summary>
        /// <param name="slotSize">The requested slot size.</param>
        /// <returns>The computed clip, if any.</returns>
        public Geometry? QueryLayoutClip(Size slotSize) => GetLayoutClip(slotSize);
    }

    /// <summary>Returns a predetermined ink size after arrange regardless of the offered layout slot.</summary>
    /// <param name="inkSize">The size to report after arranging.</param>
    private sealed class FixedInkElement(Size inkSize) : FrameworkElement
    {
        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) => inkSize;
    }

    /// <summary>Changes its maximum while continuing to render the full test slot.</summary>
    private sealed class ChangingMaxWidthElement : FrameworkElement
    {
        /// <summary>The maximum width requested during arrange.</summary>
        public const int RequestedMaxWidth = 16;

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            MaxWidth = RequestedMaxWidth;
            return Slot.Size;
        }
    }

    /// <summary>Changes its margin while returning ink wider than the offered slot.</summary>
    private sealed class ChangingMarginElement : FrameworkElement
    {
        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            const int LeftMargin = 4;
            const int InkWidth = 56;
            Margin = new(LeftMargin, 0, 0, 0);
            return new(InkWidth, Slot.Height);
        }
    }

    /// <summary>Allows a test to interrupt an arrange before visual clip publication.</summary>
    private sealed class ThrowingElement : FrameworkElement
    {
        /// <summary>Gets or sets whether the next arrange should throw.</summary>
        public bool FailArrange { get; set; }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize) =>
            FailArrange ? throw new InvalidOperationException("Arrange test failure.") : finalSize;
    }
}
