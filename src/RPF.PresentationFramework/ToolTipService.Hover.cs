// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Maintains a single hover presentation session per dispatcher thread.</summary>
public static partial class ToolTipService
{
    /// <summary>Stores weakly owned observers without keeping visual trees alive.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<UIElement, TargetObservation> Observations = new();

    /// <summary>Stores the hover session for the current desktop UI thread.</summary>
    [ThreadStatic]
    private static HoverSession? _session;

    /// <summary>Routes finite host motion to the tooltip target below the pointer.</summary>
    /// <param name="window">The source surface.</param>
    /// <param name="position">The logical client pointer coordinate.</param>
    internal static void NotifyPointerMoved(Window window, Point position)
    {
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            NotifyPointerExited(window);
            return;
        }

        if (_session is not null && !ReferenceEquals(_session.Dispatcher, window.Dispatcher))
        {
            _session.Leave();
            _session = null;
        }

        (_session ??= new(window.Dispatcher)).Move(window, position);
    }

    /// <summary>Cancels pending and visible explanatory content when the source is left.</summary>
    /// <param name="window">The source surface.</param>
    internal static void NotifyPointerExited(Window window) => _session?.Leave(window);

    /// <summary>Cancels explanatory content when native focus leaves the source.</summary>
    /// <param name="window">The source surface.</param>
    internal static void NotifyWindowDeactivated(Window window) => NotifyPointerExited(window);

    /// <summary>Restarts the hovered target after an attached service setting changes.</summary>
    /// <param name="element">The changed target.</param>
    /// <param name="args">The attached property change.</param>
    private static void HandleSettingChanged(DependencyObject element, DependencyPropertyChangedEventArgs args) => _session?.SettingsChanged(element);

    /// <summary>Finds the foremost visible visual while respecting overflow and layout clips.</summary>
    /// <param name="visual">The visual subtree.</param>
    /// <param name="point">The pointer coordinate in the parent's space.</param>
    /// <returns>The visible visual at that coordinate, if present.</returns>
    private static Visual? HitTest(Visual visual, Point point)
    {
        if (visual is UIElement { Visibility: not Visibility.Visible })
        {
            return null;
        }

        var local = new Point(point.X - visual.Bounds.X, point.Y - visual.Bounds.Y);
        if (Media.VisualTreeHelper.GetTransform(visual) is { } transform &&
            (transform.Inverse is not { } inverse || !inverse.TryTransform(local, out local)))
        {
            return null;
        }

        var inside = new Rect(0, 0, visual.Bounds.Width, visual.Bounds.Height).Contains(local);
        if (IsOutsideClip(visual, local))
        {
            return null;
        }

        for (var index = visual.VisualChildren.Count - 1; index >= 0; index--)
        {
            if (HitTest(visual.VisualChildren[index], local) is { } found)
            {
                return found;
            }
        }

        return inside && visual is not UIElement { HitsOwnBounds: false } ? visual : null;
    }

    /// <summary>Checks whether a local clip excludes the pointer.</summary>
    /// <param name="visual">The visual supplying the clips.</param>
    /// <param name="point">The pointer coordinate in local space.</param>
    /// <returns>Whether any clip excludes the pointer.</returns>
    private static bool IsOutsideClip(Visual visual, Point point) =>
        (RPF.Presentation.IVisualLayoutClipProvider.GetSupplementalLayoutClip(visual) is { } clip && !clip.Contains(point)) ||
        (Media.VisualTreeHelper.GetClip(visual) is { } geometry && !geometry.FillContains(point));

    /// <summary>Checks whether a target remains connected to its source and eligible for hover.</summary>
    /// <param name="target">The explanatory content's target.</param>
    /// <param name="owner">The source surface.</param>
    /// <returns>Whether the target can still show explanatory content.</returns>
    private static bool CanShow(UIElement target, Window owner)
    {
        if (!owner.IsVisible || !GetIsEnabled(target) || GetToolTip(target) is null)
        {
            return false;
        }

        var allowDisabled = GetShowOnDisabled(target);
        for (Visual? current = target; current is not null; current = current.ParentVisual)
        {
            if (current is UIElement element && (element.Visibility != Visibility.Visible || (!allowDisabled && !element.IsEnabled)))
            {
                return false;
            }

            if (ReferenceEquals(current, owner))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Observes eligibility and detachment without strongly retaining the source element.</summary>
    private sealed class TargetObservation : IDisposable
    {
        /// <summary>Stores the visual source weakly.</summary>
        private readonly WeakReference<UIElement> _source;

        /// <summary>Stores the source's eligibility subscriptions.</summary>
        private readonly IDisposable[] _subscriptions;

        /// <summary>Prevents duplicate subscription cleanup.</summary>
        private bool _disposed;

        /// <summary>Initializes a new instance of the <see cref="TargetObservation"/> class.</summary>
        /// <param name="source">The weakly observed source.</param>
        internal TargetObservation(UIElement source)
        {
            _source = new(source);
            var observer = new EligibilityObserver();
            _subscriptions = [source.ObserveChanges(UIElement.IsEnabledProperty).Subscribe(observer), source.ObserveChanges(UIElement.VisibilityProperty).Subscribe(observer)];
            source.Invalidated += OnInvalidated;
            if (source is not FrameworkElement element)
            {
                return;
            }

            element.Unloaded += OnUnloaded;
        }

        /// <summary>Detaches source-owned notifications before another hover target is selected.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            if (!_source.TryGetTarget(out var source))
            {
                return;
            }

            source.Invalidated -= OnInvalidated;
            if (source is FrameworkElement element)
            {
                element.Unloaded -= OnUnloaded;
            }

            _ = Observations.Remove(source);
        }

        /// <summary>Checks active hover eligibility after visual invalidation or detachment.</summary>
        /// <param name="sender">The invalidated source.</param>
        /// <param name="args">The invalidation notification.</param>
        private static void OnInvalidated(object? sender, EventArgs args) => _session?.Validate();

        /// <summary>Cancels presentation when the source leaves its presented tree.</summary>
        /// <param name="sender">The unloaded source.</param>
        /// <param name="args">The lifetime notification.</param>
        private static void OnUnloaded(object? sender, RoutedEventArgs args) => _session?.Validate();

        /// <summary>Checks hover eligibility after enabled or visibility values change.</summary>
        private sealed class EligibilityObserver : IObserver<RPF.Core.ReactivePropertyChange<object?>>
        {
            /// <summary>Checks the hovered target's effective eligibility.</summary>
            /// <param name="value">The changed visual property.</param>
            public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => _session?.Validate();

            /// <summary>Completes source observation.</summary>
            public void OnCompleted()
            {
            }

            /// <summary>Terminates source observation.</summary>
            /// <param name="error">The observation error.</param>
            public void OnError(Exception error)
            {
            }
        }
    }

    /// <summary>Schedules hover deadlines while keeping pending source and owner references weak.</summary>
    private sealed partial class HoverSession
    {
        /// <summary>Stores the dispatcher-owned timer.</summary>
        private readonly Threading.DispatcherTimer _timer;

        /// <summary>Stores source-owned observations weakly until hover completes.</summary>
        private readonly List<WeakReference<TargetObservation>> _observations = [];

        /// <summary>Tracks temporary tooltip values supplied by the service.</summary>
        private readonly List<(DependencyProperty Property, DependencyObject.TrackedCurrentWrite Write)> _assignedValues = [];

        /// <summary>Stores the current surface weakly while waiting for hover.</summary>
        private WeakReference<Window>? _owner;

        /// <summary>Stores the hovered target weakly while waiting for hover.</summary>
        private WeakReference<UIElement>? _target;

        /// <summary>Stores the latest pointer coordinate for attached setting changes.</summary>
        private Point _position;

        /// <summary>Stores the tooltip only while it is presented.</summary>
        private ToolTip? _tooltip;

        /// <summary>Stores the service-owned context binding while the tooltip is open.</summary>
        private Data.BindingExpression? _contextBinding;

        /// <summary>Distinguishes a show deadline from an expiration deadline.</summary>
        private bool _waitingToShow;

        /// <summary>Stores the monotonic timestamp of the most recent completed tooltip.</summary>
        private long _lastClosed;

        /// <summary>Tracks whether the recent-close timestamp has been initialized.</summary>
        private bool _hasRecentClose;

        /// <summary>Initializes a new instance of the <see cref="HoverSession"/> class.</summary>
        /// <param name="dispatcher">The owning UI dispatcher.</param>
        internal HoverSession(Threading.Dispatcher dispatcher)
        {
            Dispatcher = dispatcher;
            _timer = new(Threading.DispatcherPriority.Normal, dispatcher);
            _timer.Tick += OnTick;
        }

        /// <summary>Gets the dispatcher owning this hover session.</summary>
        internal Threading.Dispatcher Dispatcher { get; }

        /// <summary>Selects a new explanatory target while preserving a stationary hover deadline.</summary>
        /// <param name="owner">The source surface.</param>
        /// <param name="position">The source client coordinate.</param>
        internal void Move(Window owner, Point position)
        {
            if (Dispatcher.HasShutdownStarted)
            {
                Leave();
                return;
            }

            TrackOwner(owner);
            _position = position;
            var candidate = FindCandidate(owner, position);

            // A tool tip that the keyboard opened stays while the pointer is over something without a tool tip.
            if (_fromKeyboard && candidate is null)
            {
                return;
            }

            if (_target is not null && _target.TryGetTarget(out var previous) && ReferenceEquals(previous, candidate))
            {
                Validate();
                return;
            }

            CancelTarget();
            if (candidate is null || owner.NativeHost is not RPF.Presentation.IPopupWindowHost)
            {
                return;
            }

            _target = new(candidate);
            ObserveSources(candidate);
            BeginHover(candidate);
        }

        /// <summary>Cancels a source surface's hover state and detaches lifetime notifications.</summary>
        /// <param name="owner">The optional surface whose exit is being delivered.</param>
        internal void Leave(Window? owner = null)
        {
            if (owner is not null && (_owner?.TryGetTarget(out var current) != true || !ReferenceEquals(owner, current)))
            {
                return;
            }

            CancelTarget();
            if (_owner?.TryGetTarget(out var previous) == true)
            {
                previous.Closed -= OnOwnerClosed;
            }

            _owner = null;
        }

        /// <summary>Reevaluates a changed attached setting at the last known pointer coordinate.</summary>
        /// <param name="element">The changed target.</param>
        internal void SettingsChanged(DependencyObject element)
        {
            if (!TryGetSource(out var target, out var owner) || !ReferenceEquals(target, element))
            {
                return;
            }

            var fromKeyboard = _fromKeyboard;
            CancelTarget();

            if (fromKeyboard)
            {
                BeginFromKeyboard(target, shortcut: false);
                return;
            }

            Move(owner, _position);
        }

        /// <summary>Closes pending or visible explanatory content whose source is no longer eligible.</summary>
        internal void Validate()
        {
            if (TryGetSource(out var target, out var owner) && CanShow(target, owner))
            {
                return;
            }

            CancelTarget();
        }

        /// <summary>Finds the first eligible explanatory ancestor of the foreground visual.</summary>
        /// <param name="owner">The source surface.</param>
        /// <param name="position">The source client coordinate.</param>
        /// <returns>The eligible target, if present.</returns>
        private static UIElement? FindCandidate(Window owner, Point position)
        {
            for (var current = HitTest(owner, position); current is not null; current = current.ParentVisual)
            {
                if (current is UIElement element && CanShow(element, owner))
                {
                    return element;
                }
            }

            return null;
        }

        /// <summary>Removes temporary service defaults without clearing later user choices.</summary>
        /// <param name="tooltip">The completed explanatory surface.</param>
        /// <param name="contextBinding">The completed presentation's context binding.</param>
        /// <param name="assignedValues">The completed presentation's current-value assignments.</param>
        private static void RestoreTooltipValues(
            ToolTip tooltip,
            Data.BindingExpression? contextBinding,
            (DependencyProperty Property, DependencyObject.TrackedCurrentWrite Write)[] assignedValues)
        {
            if (contextBinding is not null && ReferenceEquals(tooltip.GetBindingExpression(FrameworkElement.DataContextProperty), contextBinding))
            {
                tooltip.ClearBinding(FrameworkElement.DataContextProperty);
            }

            foreach (var (property, write) in assignedValues)
            {
                if (tooltip.OwnsTrackedCurrentValue(property, write))
                {
                    tooltip.ClearValue(property);
                }
            }
        }

        /// <summary>Tracks source ownership without strongly retaining its surface.</summary>
        /// <param name="owner">The current source surface.</param>
        private void TrackOwner(Window owner)
        {
            if (_owner is not null && _owner.TryGetTarget(out var previous) && ReferenceEquals(owner, previous))
            {
                return;
            }

            Leave();
            _owner = new(owner);
            owner.Closed += OnOwnerClosed;
        }

        /// <summary>Installs weak eligibility observations for the target's presented ancestry.</summary>
        /// <param name="target">The newly hovered target.</param>
        private void ObserveSources(UIElement target)
        {
            for (Visual? current = target; current is UIElement element; current = current.ParentVisual)
            {
                var observation = Observations.GetValue(element, static value => new(value));
                _observations.Add(new(observation));
            }
        }

        /// <summary>Chooses the initial or adjacent-target hover deadline.</summary>
        /// <param name="target">The newly hovered target.</param>
        private void BeginHover(UIElement target)
        {
            var between = TimeSpan.FromMilliseconds(GetBetweenShowDelay(target));
            var immediate = _hasRecentClose && between > TimeSpan.Zero && Dispatcher.TimeProvider.GetElapsedTime(_lastClosed) <= between;
            var delay = immediate ? 0 : GetInitialShowDelay(target);
            _waitingToShow = true;
            if (delay == 0)
            {
                Show();
                return;
            }

            StartTimer(delay);
        }

        /// <summary>Resolves pending weak references only for the duration of a UI callback.</summary>
        /// <param name="target">The live target, when available.</param>
        /// <param name="owner">The live source surface, when available.</param>
        /// <returns>Whether both pending weak references remain alive.</returns>
        private bool TryGetSource(
            [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out UIElement? target,
            [global::System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Window? owner)
        {
            target = null;
            owner = null;
            return _target is not null && _target.TryGetTarget(out target) && _owner is not null && _owner.TryGetTarget(out owner);
        }

        /// <summary>Starts a single presentation deadline without retaining source elements.</summary>
        /// <param name="milliseconds">The deadline interval.</param>
        private void StartTimer(int milliseconds)
        {
            _timer.Stop();
            _timer.Interval = TimeSpan.FromMilliseconds(milliseconds);
            _timer.Start();
        }

        /// <summary>Shows explanatory content only while the source remains valid.</summary>
        private void Show()
        {
            _timer.Stop();
            _waitingToShow = false;
            if (!TryGetSource(out var target, out var owner) || !CanShow(target, owner))
            {
                CancelTarget();
                return;
            }

            var opening = new ToolTipEventArgs(true);
            target.RaiseEvent(opening);
            if (opening.Handled)
            {
                return;
            }

            try
            {
                var content = GetToolTip(target);
                var tooltip = content as ToolTip ?? new ToolTip { Content = content };
                if (tooltip.IsOpen || (tooltip.ParentVisual is not null && !tooltip.HasOwnPopupParent))
                {
                    return;
                }

                _tooltip = tooltip;
                tooltip.Closed += OnTooltipClosed;
                PrepareTooltip(tooltip, target);
                tooltip.SetCurrentValue(ToolTip.IsOpenProperty, true);
                CompleteShow(tooltip, target);
            }
            catch
            {
                CancelTarget();
                throw;
            }
        }

        /// <summary>Supplies presentation defaults and a live target context for the current surface.</summary>
        /// <param name="tooltip">The explanatory surface.</param>
        /// <param name="target">Its source target.</param>
        private void PrepareTooltip(ToolTip tooltip, UIElement target)
        {
            tooltip.FromKeyboard = _fromKeyboard;
            AssignDefault(tooltip, ToolTip.PlacementProperty, GetPlacement(target));
            AssignDefault(tooltip, ToolTip.PlacementTargetProperty, GetPlacementTarget(target) ?? target);
            AssignDefault(tooltip, ToolTip.PlacementRectangleProperty, GetPlacementRectangle(target));
            AssignDefault(tooltip, ToolTip.HorizontalOffsetProperty, GetHorizontalOffset(target));
            AssignDefault(tooltip, ToolTip.VerticalOffsetProperty, GetVerticalOffset(target));
            if (tooltip.HasLocalValue(FrameworkElement.DataContextProperty) || target is not FrameworkElement source)
            {
                return;
            }

            _contextBinding = (Data.BindingExpression)tooltip.SetBinding(
                FrameworkElement.DataContextProperty,
                new Data.Binding(nameof(FrameworkElement.DataContext)) { Source = source, Mode = Data.BindingMode.OneWay });
        }

        /// <summary>Publishes successful hover presentation before starting the duration deadline.</summary>
        /// <param name="tooltip">The explanatory surface.</param>
        /// <param name="target">Its source target.</param>
        private void CompleteShow(ToolTip tooltip, UIElement target)
        {
            if (!ReferenceEquals(_tooltip, tooltip) || !tooltip.IsOpen)
            {
                return;
            }

            target.SetValue(IsOpenPropertyKey, true);
            StartTimer(GetShowDuration(target));
        }

        /// <summary>Supplies an attached service value without replacing a tooltip's local choice.</summary>
        /// <param name="tooltip">The tooltip receiving service defaults.</param>
        /// <param name="property">The presentation property.</param>
        /// <param name="value">The service default.</param>
        private void AssignDefault(ToolTip tooltip, DependencyProperty property, object? value)
        {
            if (tooltip.HasLocalValue(property))
            {
                return;
            }

            var write = new DependencyObject.TrackedCurrentWrite(tooltip, property);
            _assignedValues.Add((property, write));
            tooltip.SetTrackedCurrentValue(property, value!, write);
        }

        /// <summary>Closes the visible tooltip while retaining the hovered identity until the pointer moves away.</summary>
        private void Hide()
        {
            _timer.Stop();
            if (_tooltip is not { } tooltip)
            {
                return;
            }

            _tooltip = null;
            var contextBinding = _contextBinding;
            _contextBinding = null;
            var assignedValues = _assignedValues.ToArray();
            _assignedValues.Clear();
            tooltip.Closed -= OnTooltipClosed;
            if (_target?.TryGetTarget(out var target) == true)
            {
                if (tooltip.IsOpen)
                {
                    target.RaiseEvent(new ToolTipEventArgs(false));
                }

                target.SetValue(IsOpenPropertyKey, false);
            }

            _hasRecentClose = tooltip.IsOpen || _hasRecentClose;
            _lastClosed = Dispatcher.TimeProvider.GetTimestamp();
            try
            {
                tooltip.SetCurrentValue(ToolTip.IsOpenProperty, false);
            }
            finally
            {
                RestoreTooltipValues(tooltip, contextBinding, assignedValues);
                tooltip.FromKeyboard = false;
            }
        }

        /// <summary>Releases the current target, pending timer and source-owned subscriptions.</summary>
        private void CancelTarget()
        {
            try
            {
                Hide();
            }
            finally
            {
                _waitingToShow = false;
                _fromKeyboard = false;
                _target = null;
                foreach (var weak in _observations)
                {
                    if (weak.TryGetTarget(out var observation))
                    {
                        observation.Dispose();
                    }
                }

                _observations.Clear();
            }
        }

        /// <summary>Runs the due show or expiration deadline on the owning UI dispatcher.</summary>
        /// <param name="sender">The dispatcher timer.</param>
        /// <param name="args">The timer notification.</param>
        private void OnTick(object? sender, EventArgs args)
        {
            if (_waitingToShow)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        /// <summary>Releases hover when its source window closes.</summary>
        /// <param name="sender">The completed source surface.</param>
        /// <param name="args">The close notification.</param>
        private void OnOwnerClosed(object? sender, EventArgs args) => Leave(sender as Window);

        /// <summary>Releases service defaults after user or native dismissal.</summary>
        /// <param name="sender">The completed tooltip.</param>
        /// <param name="args">The routed close notification.</param>
        private void OnTooltipClosed(object? sender, RoutedEventArgs args)
        {
            _hasRecentClose = true;
            Hide();
        }
    }
}
