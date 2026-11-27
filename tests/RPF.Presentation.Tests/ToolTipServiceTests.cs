// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies host hover scheduling with an explicitly advanced dispatcher clock.</summary>
[NotInParallel]
public sealed partial class ToolTipServiceTests
{
    /// <summary>The logical width of each explanatory target.</summary>
    private const double TargetWidth = 80;

    /// <summary>The logical height of each explanatory target.</summary>
    private const double TargetHeight = 40;

    /// <summary>The logical width hosting two adjacent explanatory targets.</summary>
    private const double AdjacentPanelWidth = 160;

    /// <summary>The client coordinate within a target used for stable hover.</summary>
    private const double HoverCoordinate = 5;

    /// <summary>The tolerance for comparing restored placement coordinates.</summary>
    private const double CoordinateTolerance = 0.001;

    /// <summary>The local center and radius of the hover clip.</summary>
    private const double HoverClipRadius = 20;

    /// <summary>The initial hover deadline in milliseconds.</summary>
    private const int InitialHoverDelay = 25;

    /// <summary>The visible tooltip duration in milliseconds.</summary>
    private const int DisplayDuration = 50;

    /// <summary>The observation interval after expiration, in milliseconds.</summary>
    private const int PostExpiryObservationDelay = 100;

    /// <summary>The first adjacent target's initial hover deadline in milliseconds.</summary>
    private const int AdjacentHoverDelay = 40;

    /// <summary>The second target's deliberately slower hover deadline in milliseconds.</summary>
    private const int SlowAdjacentHoverDelay = 1000;

    /// <summary>The interval permitting adjacent tooltips to open immediately, in milliseconds.</summary>
    private const int BetweenHoverDelay = 15;

    /// <summary>The hover deadline used to verify pending cancellation, in milliseconds.</summary>
    private const int PendingHoverDelay = 20;

    /// <summary>The observation interval after canceling or collecting sources, in milliseconds.</summary>
    private const int PostCancellationObservationDelay = 1000;

    /// <summary>The bounded deadline for completing an isolated UI scenario.</summary>
    private const int ScenarioTimeoutSeconds = 10;

    /// <summary>The explanatory content used by ordinary hover scenarios.</summary>
    private const string HelpContent = "Help";

    /// <summary>The original bound or adjacent explanatory content.</summary>
    private const string FirstContent = "First";

    /// <summary>The replacement bound or adjacent explanatory content.</summary>
    private const string SecondContent = "Second";

    /// <summary>Verifies stable hover delays, bounded display duration and preservation of keyboard focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoverDelayAndDurationUseDispatcherClockWithoutActivation()
    {
        var result = await OnUiThread(static (factory, clock) =>
        {
            var target = new Button { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            _ = target.Focus();
            ToolTipService.SetInitialShowDelay(target, InitialHoverDelay);
            ToolTipService.SetShowDuration(target, DisplayDuration);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate - 1, HoverCoordinate));
            clock.Advance(InitialHoverDelay - 1);
            var before = ToolTipService.GetIsOpen(target);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            clock.Advance(1);
            var shown = ToolTipService.GetIsOpen(target);
            var preserved = ReferenceEquals(System.Windows.Input.Keyboard.FocusedElement, target);
            var activation = factory.Hosts[1].Activated;
            clock.Advance(DisplayDuration - 1);
            var retained = ToolTipService.GetIsOpen(target);
            clock.Advance(1);
            var expired = ToolTipService.GetIsOpen(target);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate + 1, HoverCoordinate));
            clock.Advance(PostExpiryObservationDelay);
            var didNotReopen = !ToolTipService.GetIsOpen(target);
            owner.Close();
            return (before, shown, preserved, activation, retained, expired, didNotReopen);
        });
        await Assert.That(result.before).IsFalse();
        await Assert.That(result.shown).IsTrue();
        await Assert.That(result.preserved).IsTrue();
        await Assert.That(result.activation).IsFalse();
        await Assert.That(result.retained).IsTrue();
        await Assert.That(result.expired).IsFalse();
        await Assert.That(result.didNotReopen).IsTrue();
    }

    /// <summary>Verifies adjacent explanatory targets bypass the initial delay only within the configured interval.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AdjacentHoverUsesBetweenShowDelay()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var first = new Border { ToolTip = FirstContent, Width = TargetWidth, Height = TargetHeight };
            var second = new Border { ToolTip = SecondContent, Width = TargetWidth, Height = TargetHeight };
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            _ = panel.Children.Add(first);
            _ = panel.Children.Add(second);
            var owner = new Window { Content = panel, Width = AdjacentPanelWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(first, AdjacentHoverDelay);
            ToolTipService.SetInitialShowDelay(second, SlowAdjacentHoverDelay);
            ToolTipService.SetBetweenShowDelay(first, BetweenHoverDelay);
            ToolTipService.SetBetweenShowDelay(second, BetweenHoverDelay);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            clock.Advance(AdjacentHoverDelay);
            var initial = ToolTipService.GetIsOpen(first);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(TargetWidth + HoverCoordinate, HoverCoordinate));
            var adjacent = !ToolTipService.GetIsOpen(first) && ToolTipService.GetIsOpen(second);
            PopupPresentationRuntime.NotifyPointerExited(owner);
            clock.Advance(BetweenHoverDelay + 1);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var waited = !ToolTipService.GetIsOpen(first);
            clock.Advance(AdjacentHoverDelay);
            var delayed = ToolTipService.GetIsOpen(first);
            owner.Close();
            return (initial, adjacent, waited, delayed);
        });
        await Assert.That(result.initial).IsTrue();
        await Assert.That(result.adjacent).IsTrue();
        await Assert.That(result.waited).IsTrue();
        await Assert.That(result.delayed).IsTrue();
    }

    /// <summary>Verifies that a published nonrectangular ancestor clip limits tooltip targeting in local space.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublishedAncestorClipLimitsTooltipHover()
    {
        var result = await OnUiThread(static (_, clock) =>
        {
            var target = new Border { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
            var clip = new EllipseGeometry(new(HoverClipRadius, HoverClipRadius), HoverClipRadius, HoverClipRadius);
            var panel = new Border { Child = target, Clip = clip };
            var owner = new Window { Content = panel, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            try
            {
                ToolTipService.SetInitialShowDelay(target, InitialHoverDelay);
                Point outsideFill = new(HoverCoordinate, HoverCoordinate);
                PopupPresentationRuntime.NotifyPointerMoved(owner, outsideFill);
                clock.Advance(InitialHoverDelay);
                var clipped = ToolTipService.GetIsOpen(target);

                Point insideFill = new(HoverClipRadius, HoverClipRadius);
                PopupPresentationRuntime.NotifyPointerMoved(owner, insideFill);
                clock.Advance(InitialHoverDelay);
                var inside = ToolTipService.GetIsOpen(target);
                PopupPresentationRuntime.NotifyPointerExited(owner);

                panel.Clip = null;
                owner.UpdateLayout();
                PopupPresentationRuntime.NotifyPointerMoved(owner, outsideFill);
                clock.Advance(InitialHoverDelay);
                var restored = ToolTipService.GetIsOpen(target);
                return (clipped, inside, restored);
            }
            finally
            {
                owner.Close();
            }
        });

        await Assert.That(result.clipped).IsFalse();
        await Assert.That(result.inside).IsTrue();
        await Assert.That(result.restored).IsTrue();
    }

    /// <summary>Verifies that tooltip targeting skips a visual subtree while its transform has no inverse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SingularAncestorTransformExcludesTooltipTarget()
    {
        var result = await OnUiThread(static (_, clock) =>
        {
            var target = new Border { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
            var scale = new ScaleTransform(0, 1);
            var owner = new Window
            {
                Content = new TransformHost(target, scale),
                Width = TargetWidth,
                Height = TargetHeight,
            };
            owner.Show();
            try
            {
                ToolTipService.SetInitialShowDelay(target, InitialHoverDelay);
                Point sample = new(HoverCoordinate, HoverCoordinate);
                PopupPresentationRuntime.NotifyPointerMoved(owner, sample);
                clock.Advance(InitialHoverDelay);
                var singular = ToolTipService.GetIsOpen(target);

                scale.ScaleX = 1;
                PopupPresentationRuntime.NotifyPointerMoved(owner, sample);
                clock.Advance(InitialHoverDelay);
                var invertible = ToolTipService.GetIsOpen(target);

                scale.ScaleX = 0;
                PopupPresentationRuntime.NotifyPointerMoved(owner, sample);
                var collapsed = ToolTipService.GetIsOpen(target);
                return (singular, invertible, collapsed);
            }
            finally
            {
                owner.Close();
            }
        });

        await Assert.That(result.singular).IsFalse();
        await Assert.That(result.invertible).IsTrue();
        await Assert.That(result.collapsed).IsFalse();
    }

    /// <summary>Verifies pending hover cannot outlive a pointer exit, source deactivation, disabled target or detach.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingHoverCancelsOnExitDeactivationDisableAndDetach()
    {
        var result = await OnUiThread(static (factory, clock) =>
        {
            var target = new Border { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
            var panel = new StackPanel();
            _ = panel.Children.Add(target);
            var owner = new Window { Content = panel, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(target, PendingHoverDelay);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            PopupPresentationRuntime.NotifyPointerExited(owner);
            clock.Advance(PendingHoverDelay);
            var exited = !ToolTipService.GetIsOpen(target);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            PopupPresentationRuntime.NotifyWindowDeactivated(owner);
            clock.Advance(PendingHoverDelay);
            var deactivated = !ToolTipService.GetIsOpen(target);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            target.IsEnabled = false;
            clock.Advance(PendingHoverDelay);
            var disabled = !ToolTipService.GetIsOpen(target);
            target.IsEnabled = true;
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            panel.Children.Clear();
            clock.Advance(PendingHoverDelay);
            var detached = !ToolTipService.GetIsOpen(target);
            var noSurface = factory.Hosts.Count == 1;
            owner.Close();
            return (exited, deactivated, disabled, detached, noSurface);
        });
        await Assert.That(result.exited).IsTrue();
        await Assert.That(result.deactivated).IsTrue();
        await Assert.That(result.disabled).IsTrue();
        await Assert.That(result.detached).IsTrue();
        await Assert.That(result.noSurface).IsTrue();
    }

    /// <summary>Verifies inherited context bindings and temporary placement defaults are released after close.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibleTooltipFollowsTargetContextAndReleasesServiceValues()
    {
        var result = await OnUiThread(static (factory, clock) =>
        {
            var tooltip = new ToolTip { Content = HelpContent };
            var initial = new object();
            var changed = new object();
            var target = new Border { ToolTip = tooltip, DataContext = initial, Width = TargetWidth, Height = TargetHeight };
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(target, 0);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var context = ReferenceEquals(tooltip.DataContext, initial);
            target.DataContext = changed;
            var live = ReferenceEquals(tooltip.DataContext, changed);
            target.IsEnabled = false;
            var disabled = !tooltip.IsOpen && !ToolTipService.GetIsOpen(target);
            var retainedRoot = tooltip.VisualParent;
            var cleared = !tooltip.HasLocalValue(FrameworkElement.DataContextProperty) && !tooltip.HasLocalValue(ToolTip.PlacementTargetProperty)
                && tooltip.GetBindingExpression(FrameworkElement.DataContextProperty) is null && retainedRoot is not null
                && retainedRoot.VisualParent is null && factory.Hosts[1].IsDisposed && owner.OwnedWindows.Count == 0;
            ToolTipService.SetShowOnDisabled(target, true);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var shownDisabled = tooltip.IsOpen && ReferenceEquals(tooltip.VisualParent, retainedRoot);
            ToolTipService.SetIsEnabled(target, false);
            var serviceDisabled = !tooltip.IsOpen;
            clock.Advance(PostCancellationObservationDelay);
            owner.Close();
            return (context, live, disabled, cleared, shownDisabled, serviceDisabled);
        });
        await Assert.That(result.context).IsTrue();
        await Assert.That(result.live).IsTrue();
        await Assert.That(result.disabled).IsTrue();
        await Assert.That(result.cleared).IsTrue();
        await Assert.That(result.shownDisabled).IsTrue();
        await Assert.That(result.serviceDisabled).IsTrue();
    }

    /// <summary>Verifies framework attached bindings replace visible explanatory content without retaining a previous surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ToolTipBindingReplacesVisibleContentAndOwnerCloseCleansUp()
    {
        var result = await OnUiThread(static (_, _) =>
        {
            var model = new HintModel { Hint = FirstContent };
            var target = new Border { DataContext = model, Width = TargetWidth, Height = TargetHeight };
            _ = target.SetBinding(FrameworkElement.ToolTipProperty, new Binding(nameof(HintModel.Hint)));
            ToolTipService.SetInitialShowDelay(target, 0);
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var first = (ToolTip)((ContentPresenter)owner.OwnedWindows[0].Content!).Content!;
            model.Hint = SecondContent;
            var second = (ToolTip)((ContentPresenter)owner.OwnedWindows[0].Content!).Content!;
            var replaced = !first.IsOpen && first.VisualParent?.VisualParent is null
                && first.PlacementTarget is null && first.GetBindingExpression(FrameworkElement.DataContextProperty) is null
                && Equals(second.Content, SecondContent) && owner.OwnedWindows.Count == 1;
            owner.Close();
            return (replaced, Released: !second.IsOpen && !ToolTipService.GetIsOpen(target) && second.VisualParent?.VisualParent is null
                && second.PlacementTarget is null && second.GetBindingExpression(FrameworkElement.DataContextProperty) is null);
        });
        await Assert.That(result.replaced).IsTrue();
        await Assert.That(result.Released).IsTrue();
    }

    /// <summary>Verifies a failed native open releases service defaults and allows a later hover retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedHoverOpenRollsBackAndCanRetry()
    {
        var result = await OnUiThread(static (factory, _) =>
        {
            var tooltip = new ToolTip { Content = HelpContent };
            var target = new Border { ToolTip = tooltip, Width = TargetWidth, Height = TargetHeight };
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(target, 0);
            factory.FailNextShow = true;
            var failed = false;
            try
            {
                PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var released = !tooltip.IsOpen && !ToolTipService.GetIsOpen(target) && owner.OwnedWindows.Count == 0
                && tooltip.VisualParent?.VisualParent is null && !tooltip.HasLocalValue(ToolTip.PlacementTargetProperty)
                && tooltip.GetBindingExpression(FrameworkElement.DataContextProperty) is null && factory.Hosts[1].IsDisposed;
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var retry = tooltip.IsOpen;
            owner.Close();
            return (failed, released, retry);
        });
        await Assert.That(result.failed).IsTrue();
        await Assert.That(result.released).IsTrue();
        await Assert.That(result.retry).IsTrue();
    }

    /// <summary>Verifies hover never steals a tooltip already presented in another visual tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HoverPreservesForeignTooltipParent()
    {
        var result = await OnUiThread(static (factory, _) =>
        {
            var tooltip = new ToolTip { Content = HelpContent };
            var foreignParent = new Border { Child = tooltip };
            var target = new Border { ToolTip = tooltip, Width = TargetWidth, Height = TargetHeight };
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(target, 0);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            var preserved = ReferenceEquals(tooltip.VisualParent, foreignParent) && !tooltip.IsOpen
                && !ToolTipService.GetIsOpen(target) && !tooltip.HasLocalValue(ToolTip.PlacementTargetProperty)
                && tooltip.GetBindingExpression(FrameworkElement.DataContextProperty) is null
                && factory.Hosts.Count == 1 && owner.OwnedWindows.Count == 0;
            owner.Close();
            return preserved;
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies service cleanup preserves later user assignments, including an equal-valued placement target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosePreservesUserReplacementOfServiceValues()
    {
        var result = await OnUiThread(static (_, _) =>
        {
            var tooltip = new ToolTip { Content = HelpContent };
            var target = new Border { ToolTip = tooltip, Width = TargetWidth, Height = TargetHeight };
            var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
            owner.Show();
            ToolTipService.SetInitialShowDelay(target, 0);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            tooltip.PlacementTarget = target;
            tooltip.HorizontalOffset = HoverCoordinate;
            owner.Close();
            return !tooltip.IsOpen && tooltip.HasLocalValue(ToolTip.PlacementTargetProperty)
                && ReferenceEquals(tooltip.PlacementTarget, target) && Math.Abs(tooltip.HorizontalOffset - HoverCoordinate) < CoordinateTolerance
                && tooltip.GetBindingExpression(FrameworkElement.DataContextProperty) is null;
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies completed service presentation does not retain its generated tooltip or source tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClosedGeneratedTooltipDoesNotRetainSourceOrOwner()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var references = CreateCompletedHover();
            clock.Advance(PostCancellationObservationDelay);
            CollectPendingSources();
            return !references.Owner.TryGetTarget(out _) && !references.Target.TryGetTarget(out _)
                && !references.Tooltip.TryGetTarget(out _);
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Verifies pending deadlines do not strongly retain an unreferenced source visual tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PendingHoverDoesNotRetainSourceOrOwner()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var references = CreateUnreferencedHover(clock);
            CollectPendingSources();
            var collected = !references.Owner.TryGetTarget(out _) && !references.Target.TryGetTarget(out _);
            clock.Advance(PostCancellationObservationDelay);
            return collected;
        });
        await Assert.That(result).IsTrue();
    }

    /// <summary>Completes service presentation without returning strong references to any visual.</summary>
    /// <returns>Weak references to the completed presentation and source tree.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference<Window> Owner, WeakReference<UIElement> Target, WeakReference<ToolTip> Tooltip) CreateCompletedHover()
    {
        var target = new Border { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
        var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
        owner.Show();
        ToolTipService.SetInitialShowDelay(target, 0);
        PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
        var tooltip = (ToolTip)((ContentPresenter)owner.OwnedWindows[0].Content!).Content!;
        owner.Close();
        return (new(owner), new(target), new(tooltip));
    }

    /// <summary>Creates a pending tooltip without returning a strongly owned surface.</summary>
    /// <param name="clock">The deterministic UI clock.</param>
    /// <returns>Weak references to the source and its surface.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (WeakReference<Window> Owner, WeakReference<UIElement> Target) CreateUnreferencedHover(ClockScope clock)
    {
        var target = new Border { ToolTip = HelpContent, Width = TargetWidth, Height = TargetHeight };
        var owner = new Window { Content = target, Width = TargetWidth, Height = TargetHeight };
        owner.Show();
        clock.Advance(0);
        PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
        return (new(owner), new(target));
    }

    /// <summary>Collects unreferenced sources while their pending dispatcher timer remains registered.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1021", Justification = "Forced collection verifies pending hover does not retain its source visual tree.")]
    private static void CollectPendingSources()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Runs a deterministic UI scenario while restoring shared application and factory state.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="scenario">The UI scenario.</param>
    /// <returns>The completed scenario result.</returns>
    private static async Task<T> OnUiThread<T>(Func<TestHostFactory, ClockScope, T> scenario)
    {
        var previousFactory = PresentationRuntime.HostFactory;
        var previousMeasurer = TextServices.Measurer;
        var applicationField = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;
        var previousApplication = applicationField.GetValue(null);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                T result;
                try
                {
                    applicationField.SetValue(null, null);
                    using var clock = new ClockScope();
                    var factory = new TestHostFactory();
                    PresentationRuntime.HostFactory = factory;
                    TextServices.Measurer = new TestTextMeasurer();
                    result = scenario(factory, clock);
                }
                finally
                {
                    PresentationRuntime.HostFactory = previousFactory;
                    TextServices.Measurer = previousMeasurer;
                    applicationField.SetValue(null, previousApplication);
                }

                _ = completion.TrySetResult(result);
            }
            catch (Exception error)
            {
                _ = completion.TrySetException(error);
            }
        }) { IsBackground = true };
        thread.Start();

        // A timeout ends the caller's wait; the worker retains cleanup ownership until the scenario and clock scope exit.
        return await completion.Task.WaitAsync(TimeSpan.FromSeconds(ScenarioTimeoutSeconds));
    }

    /// <summary>Hosts an arranged tooltip target beneath a transform-bearing visual.</summary>
    private sealed class TransformHost : FrameworkElement
    {
        /// <summary>The child supplying the tooltip.</summary>
        private readonly UIElement _child;

        /// <summary>Initializes a new instance of the <see cref="TransformHost"/> class.</summary>
        /// <param name="child">The tooltip target.</param>
        /// <param name="transform">The ancestor's mutable transform.</param>
        public TransformHost(UIElement child, Transform transform)
        {
            _child = child;
            var container = new ContainerVisual { Transform = transform };
            _ = container.Children.Add(child);
            AddVisualChild(container);
        }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            _child.Measure(availableSize);
            return _child.DesiredSize;
        }

        /// <inheritdoc/>
        protected override Size ArrangeOverride(Size finalSize)
        {
            _child.Arrange(new(default(Point), finalSize));
            return finalSize;
        }
    }

    /// <summary>Supplies deterministic text dimensions for tooltip content on the fake desktop surface.</summary>
    private sealed class TestTextMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides a property-notifying tooltip source for binding replacement.</summary>
    private sealed class HintModel : INotifyPropertyChanged
    {
        /// <summary>Occurs when the explanatory content changes.</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the bound explanatory content.</summary>
        public string Hint
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Hint)));
            }
        } = string.Empty;
    }

    /// <summary>Installs and advances a manual dispatcher clock on the UI test thread.</summary>
    private sealed class ClockScope : IDisposable
    {
        /// <summary>Locates the current dispatcher's thread-local slot.</summary>
        private static readonly FieldInfo CurrentField = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)!;

        /// <summary>Stores the prior dispatcher.</summary>
        private readonly Dispatcher _previous = Dispatcher.CurrentDispatcher;

        /// <summary>Stores the manual monotonic clock.</summary>
        private readonly ManualClock _clock = new();

        /// <summary>Initializes a new instance of the <see cref="ClockScope"/> class.</summary>
        public ClockScope()
        {
            Dispatcher = new(_clock);
            CurrentField.SetValue(null, Dispatcher);
        }

        /// <summary>Gets the current deterministic dispatcher.</summary>
        internal Dispatcher Dispatcher { get; }

        /// <summary>Stops pending UI work and restores the previous dispatcher.</summary>
        public void Dispose()
        {
            try
            {
                _ = System.Windows.Input.Keyboard.Focus(null);
            }
            finally
            {
                try
                {
                    Dispatcher.InvokeShutdown();
                }
                finally
                {
                    CurrentField.SetValue(null, _previous);
                }
            }
        }

        /// <summary>Advances monotonic time and executes all due UI work.</summary>
        /// <param name="milliseconds">The virtual elapsed interval.</param>
        internal void Advance(int milliseconds)
        {
            _clock.Advance(milliseconds);
            Dispatcher.Pump();
        }
    }

    /// <summary>Provides monotonic timestamps without wall-clock waits.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <summary>Stores elapsed virtual ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances the virtual timestamp.</summary>
        /// <param name="milliseconds">The virtual elapsed interval.</param>
        internal void Advance(int milliseconds) => _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }

    /// <summary>Creates host instances without strongly retaining their source windows.</summary>
    private sealed class TestHostFactory : IPresentationHostFactory
    {
        /// <summary>Gets the created host instances.</summary>
        internal List<TestHost> Hosts { get; } = [];

        /// <summary>Gets or sets whether the next surface fails to show.</summary>
        internal bool FailNextShow { get; set; }

        /// <summary>Creates a deterministic host and consumes the requested show failure.</summary>
        /// <param name="window">The surface to present.</param>
        /// <returns>The deterministic host.</returns>
        public IWindowHost Create(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            var host = new TestHost(FailNextShow);
            FailNextShow = false;
            Hosts.Add(host);
            return host;
        }
    }

    /// <summary>Records activation and placement while supplying deterministic desktop geometry.</summary>
    /// <param name="failShow">Whether the surface rejects showing.</param>
    private sealed class TestHost(bool failShow) : IPopupWindowHost
    {
        /// <summary>The source surface's logical screen X coordinate.</summary>
        private const double ClientOriginX = 20;

        /// <summary>The source surface's logical screen Y coordinate.</summary>
        private const double ClientOriginY = 30;

        /// <summary>The deterministic desktop work area's logical width.</summary>
        private const double WorkAreaWidth = 300;

        /// <summary>The deterministic desktop work area's logical height.</summary>
        private const double WorkAreaHeight = 200;

        /// <summary>Gets whether the host is presented.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Gets or sets the topmost state.</summary>
        public bool Topmost { get; set; }

        /// <summary>Gets the logical client origin.</summary>
        public Point ClientOrigin => new(ClientOriginX, ClientOriginY);

        /// <summary>Gets the deterministic desktop work area.</summary>
        public Rect WorkArea => new(0, 0, WorkAreaWidth, WorkAreaHeight);

        /// <summary>Gets whether native activation was requested.</summary>
        internal bool Activated { get; private set; }

        /// <summary>Gets whether the native surface has been released.</summary>
        internal bool IsDisposed { get; private set; }

        /// <summary>Shows the surface or throws a deterministic failure.</summary>
        public void Show()
        {
            if (failShow)
            {
                throw new InvalidOperationException("The test host rejected its show operation.");
            }

            IsOpen = true;
        }

        /// <summary>Records whether popup placement requested activation.</summary>
        /// <param name="bounds">The transient bounds.</param>
        /// <param name="activate">Whether activation was requested.</param>
        public void ConfigurePopup(Rect bounds, bool activate) => Activated = activate;

        /// <summary>Pumps the deterministic surface.</summary>
        public void Pump()
        {
        }

        /// <summary>Invalidates the deterministic surface.</summary>
        public void Invalidate()
        {
        }

        /// <summary>Releases the deterministic surface.</summary>
        public void Dispose()
        {
            IsOpen = false;
            IsDisposed = true;
        }
    }
}
