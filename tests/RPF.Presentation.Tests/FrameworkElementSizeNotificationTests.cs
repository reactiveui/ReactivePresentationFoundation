// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks layout clip publication and size notification ordering.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class FrameworkElementSizeNotificationTests
{
    /// <summary>The precision used to compare bounds after native geometry combination.</summary>
    private const int ClipBoundsPrecision = 5;

    /// <summary>The first arrange slot.</summary>
    private static readonly Rect InitialSlot = new(0, 0, 40, 30);

    /// <summary>A slot that changes both dimensions.</summary>
    private static readonly Rect ResizedSlot = new(0, 0, 60, 50);

    /// <summary>An explicit clip inside both slots.</summary>
    private static readonly Rect ExplicitBounds = new(2, 3, 12, 14);

    /// <summary>Identifies when a layout snapshot was taken.</summary>
    private enum LayoutPhase
    {
        /// <summary>After a manual arrangement.</summary>
        AfterArrange,

        /// <summary>Inside the arrangement override.</summary>
        ArrangeOverride,

        /// <summary>During the width property notification.</summary>
        Width,

        /// <summary>During the protected render-size notification hook.</summary>
        RenderSizeChanged,

        /// <summary>During the height property notification.</summary>
        Height,

        /// <summary>During the size event.</summary>
        Size,

        /// <summary>After a failed arrangement.</summary>
        AfterFailure,

        /// <summary>After layout recovers from a failed arrangement.</summary>
        AfterRecovery,

        /// <summary>After changing the clip from a size callback.</summary>
        AfterClipChange,

        /// <summary>After calling UpdateLayout from a size callback.</summary>
        AfterNestedUpdate,
    }

#if NATIVE_WPF
    /// <summary>Checks that the process loaded the pinned native WPF runtime.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task UsesPinnedDesktopRuntime() =>
        await Assert.That(typeof(FrameworkElement).Assembly.Location)
            .Contains(@"Microsoft.WindowsDesktop.App\10.0.13\PresentationFramework.dll");
#endif

    /// <summary>Checks initial and resized clip publication before size callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManualArrangePublishesClipBeforeUpdateLayoutNotifiesSize()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        var initialBeforeUpdate = element.Observations.ToArray();
        var initialAfterArrange = element.Capture(LayoutPhase.AfterArrange);
        element.UpdateLayout();
        var initialAfterUpdate = element.Observations.ToArray();

        element.Observations.Clear();
        element.Arrange(ResizedSlot);
        var resizeBeforeUpdate = element.Observations.ToArray();
        var resizeAfterArrange = element.Capture(LayoutPhase.AfterArrange);
        element.UpdateLayout();
        var resizeAfterUpdate = element.Observations.ToArray();

        await Assert.That(initialBeforeUpdate.SequenceEqual([new(LayoutPhase.ArrangeOverride, null, default, default, false)])).IsTrue();
        await Assert.That(initialAfterArrange).IsEqualTo(
            new(LayoutPhase.AfterArrange, InitialSlot, InitialSlot.Size, default, true));
        await Assert.That(initialAfterUpdate.SequenceEqual(
            [
                initialBeforeUpdate[0],
                new(LayoutPhase.Width, InitialSlot, InitialSlot.Size, new(InitialSlot.Width, 0), true),
                new(LayoutPhase.Height, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
                new(LayoutPhase.Size, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
            ])).IsTrue();
        await Assert.That(resizeBeforeUpdate.SequenceEqual([new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true)])).IsTrue();
        await Assert.That(resizeAfterArrange).IsEqualTo(
            new(LayoutPhase.AfterArrange, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true));
        await Assert.That(resizeAfterUpdate.SequenceEqual(
            [
                resizeBeforeUpdate[0],
                new(LayoutPhase.Width, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Height, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Size, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
            ])).IsTrue();
        await Assert.That(element.SizeChanges.SequenceEqual([new(default, InitialSlot.Size, true, true), new(InitialSlot.Size, ResizedSlot.Size, true, true)])).IsTrue();
    }

    /// <summary>Checks that unsubscribing removes the selected handler from later size changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovedSizeChangedHandlerDoesNotReceiveLaterResize()
    {
        var element = new SizeProbe();
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.SizeChanges.Clear();

        List<Size> received = [];
        SizeChangedEventHandler handler = (_, args) => received.Add(args.NewSize);
        element.SizeChanged += handler;
        element.Arrange(ResizedSlot);
        element.UpdateLayout();
        element.SizeChanged -= handler;

        element.Arrange(InitialSlot);
        element.UpdateLayout();

        await Assert.That(received.SequenceEqual([ResizedSlot.Size])).IsTrue();
        await Assert.That(element.SizeChanges.SequenceEqual(
            [
                new(InitialSlot.Size, ResizedSlot.Size, true, true),
                new(ResizedSlot.Size, InitialSlot.Size, true, true),
            ])).IsTrue();
    }

    /// <summary>Checks that each actual-size property changes its value source when its first notification is delivered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualSizeValueSourcesBecomeLocalOnFirstNotificationPerDimension()
    {
        var element = new FrameworkElement();
        var widthProperty = FrameworkElement.ActualWidthProperty;
        var heightProperty = FrameworkElement.ActualHeightProperty;
        var virginWidth = DependencyPropertyHelper.GetValueSource(element, widthProperty);
        var virginHeight = DependencyPropertyHelper.GetValueSource(element, heightProperty);
        element.Measure(ResizedSlot.Size);
        element.Arrange(new(InitialSlot.X, InitialSlot.Y, InitialSlot.Width, 0));
        var pendingWidth = DependencyPropertyHelper.GetValueSource(element, widthProperty);
        var zeroHeight = DependencyPropertyHelper.GetValueSource(element, heightProperty);
        element.UpdateLayout();
        var publishedWidth = DependencyPropertyHelper.GetValueSource(element, widthProperty);
        var unnotifiedHeight = DependencyPropertyHelper.GetValueSource(element, heightProperty);

        element.Arrange(InitialSlot);
        var pendingHeight = DependencyPropertyHelper.GetValueSource(element, heightProperty);
        element.UpdateLayout();
        var publishedHeight = DependencyPropertyHelper.GetValueSource(element, heightProperty);

        await AssertValueSource(virginWidth, BaseValueSource.Default);
        await AssertValueSource(virginHeight, BaseValueSource.Default);
        await AssertValueSource(pendingWidth, BaseValueSource.Default);
        await AssertValueSource(zeroHeight, BaseValueSource.Default);
        await AssertValueSource(publishedWidth, BaseValueSource.Local);
        await AssertValueSource(unnotifiedHeight, BaseValueSource.Default);
        await AssertValueSource(pendingHeight, BaseValueSource.Default);
        await AssertValueSource(publishedHeight, BaseValueSource.Local);
    }

    /// <summary>Checks repeated manual arrangements share a single pending size event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ManualArrangementsCoalesceAndNotifyWithTheLatestClip()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();
        element.SizeChanges.Clear();

        var widerSlot = new Rect(0, 0, ResizedSlot.Width, InitialSlot.Height);
        element.Arrange(widerSlot);
        element.Arrange(ResizedSlot);
        element.UpdateLayout();

        await Assert.That(element.Observations.SequenceEqual(
            [
                new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
                new(LayoutPhase.ArrangeOverride, widerSlot, widerSlot.Size, widerSlot.Size, true),
                new(LayoutPhase.Width, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Height, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Size, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true),
            ])).IsTrue();
        await Assert.That(element.SizeChanges.SequenceEqual([new(InitialSlot.Size, ResizedSlot.Size, true, true)])).IsTrue();
    }

    /// <summary>Checks whether a detached size-only layout request is delivered by an idle dispatcher pump.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DetachedManualArrangeNeedsExplicitLayoutUpdateForSizeNotifications()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        PumpToIdle();
        var initialAfterIdle = element.Observations.ToArray();
        element.UpdateLayout();
        var initialEvents = element.SizeChanges.ToArray();
        element.Observations.Clear();
        element.SizeChanges.Clear();

        element.Arrange(ResizedSlot);
        PumpToIdle();
        var resizeAfterIdle = element.Observations.ToArray();
        element.UpdateLayout();

        await Assert.That(initialAfterIdle.SequenceEqual([new(LayoutPhase.ArrangeOverride, null, default, default, false)])).IsTrue();
        await Assert.That(initialEvents.SequenceEqual([new(default, InitialSlot.Size, true, true)])).IsTrue();
        await Assert.That(resizeAfterIdle.SequenceEqual([new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true)])).IsTrue();
        await Assert.That(element.SizeChanges.SequenceEqual([new(InitialSlot.Size, ResizedSlot.Size, true, true)])).IsTrue();
    }

    /// <summary>Checks that a valid arrangement ignores a one-ULP slot difference.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NearEqualSlotDoesNotReenterArrangeOverride()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();

        var nearSlot = new Rect(InitialSlot.X, InitialSlot.Y, double.BitIncrement(InitialSlot.Width), InitialSlot.Height);
        element.Arrange(nearSlot);
        element.UpdateLayout();
        var size = element.RenderSize;
        var clip = ReadClipBounds(element);

        await Assert.That(element.Observations).IsEmpty();
        await Assert.That(size).IsEqualTo(InitialSlot.Size);
        await Assert.That(clip).IsEqualTo(InitialSlot);
    }

    /// <summary>Checks that coalescing remembers changed dimensions even when the final size equals the previous one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoalescedSizeChangeRetainsFlagsWhenSizeReturnsToPreviousValue()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();
        element.SizeChanges.Clear();

        var widerSlot = new Rect(InitialSlot.X, InitialSlot.Y, ResizedSlot.Width, InitialSlot.Height);
        element.Arrange(widerSlot);
        element.Arrange(InitialSlot);
        element.UpdateLayout();

        await Assert.That(element.Observations.SequenceEqual(
            [
                new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
                new(LayoutPhase.ArrangeOverride, widerSlot, widerSlot.Size, widerSlot.Size, true),
                new(LayoutPhase.Width, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
                new(LayoutPhase.Size, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
            ])).IsTrue();
        await Assert.That(element.SizeChanges.SequenceEqual([new(InitialSlot.Size, InitialSlot.Size, true, false)])).IsTrue();
    }

    /// <summary>Checks that collapsing and restoring affects actual-size reads without publishing a size event.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibilityChangesUpdateSizeReadsWithoutSizeNotifications()
    {
        var element = new SizeProbe();
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();

        element.Visibility = Visibility.Collapsed;
        var collapsed = element.Capture(LayoutPhase.AfterArrange);
        element.UpdateLayout();
        var afterCollapse = element.Observations.ToArray();
        element.Visibility = Visibility.Visible;
        var restored = element.Capture(LayoutPhase.AfterArrange);
        element.UpdateLayout();
        var afterRestore = element.Observations.ToArray();

        await Assert.That(collapsed.Size).IsEqualTo(default(Size));
        await Assert.That(collapsed.DependencySize).IsEqualTo(default(Size));
        await Assert.That(restored.Size).IsEqualTo(InitialSlot.Size);
        await Assert.That(restored.DependencySize).IsEqualTo(InitialSlot.Size);
        await Assert.That(afterCollapse).IsEmpty();
        await Assert.That(afterRestore.SequenceEqual([new(LayoutPhase.ArrangeOverride, null, InitialSlot.Size, InitialSlot.Size, false)])).IsTrue();
    }

    /// <summary>Checks the virtual hook observes the published clip and controls framework notifications.</summary>
    /// <param name="suppressBase">Whether to omit the base implementation.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RenderSizeHookCanSuppressFrameworkNotifications(bool suppressBase)
    {
        var element = new SizeProbe { ClipToBounds = true, SuppressBaseSizeNotification = suppressBase };
        element.RenderSizeNotified = () => element.Observations.Add(element.Capture(LayoutPhase.RenderSizeChanged));
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();

        var arranged = new Observation(LayoutPhase.ArrangeOverride, null, default, default, false);
        var notified = new Observation(LayoutPhase.RenderSizeChanged, InitialSlot, InitialSlot.Size, default, true);
        Observation[] expected = suppressBase
            ? [arranged, notified]
            : [
                arranged,
                notified,
                new(LayoutPhase.Width, InitialSlot, InitialSlot.Size, new(InitialSlot.Width, 0), true),
                new(LayoutPhase.Height, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
                new(LayoutPhase.Size, InitialSlot, InitialSlot.Size, InitialSlot.Size, true),
            ];

        await Assert.That(element.Observations.SequenceEqual(expected)).IsTrue();
        await Assert.That(FrameworkElement.SizeChangedEvent.RoutingStrategy).IsEqualTo(RoutingStrategy.Direct);
    }

    /// <summary>Checks that changing the clip without changing the size performs only arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdateLayoutPublishesClipToggleWithoutSizeNotifications()
    {
        var element = new SizeProbe();
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();

        element.ClipToBounds = true;
        var beforeEnable = VisualTreeHelper.GetClip(element);
        element.UpdateLayout();
        var afterEnable = VisualTreeHelper.GetClip(element)?.Bounds;
        element.ClipToBounds = false;
        var beforeDisable = VisualTreeHelper.GetClip(element)?.Bounds;
        element.UpdateLayout();
        var afterDisable = VisualTreeHelper.GetClip(element);

        await Assert.That(beforeEnable).IsNull();
        await Assert.That(afterEnable).IsEqualTo(InitialSlot);
        await Assert.That(beforeDisable).IsEqualTo(InitialSlot);
        await Assert.That(afterDisable).IsNull();
        await Assert.That(element.Observations.SequenceEqual(
            [
                new(LayoutPhase.ArrangeOverride, null, InitialSlot.Size, InitialSlot.Size, false),
                new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, false),
            ])).IsTrue();
    }

    /// <summary>Checks that a custom arrange publishes the clip before an automatic size notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UpdateLayoutNotifiesSizeAfterPublishingCustomArrangeClip()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();

        element.ArrangedSize = ExplicitBounds.Size;
        element.Arranging = () => element.Clip = new RectangleGeometry(ExplicitBounds);
        element.InvalidateArrange();
        element.UpdateLayout();

        var intersection = Rect.Intersect(ExplicitBounds, new(ExplicitBounds.Size));
        await Assert.That(element.Observations.SequenceEqual(
            [
                new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, false),
                new(LayoutPhase.Width, intersection, ExplicitBounds.Size, ExplicitBounds.Size, true),
                new(LayoutPhase.Height, intersection, ExplicitBounds.Size, ExplicitBounds.Size, true),
                new(LayoutPhase.Size, intersection, ExplicitBounds.Size, ExplicitBounds.Size, true),
            ])).IsTrue();
    }

    /// <summary>Checks a throwing arrange override preserves the retained clip and queues no size change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingArrangeOverridePreservesClipAndSkipsSizeNotifications()
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();
        element.Arranging = () =>
        {
            element.Clip = new RectangleGeometry(ExplicitBounds);
            throw new InvalidOperationException("ArrangeOverride failed.");
        };

        InvalidOperationException? failure = null;
        try
        {
            element.Arrange(ResizedSlot);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var afterFailure = element.Capture(LayoutPhase.AfterFailure);
        var failureObservations = element.Observations.ToArray();
        element.Arranging = null;
        element.InvalidateArrange();
        element.UpdateLayout();
        var afterRecovery = element.Capture(LayoutPhase.AfterRecovery);
        var recoveryObservations = element.Observations.ToArray();

        await Assert.That(failure).IsNotNull();
        await Assert.That(afterFailure).IsEqualTo(
            new(LayoutPhase.AfterFailure, InitialSlot, InitialSlot.Size, InitialSlot.Size, true));
        await Assert.That(failureObservations.SequenceEqual([new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true)])).IsTrue();
        await Assert.That(afterRecovery).IsEqualTo(
            new(LayoutPhase.AfterRecovery, ExplicitBounds, InitialSlot.Size, InitialSlot.Size, true));
        await Assert.That(recoveryObservations.SequenceEqual([failureObservations[0], new(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, false)])).IsTrue();
    }

    /// <summary>Checks the clip seen by later callbacks when a width observer requests another arrange.</summary>
    /// <param name="updateInCallback">Whether to run layout explicitly from the width observer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task WidthObserverMayChangeClipAndUpdateLayout(bool updateInCallback)
    {
        var element = new SizeProbe { ClipToBounds = true };
        element.Measure(ResizedSlot.Size);
        element.Arrange(InitialSlot);
        element.UpdateLayout();
        element.Observations.Clear();
        element.WidthNotified = () =>
        {
            element.Clip = new RectangleGeometry(ExplicitBounds);
            element.Observations.Add(element.Capture(LayoutPhase.AfterClipChange));
            if (!updateInCallback)
            {
                return;
            }

            element.UpdateLayout();
            element.Observations.Add(element.Capture(LayoutPhase.AfterNestedUpdate));
        };

        element.Arrange(ResizedSlot);
        element.UpdateLayout();
        var resizeOverride = new Observation(LayoutPhase.ArrangeOverride, InitialSlot, InitialSlot.Size, InitialSlot.Size, true);
        var width = new Observation(LayoutPhase.Width, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, true);
        var clipChange = new Observation(LayoutPhase.AfterClipChange, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, false);
        var clipOverride = new Observation(LayoutPhase.ArrangeOverride, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, false);
        Observation[] expected = updateInCallback
            ? [
                resizeOverride, width, clipChange, clipOverride,
                new(LayoutPhase.AfterNestedUpdate, ExplicitBounds, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Height, ExplicitBounds, ResizedSlot.Size, ResizedSlot.Size, true),
                new(LayoutPhase.Size, ExplicitBounds, ResizedSlot.Size, ResizedSlot.Size, true),
            ]
            : [
                resizeOverride, width, clipChange,
                new(LayoutPhase.Height, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, false),
                new(LayoutPhase.Size, ResizedSlot, ResizedSlot.Size, ResizedSlot.Size, false),
                clipOverride,
            ];

        await Assert.That(element.Observations.SequenceEqual(expected)).IsTrue();
        await Assert.That(ReadClipBounds(element)).IsEqualTo(ExplicitBounds);
    }

    /// <summary>Checks the value source and the absence of value modifiers.</summary>
    /// <param name="source">The captured value source.</param>
    /// <param name="expected">The expected base value source.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertValueSource(ValueSource source, BaseValueSource expected)
    {
        await Assert.That(source.BaseValueSource).IsEqualTo(expected);
        await Assert.That(source.IsAnimated).IsFalse();
        await Assert.That(source.IsCoerced).IsFalse();
        await Assert.That(source.IsCurrent).IsFalse();
        await Assert.That(source.IsExpression).IsFalse();
    }

    /// <summary>Reads clip bounds with subpixel noise from native geometry combination removed.</summary>
    /// <param name="element">The element whose clip is observed.</param>
    /// <returns>The normalized clip bounds, or null when there is no clip.</returns>
    private static Rect? ReadClipBounds(FrameworkElement element)
    {
        var bounds = VisualTreeHelper.GetClip(element)?.Bounds;
        return bounds is { IsEmpty: false } rect
            ? new(
                Math.Round(rect.X, ClipBoundsPrecision),
                Math.Round(rect.Y, ClipBoundsPrecision),
                Math.Round(rect.Width, ClipBoundsPrecision),
                Math.Round(rect.Height, ClipBoundsPrecision))
            : bounds;
    }

    /// <summary>Pumps the owning dispatcher until idle without calling UpdateLayout.</summary>
    private static void PumpToIdle()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(
            DispatcherPriority.SystemIdle,
            new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    /// <summary>A layout snapshot taken at a specified call site.</summary>
    /// <param name="Phase">The call site.</param>
    /// <param name="Clip">The bounds of the retained clip.</param>
    /// <param name="Size">The actual size reported by CLR properties.</param>
    /// <param name="DependencySize">The actual size reported by dependency properties.</param>
    /// <param name="ArrangeValid">Whether the element reports a valid arrangement.</param>
    private readonly record struct Observation(LayoutPhase Phase, Rect? Clip, Size Size, Size DependencySize, bool ArrangeValid);

    /// <summary>A payload from the routed SizeChanged event.</summary>
    /// <param name="Previous">The prior render size.</param>
    /// <param name="Current">The new render size.</param>
    /// <param name="WidthChanged">Whether the width changed.</param>
    /// <param name="HeightChanged">Whether the height changed.</param>
    private readonly record struct SizeChange(Size Previous, Size Current, bool WidthChanged, bool HeightChanged);

    /// <summary>Records observations from framework layout and size callbacks.</summary>
    private sealed class SizeProbe : FrameworkElement
    {
        /// <summary>Initializes a new instance of the <see cref="SizeProbe"/> class.</summary>
        public SizeProbe()
        {
            SizeChanged += (_, args) =>
            {
                Observations.Add(Capture(LayoutPhase.Size));
                SizeChanges.Add(new(args.PreviousSize, args.NewSize, args.WidthChanged, args.HeightChanged));
            };
        }

        /// <summary>Gets recorded layout observations in call order.</summary>
        public List<Observation> Observations { get; } = [];

        /// <summary>Gets the event payloads in call order.</summary>
        public List<SizeChange> SizeChanges { get; } = [];

        /// <summary>Gets or sets an optional size to return from the arrange override.</summary>
        public Size? ArrangedSize { get; set; }

        /// <summary>Gets or sets a callback invoked inside the arrange override.</summary>
        public Action? Arranging { get; set; }

        /// <summary>Gets or sets a callback invoked after recording a width notification.</summary>
        public Action? WidthNotified { get; set; }

        /// <summary>Gets or sets a callback invoked during the render-size notification hook.</summary>
        public Action? RenderSizeNotified { get; set; }

        /// <summary>Gets or sets a value indicating whether to omit base render-size notifications.</summary>
        public bool SuppressBaseSizeNotification { get; set; }

        /// <summary>Captures the clip and layout state at the specified phase.</summary>
        /// <param name="phase">The call site.</param>
        /// <returns>The layout state.</returns>
        public Observation Capture(LayoutPhase phase) => new(
            phase,
            ReadClipBounds(this),
            new(ActualWidth, ActualHeight),
            new((double)GetValue(ActualWidthProperty), (double)GetValue(ActualHeightProperty)),
            IsArrangeValid);

        /// <inheritdoc />
        protected override Size ArrangeOverride(Size finalSize)
        {
            Observations.Add(Capture(LayoutPhase.ArrangeOverride));
            Arranging?.Invoke();
            return ArrangedSize ?? finalSize;
        }

        /// <inheritdoc />
        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            RenderSizeNotified?.Invoke();
            if (SuppressBaseSizeNotification)
            {
                return;
            }

            base.OnRenderSizeChanged(sizeInfo);
        }

        /// <inheritdoc />
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (ReferenceEquals(e.Property, ActualWidthProperty))
            {
                Observations.Add(Capture(LayoutPhase.Width));
                WidthNotified?.Invoke();
            }
            else if (ReferenceEquals(e.Property, ActualHeightProperty))
            {
                Observations.Add(Capture(LayoutPhase.Height));
            }
        }
    }
}
