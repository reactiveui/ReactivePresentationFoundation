// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Stopwatch = System.Diagnostics.Stopwatch;

namespace System.Windows;

/// <summary>Coordinates dispatcher-wide local layout requests using the accepted constraints and slots.</summary>
public partial class UIElement
{
    /// <summary>Owns layout queues without extending the dispatcher's lifetime.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<Threading.Dispatcher, LayoutState> LayoutStates = new();

    /// <summary>The element's pending measurement request.</summary>
    private LinkedListNode<UIElement>? _measureRequest;

    /// <summary>The element's pending arrangement request.</summary>
    private LinkedListNode<UIElement>? _arrangeRequest;

    /// <summary>The element's pending render-size change.</summary>
    private SizeChangedInfo? _pendingSizeChange;

    /// <summary>The slot currently being arranged.</summary>
    private Rect _arrangingSlot;

    /// <summary>Gets the slot assigned to this element by the last arrange.</summary>
    internal Rect LayoutSlot => _previousFinalRect;

    /// <summary>Gets the slot used by framework arrangement.</summary>
    internal Rect ArrangingSlot => _arranging ? _arrangingSlot : LayoutSlot;

    /// <summary>Completes pending layout and size notifications throughout this dispatcher.</summary>
    public void UpdateLayout()
    {
        VerifyAccess();
        GetLayoutState().Update();
        GC.KeepAlive(this); // A size callback can trigger collection before the receiver's notification.
    }

    /// <summary>Suspends the actual detached visual subtree while retaining dirty flags and accepted sizes.</summary>
    /// <param name="visual">The root whose parent pointer has been removed.</param>
    internal static void SuspendLayout(Media.Visual visual)
    {
        if (visual.IsLayoutIslandRoot || visual.IsLayoutSuspended)
        {
            return;
        }

        visual.IsLayoutSuspended = true;
        for (var index = 0; index < visual.VisualChildren.Count; index++)
        {
            SuspendLayout(visual.VisualChildren[index]);
        }
    }

    /// <summary>Drops the pending layout requests of a tree that no presentation source presents any more, so that the next window of the thread does not lay it out.</summary>
    /// <param name="root">The root visual of the source; null when it had none.</param>
    /// <remarks>The tree keeps its dirty flags: it is laid out again when somebody asks, as a visual brush or a new source does.</remarks>
    internal static void DropRootLayoutRequests(Media.Visual? root)
    {
        if (root is null)
        {
            return;
        }

        if (root is UIElement element)
        {
            var layout = element.GetLayoutState();
            layout.RemoveMeasure(element);
            layout.RemoveArrange(element);
        }

        for (var index = 0; index < root.VisualChildren.Count; index++)
        {
            DropRootLayoutRequests(root.VisualChildren[index]);
        }
    }

    /// <summary>Resumes dirty visual descendants before reattachment callbacks can request layout.</summary>
    /// <param name="parent">The committed physical parent.</param>
    /// <param name="visual">The committed physical child.</param>
    internal static void ResumeLayout(Media.Visual parent, Media.Visual visual)
    {
        if (parent.IsLayoutSuspended || visual.IsLayoutIslandRoot)
        {
            return;
        }

        visual.IsLayoutSuspended = false;
        if (visual is UIElement element)
        {
            element.ResumeLayoutRequests();
        }

        for (var index = 0; index < visual.VisualChildren.Count; index++)
        {
            ResumeLayout(visual, visual.VisualChildren[index]);
        }
    }

    /// <summary>Gets the element whose layout most recently failed on a dispatcher.</summary>
    /// <param name="dispatcher">The dispatcher.</param>
    /// <returns>The failing element, or null when no layout has failed on the dispatcher.</returns>
    internal static UIElement? FindLayoutExceptionElement(Threading.Dispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        return LayoutStates.TryGetValue(dispatcher, out var state) ? state.RecoveryElement : null;
    }

    /// <summary>Requests parent measurement when a child's accepted desired size changes.</summary>
    /// <param name="child">The child whose measurement completed.</param>
    protected virtual void OnChildDesiredSizeChanged(UIElement child)
    {
        if (!IsMeasureValid)
        {
            return;
        }

        InvalidateMeasure();
    }

    /// <summary>Compares arrangement slots using the layout tolerance.</summary>
    /// <param name="previous">The accepted arrangement slot.</param>
    /// <param name="current">The proposed arrangement slot.</param>
    /// <returns>Whether the slot has remained effectively unchanged.</returns>
    private static bool AreArrangeSlotsClose(Rect previous, Rect current) =>
        previous.IsEmpty || current.IsEmpty
            ? previous.IsEmpty && current.IsEmpty
            : AreLayoutCoordinatesClose(previous.X, current.X) && AreLayoutCoordinatesClose(previous.Y, current.Y) &&
                AreLayoutCoordinatesClose(previous.Width, current.Width) && AreLayoutCoordinatesClose(previous.Height, current.Height);

    /// <summary>Accumulates changes until the dispatcher's next layout drain.</summary>
    /// <param name="layout">The current dispatcher layout state.</param>
    /// <param name="previous">The render size before this arrangement.</param>
    private void QueueRenderSizeChange(LayoutState layout, Size previous)
    {
        var current = RenderSize;
        var widthChanged = !AreLayoutCoordinatesClose(previous.Width, current.Width);
        var heightChanged = !AreLayoutCoordinatesClose(previous.Height, current.Height);
        if (_pendingSizeChange is { } pending)
        {
            pending.Update(widthChanged, heightChanged);
        }
        else if (widthChanged || heightChanged)
        {
            layout.PushSizeChange(new(this, previous, widthChanged, heightChanged));
        }
    }

    /// <summary>Finds the nearest actual layout parent through non-layout visual bridges.</summary>
    /// <returns>The nearest visual ancestor that participates in layout.</returns>
    private UIElement? GetLayoutParent()
    {
        for (var visual = ParentVisual; visual is not null; visual = visual.ParentVisual)
        {
            if (visual is UIElement parent)
            {
                return parent;
            }
        }

        return null;
    }

    /// <summary>Gets the owner-thread coordinator shared by every element in this dispatcher.</summary>
    /// <returns>The dispatcher-affine layout state.</returns>
    private LayoutState GetLayoutState() => LayoutStates.GetValue(Dispatcher, static dispatcher => new(dispatcher));

    /// <summary>Restores only previously requested layout work when a suspended element returns.</summary>
    private void ResumeLayoutRequests()
    {
        if (!IsMeasureValid && _hasMeasured)
        {
            GetLayoutState().QueueMeasure(this);
        }

        if (IsArrangeValid || !_hasArranged)
        {
            return;
        }

        GetLayoutState().QueueArrange(this);
    }

    /// <summary>Retains presentation notifications while native suspend/resume preserves layout validity.</summary>
    /// <param name="failure">The first failure from parent transition callbacks.</param>
    private void InvalidateReparentedLayout(ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        RunInteractionCallback(InteractionCallbackKind.Visual, ref failure);
    }

    /// <summary>Remembers a collapsed or suspended constraint without replacing its accepted desired size.</summary>
    /// <param name="constraint">The parent's current offered space.</param>
    /// <returns>Whether collapsed or suspended layout bypassed actual measurement.</returns>
    private bool TryBypassMeasure(Size constraint)
    {
        if (_visibilityCache != Visibility.Collapsed && !IsLayoutSuspended)
        {
            return false;
        }

        GetLayoutState().RemoveMeasure(this);
        if (_previousAvailableSize.Equals(constraint))
        {
            return true;
        }

        IsMeasureValid = false;
        _measureVersion++;
        _previousAvailableSize = constraint;
        return true;
    }

    /// <summary>Remembers a collapsed or suspended slot without replacing its accepted render size or clean flags.</summary>
    /// <param name="slot">The parent's current arrangement slot.</param>
    /// <returns>Whether collapsed or suspended layout bypassed actual arrangement.</returns>
    private bool TryBypassArrange(Rect slot)
    {
        if (_visibilityCache != Visibility.Collapsed && !IsLayoutSuspended)
        {
            return false;
        }

        _previousFinalRect = slot;
        Bounds = slot;
        GetLayoutState().RemoveArrange(this);
        return true;
    }

    /// <summary>Signals native collapsed desired-size changes independently of actual child measurement.</summary>
    /// <param name="previous">The previous accepted visibility.</param>
    /// <param name="failure">The original callback failure preserved through visibility cleanup.</param>
    private void UpdateVisibilityLayout(Visibility previous, ref Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        if (previous != Visibility.Collapsed && _visibilityCache != Visibility.Collapsed)
        {
            InvalidateRenderOnly();
            return;
        }

        try
        {
            GetLayoutParent()?.OnChildDesiredSizeChanged(this);
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        if (_visibilityCache != Visibility.Visible)
        {
            InvalidateRenderOnly();
            return;
        }

        try
        {
            InvalidateVisual();
        }
        catch (Exception exception)
        {
            failure ??= Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }
    }

    /// <summary>Invalidates arrangement for a real measurement without inventing a first arrangement.</summary>
    private void BeginMeasureLayout()
    {
        IsArrangeValid = false;
        _arrangeVersion++;
        if (!_hasArranged)
        {
            return;
        }

        GetLayoutState().QueueArrange(this);
    }

    /// <summary>Removes a completed request while preserving retained callback scheduling.</summary>
    private void CompleteMeasureLayout()
    {
        if (!IsMeasureValid)
        {
            return;
        }

        GetLayoutState().RemoveMeasure(this);
    }

    /// <summary>Removes a completed arrangement request.</summary>
    private void CompleteArrangeLayout()
    {
        if (!IsArrangeValid)
        {
            return;
        }

        GetLayoutState().RemoveArrange(this);
    }

    /// <summary>Publishes a size change after the measurement callback has completed.</summary>
    private void NotifyParentDesiredSizeChanged()
    {
        var parent = GetLayoutParent();
        if (parent?._measuring != false)
        {
            return;
        }

        parent.OnChildDesiredSizeChanged(this);
    }

    /// <summary>Holds dispatcher-affine layout queues and deferred size notifications.</summary>
    /// <param name="dispatcher">The owner-thread dispatcher shared by the pending elements.</param>
    private sealed class LayoutState(Threading.Dispatcher dispatcher)
    {
        /// <summary>Bounds the rounds of one synchronous drain, in which an arrangement asks for another measurement, before yielding to other dispatcher work.</summary>
        private const int RoundLimit = 153;

        /// <summary>Bounds the layout passes that LayoutUpdated handlers request within one update, as WPF bounds its layout loop.</summary>
        private const int LayoutUpdatedPassLimit = 153;

        /// <summary>Allows a small number of weak tickets to accumulate before the first compaction.</summary>
        private const int MinimumSizeChangePruneCount = 32;

        /// <summary>Lets the list grow between compactions when its notifications remain live.</summary>
        private const int SizeChangePruneGrowthFactor = 2;

        /// <summary>Measurement requests, with newest requests at the head like native layout.</summary>
        private readonly LinkedList<UIElement> _measures = new();

        /// <summary>Arrangement requests, with newest requests at the head like native layout.</summary>
        private readonly LinkedList<UIElement> _arranges = new();

        /// <summary>Chooses the next measurement without scanning the whole queue again after every request.</summary>
        private readonly TopMostSelector _measureSelector = new(true);

        /// <summary>Chooses the next arrangement without scanning the whole queue again after every request.</summary>
        private readonly TopMostSelector _arrangeSelector = new(false);

        /// <summary>The elements with LayoutUpdated subscribers, held weakly.</summary>
        private readonly List<WeakReference<UIElement>> _layoutUpdatedElements = [];

        /// <summary>Pending notifications in insertion order, without retaining detached elements.</summary>
        private List<WeakReference<SizeChangedInfo>>? _sizeChanges;

        /// <summary>The pending count at which to prune collected size changes again.</summary>
        private int _sizeChangePruneCount = MinimumSizeChangePruneCount;

        /// <summary>The posted render-priority layout drain.</summary>
        private Threading.DispatcherOperation? _scheduled;

        /// <summary>The last queue-owned failing element whose subtree must recover on the next drain.</summary>
        private UIElement? _recoveryElement;

        /// <summary>Preserves an existing render request, then yields subsequent failures to application idle.</summary>
        private Threading.DispatcherPriority? _recoveryPriority;

        /// <summary>The number of active explicit layout callbacks.</summary>
        private int _depth;

        /// <summary>Whether a drain already owns the queues.</summary>
        private bool _updating;

        /// <summary>Whether an element is receiving its size notifications.</summary>
        private bool _notifyingSize;

        /// <summary>Allows input and shutdown to run when callbacks keep requesting more layout.</summary>
        private bool _yielding;

        /// <summary>Whether a measure or arrange did work since LayoutUpdated was last raised, as WPF raises it only after such work.</summary>
        private bool _firePostLayoutEvents;

        /// <summary>Gets the last queue-owned failing element, or null.</summary>
        internal UIElement? RecoveryElement => _recoveryElement;

        /// <summary>Gets whether another measure or arrange request must run before notifications.</summary>
        private bool HasLayoutRequests => _measures.Count != 0 || _arranges.Count != 0;

        /// <summary>Gets whether this drain can deliver a deferred size change.</summary>
        private bool HasSizeNotifications => !_notifyingSize && _sizeChanges is not null;

        /// <summary>Enters one accepted explicit layout pass.</summary>
        internal void Enter()
        {
            _depth++;
            _firePostLayoutEvents = true;
        }

        /// <summary>Releases a pass before posting any remaining work.</summary>
        internal void Exit()
        {
            _depth--;
            Schedule();
        }

        /// <summary>Pushes a new size notification onto the dispatcher's pending list.</summary>
        /// <param name="change">The first change for the element since the last notification.</param>
        internal void PushSizeChange(SizeChangedInfo change)
        {
            if (dispatcher.HasShutdownStarted)
            {
                return;
            }

            if (_sizeChanges is null)
            {
                dispatcher.ShutdownFinished += ClearPendingSizeChanges;
                _sizeChanges = [];
            }
            else if (_sizeChanges.Count >= _sizeChangePruneCount)
            {
                _ = _sizeChanges.RemoveAll(static ticket => !ticket.TryGetTarget(out _));
                _sizeChangePruneCount = Math.Max(MinimumSizeChangePruneCount, _sizeChanges.Count * SizeChangePruneGrowthFactor);
            }

            change.Element._pendingSizeChange = change;
            _sizeChanges.Add(new(change));
        }

        /// <summary>Queues one previously measured element.</summary>
        /// <param name="element">The locally invalidated element.</param>
        internal void QueueMeasure(UIElement element)
        {
            if (element.IsLayoutSuspended)
            {
                return;
            }

            if (element._measureRequest is null)
            {
                element._measureRequest = _measures.AddFirst(element);
                _measureSelector.Invalidate();
            }

            Schedule();
        }

        /// <summary>Queues one previously arranged element.</summary>
        /// <param name="element">The locally invalidated element.</param>
        internal void QueueArrange(UIElement element)
        {
            if (element.IsLayoutSuspended)
            {
                return;
            }

            if (element._arrangeRequest is null)
            {
                element._arrangeRequest = _arranges.AddFirst(element);
                _arrangeSelector.Invalidate();
            }

            Schedule();
        }

        /// <summary>Removes measurement work completed by either explicit layout or the queue.</summary>
        /// <param name="element">The completed element.</param>
        internal void RemoveMeasure(UIElement element)
        {
            if (element._measureRequest is { } request)
            {
                _measures.Remove(request);
                element._measureRequest = null;
            }

            CancelIfEmpty();
        }

        /// <summary>Removes arrangement work completed by either explicit layout or the queue.</summary>
        /// <param name="element">The completed element.</param>
        internal void RemoveArrange(UIElement element)
        {
            if (element._arrangeRequest is { } request)
            {
                _arranges.Remove(request);
                element._arrangeRequest = null;
            }

            CancelIfEmpty();
        }

        /// <summary>Registers an element that has LayoutUpdated subscribers.</summary>
        /// <param name="element">The subscribing element.</param>
        internal void AddLayoutUpdated(UIElement element) => _layoutUpdatedElements.Add(new(element));

        /// <summary>Drains all local measurements before each highest-ancestor arrangement.</summary>
        internal void Update()
        {
            if (_depth != 0 || _updating || dispatcher.HasShutdownStarted || (_notifyingSize && !HasLayoutRequests))
            {
                return;
            }

            var pendingPriority = _scheduled?.Priority;
            CancelScheduled();
            _recoveryPriority = null;
            _updating = true;
            _yielding = false;
            var hadLayout = HasLayoutRequests;
            UIElement? currentElement = null;
            try
            {
                // As in WPF, layout that LayoutUpdated handlers request runs in the same update, so that UpdateLayout returns settled.
                for (var passes = 0; passes < LayoutUpdatedPassLimit; passes++)
                {
                    Drain(ref currentElement);
                    RaiseLayoutUpdated();
                    if (!HasLayoutRequests || _yielding)
                    {
                        break;
                    }
                }

                // As WPF does after layout, ask the mouse device to hit test again, once, where content may have moved under a still pointer.
                PostMouseSynchronize(hadLayout);
            }
            catch
            {
                RecordLayoutFailure(currentElement, pendingPriority);
                throw;
            }
            finally
            {
                _updating = false;
                Schedule();
            }
        }

        /// <summary>Asks the mouse device, and the observers of <see cref="Input.InputManager.HitTestInvalidatedAsync"/>, to hit test again after a layout pass that did work.</summary>
        /// <param name="hadLayout">Whether the pass had layout requests to run.</param>
        private static void PostMouseSynchronize(bool hadLayout)
        {
            if (!hadLayout)
            {
                return;
            }

            Input.Mouse.PrimaryDevice.PostSynchronize();
            Input.InputManager.SafeCurrentNotifyHitTestInvalidated();
        }

        /// <summary>Invalidates accepted phases without application notifications or layout reentry.</summary>
        /// <param name="visual">The recovery tree's current visual node.</param>
        private static void InvalidateRecoveryTree(Media.Visual visual)
        {
            if (visual is UIElement element)
            {
                element.IsMeasureValid = false;
                element.IsArrangeValid = false;
                element._measureVersion++;
                element._arrangeVersion++;
            }

            for (var index = 0; index < visual.VisualChildren.Count; index++)
            {
                InvalidateRecoveryTree(visual.VisualChildren[index]);
            }
        }

        /// <summary>Preserves explicit root slots except content-sized unbounded dimensions.</summary>
        /// <param name="element">The pending arrangement element.</param>
        /// <returns>The native accepted arrangement slot.</returns>
        private static Rect GetArrangeRect(UIElement element)
        {
            var slot = element._previousFinalRect;
            if (element.GetLayoutParent() is not null)
            {
                return slot;
            }

            return new(
                0,
                0,
                double.IsPositiveInfinity(element._previousAvailableSize.Width) ? element.DesiredSize.Width : slot.Width,
                double.IsPositiveInfinity(element._previousAvailableSize.Height) ? element.DesiredSize.Height : slot.Height);
        }

        /// <summary>Re-dirties the failing element's complete current tree before a subsequent queue-owned retry.</summary>
        private void RecoverFailedTree()
        {
            if (_recoveryElement is not { } root)
            {
                return;
            }

            _recoveryElement = null;
            while (root.GetLayoutParent() is { } parent)
            {
                root = parent;
            }

            InvalidateRecoveryTree(root);
            QueueMeasure(root);
            QueueArrange(root);
        }

        /// <summary>Schedules recovery without replacing a failing element already reported by a nested update.</summary>
        /// <param name="current">The element running its layout phase, if any.</param>
        /// <param name="pendingPriority">The priority of the layout operation that was pending.</param>
        private void RecordLayoutFailure(UIElement? current, Threading.DispatcherPriority? pendingPriority)
        {
            _recoveryElement ??= current;
            _recoveryPriority ??= current is null
                ? Threading.DispatcherPriority.ApplicationIdle
                : pendingPriority ?? Threading.DispatcherPriority.ApplicationIdle;
        }

        /// <summary>Raises LayoutUpdated on every live subscribed element after layout that did work settles.</summary>
        private void RaiseLayoutUpdated()
        {
            if (HasLayoutRequests || !_firePostLayoutEvents)
            {
                return;
            }

            if (_layoutUpdatedElements.Count == 0)
            {
                _firePostLayoutEvents = false;
                return;
            }

            _ = _layoutUpdatedElements.RemoveAll(static weak => !weak.TryGetTarget(out var element) || !element.HasLayoutUpdatedHandlers);
            var count = _layoutUpdatedElements.Count;
            var snapshot = Buffers.ArrayPool<WeakReference<UIElement>>.Shared.Rent(Math.Max(count, 1));
            try
            {
                _layoutUpdatedElements.CopyTo(snapshot);
                for (var i = 0; i < count; i++)
                {
                    if (snapshot[i].TryGetTarget(out var element))
                    {
                        element.RaiseLayoutUpdated();
                    }
                }
            }
            finally
            {
                Buffers.ArrayPool<WeakReference<UIElement>>.Shared.Return(snapshot, clearArray: true);
            }

            // As in WPF, which clears the flag after the handlers run, work they did directly does not raise the event again.
            _firePostLayoutEvents = false;
        }

        /// <summary>Settles layout before each size notification until work is done or the drain must yield.</summary>
        /// <param name="currentElement">The current queue owner retained for exception recovery.</param>
        private void Drain(ref UIElement? currentElement)
        {
            var rounds = RoundLimit;

            // A clean tree has nothing to recover or drain, so it does not disable processing, which allocates a scope.
            if (_recoveryElement is not null)
            {
                using (dispatcher.DisableProcessing())
                {
                    RecoverFailedTree();
                }
            }

            while (rounds > 0)
            {
                if (HasLayoutRequests)
                {
                    using (dispatcher.DisableProcessing())
                    {
                        DrainLayoutRequests(ref currentElement, ref rounds);
                    }
                }

                currentElement = null;
                if (HasLayoutRequests || !HasSizeNotifications)
                {
                    break;
                }

                rounds--;
                NotifySizeChanges();
            }

            _yielding = HasLayoutRequests;
        }

        /// <summary>Runs rounds of measurement and arrangement until the queues are empty or the drain must yield.</summary>
        /// <param name="currentElement">The current queue owner retained for exception recovery.</param>
        /// <param name="rounds">The number of rounds still allowed before yielding; a phase that takes too long uses up the rest.</param>
        private void DrainLayoutRequests(ref UIElement? currentElement, ref int rounds)
        {
            while (rounds > 0 && HasLayoutRequests)
            {
                rounds = MeasurePending(ref currentElement) && ArrangePending(ref currentElement) ? rounds - 1 : 0;
            }

            _measureSelector.Release();
            _arrangeSelector.Release();
        }

        /// <summary>Measures pending elements, highest ancestors first, until none is left.</summary>
        /// <param name="currentElement">The current queue owner retained for exception recovery.</param>
        /// <returns>False when the phase took too long and has to yield.</returns>
        private bool MeasurePending(ref UIElement? currentElement)
        {
            var budget = default(PhaseBudget);
            while (_measureSelector.Select(_measures) is { } measure)
            {
                if (!budget.TryContinue())
                {
                    return false;
                }

                currentElement = measure;
                measure.Measure(measure._previousAvailableSize);
            }

            return true;
        }

        /// <summary>Arranges pending elements, highest ancestors first, until none is left or one asks for measurement.</summary>
        /// <param name="currentElement">The current queue owner retained for exception recovery.</param>
        /// <returns>False when the phase took too long and has to yield.</returns>
        private bool ArrangePending(ref UIElement? currentElement)
        {
            var budget = default(PhaseBudget);
            while (_measures.Count == 0 && _arrangeSelector.Select(_arranges) is { } arrange)
            {
                if (!budget.TryContinue())
                {
                    return false;
                }

                currentElement = arrange;
                arrange.Arrange(GetArrangeRect(arrange));
            }

            return true;
        }

        /// <summary>Delivers size changes until a callback requests further layout.</summary>
        private void NotifySizeChanges()
        {
            _updating = false;
            _notifyingSize = true;
            try
            {
                while (!HasLayoutRequests && TakeSizeChange() is { } change)
                {
                    change.Element.OnRenderSizeChanged(change);
                }
            }
            finally
            {
                _notifyingSize = false;
                _updating = true;
            }
        }

        /// <summary>Removes the newest surviving notification before its element can arrange again.</summary>
        /// <returns>The next live size change, if any.</returns>
        private SizeChangedInfo? TakeSizeChange()
        {
            if (_sizeChanges is not { } changes)
            {
                return null;
            }

            SizeChangedInfo? change = null;
            while (changes.Count > 0)
            {
                var ticket = changes[^1];
                changes.RemoveAt(changes.Count - 1);
                if (!ticket.TryGetTarget(out change))
                {
                    continue;
                }

                change.Element._pendingSizeChange = null;
                break;
            }

            if (changes.Count == 0)
            {
                ReleaseSizeChanges();
            }

            return change;
        }

        /// <summary>Releases pending size changes when their dispatcher finishes shutting down.</summary>
        /// <param name="sender">The dispatcher raising the event.</param>
        /// <param name="e">The shutdown notification.</param>
        private void ClearPendingSizeChanges(object? sender, EventArgs e)
        {
            if (_sizeChanges is not { } changes)
            {
                return;
            }

            foreach (var ticket in changes)
            {
                if (!ticket.TryGetTarget(out var change))
                {
                    continue;
                }

                change.Element._pendingSizeChange = null;
            }

            ReleaseSizeChanges();
        }

        /// <summary>Discards the notification list and retires its shutdown callback.</summary>
        private void ReleaseSizeChanges()
        {
            _sizeChanges = null;
            _sizeChangePruneCount = MinimumSizeChangePruneCount;
            dispatcher.ShutdownFinished -= ClearPendingSizeChanges;
        }

        /// <summary>Posts a single layout drain without synchronously reentering active callbacks.</summary>
        private void Schedule()
        {
            if (_scheduled is not null || _updating || _notifyingSize || _depth != 0 || dispatcher.HasShutdownStarted)
            {
                return;
            }

            // Arrangement alone queues a size change for a later layout or presentation pass.
            if (!HasLayoutRequests && (_recoveryPriority is null || !HasSizeNotifications))
            {
                return;
            }

            var priority = _recoveryPriority ?? GetPendingPriority();
            _scheduled = dispatcher.Schedule(PostedUpdate, priority, dispatcher.Timestamp, observeFailure: true);
        }

        /// <summary>Gets ordinary render scheduling or the bounded loop's background yield priority.</summary>
        /// <returns>The accepted non-recovery request priority.</returns>
        private Threading.DispatcherPriority GetPendingPriority() =>
            _yielding ? Threading.DispatcherPriority.Background : Threading.DispatcherPriority.Render;

        /// <summary>Releases the posted operation before entering the guarded drain.</summary>
        private void PostedUpdate()
        {
            _scheduled = null;
            Update();
        }

        /// <summary>Retires stale dispatcher callbacks after explicit layout already settled all requests.</summary>
        private void CancelIfEmpty()
        {
            if (HasLayoutRequests || _sizeChanges is not null)
            {
                return;
            }

            CancelScheduled();
        }

        /// <summary>Releases a redundant posted operation while preserving accepted requests.</summary>
        private void CancelScheduled()
        {
            _ = _scheduled?.Abort();
            _scheduled = null;
        }

        /// <summary>
        /// Bounds one measurement or arrangement phase by time, as WPF does: the first elements are free, and the clock is read only once for
        /// each further batch. Layout of many elements therefore settles in one update, and an element that always asks again still yields.
        /// </summary>
        private struct PhaseBudget
        {
            /// <summary>The number of elements between two reads of the clock.</summary>
            private const int BatchSize = 153;

            /// <summary>The time in milliseconds after which a phase yields.</summary>
            private const int TimeLimitMilliseconds = 306;

            /// <summary>The elements of the current batch.</summary>
            private int _count;

            /// <summary>The timestamp at the end of the first batch; zero before.</summary>
            private long _start;

            /// <summary>Counts one more element.</summary>
            /// <returns>Whether the phase may go on.</returns>
            internal bool TryContinue()
            {
                _count++;
                if (_count <= BatchSize)
                {
                    return true;
                }

                _count = 0;
                if (_start != 0)
                {
                    return Stopwatch.GetElapsedTime(_start).TotalMilliseconds <= TimeLimitMilliseconds;
                }

                _start = Stopwatch.GetTimestamp();
                return true;
            }
        }

        /// <summary>
        /// Chooses the first highest ancestor in native newest-first request order. One pass collects every request at the smallest depth;
        /// later choices read that batch until a request is added or any visual changes its parent, which are the only events that can change the answer.
        /// </summary>
        /// <param name="measure">Whether the selector serves the measurement queue.</param>
        private sealed class TopMostSelector(bool measure)
        {
            /// <summary>The requests at the smallest depth, newest first.</summary>
            private readonly List<UIElement> _batch = [];

            /// <summary>The position in the batch of the next candidate.</summary>
            private int _index;

            /// <summary>The parent change count the batch was collected at.</summary>
            private int _parentChanges;

            /// <summary>Whether the batch can still answer.</summary>
            private bool _valid;

            /// <summary>Drops the batch after a request was added to the queue.</summary>
            internal void Invalidate() => _valid = false;

            /// <summary>Drops the batch and the references it holds once a drain has finished.</summary>
            internal void Release()
            {
                _batch.Clear();
                _valid = false;
            }

            /// <summary>Gets the highest request still queued.</summary>
            /// <param name="queue">The newest-first request list.</param>
            /// <returns>The highest ancestor still awaiting layout, or null when the queue is empty.</returns>
            internal UIElement? Select(LinkedList<UIElement> queue)
            {
                if (_valid && _parentChanges == ParentChangeCount)
                {
                    while (_index < _batch.Count)
                    {
                        var candidate = _batch[_index];
                        if (IsQueued(candidate))
                        {
                            return candidate;
                        }

                        _index++;
                    }
                }

                return Collect(queue);
            }

            /// <summary>Counts actual visual ancestry without invoking application equality callbacks.</summary>
            /// <param name="element">The pending layout element.</param>
            /// <returns>The visual tree depth.</returns>
            private static int GetDepth(UIElement element)
            {
                var depth = 0;
                for (var parent = element.ParentVisual; parent is not null; parent = parent.ParentVisual)
                {
                    depth++;
                    if (parent.IsLayoutIslandRoot)
                    {
                        break;
                    }
                }

                return depth;
            }

            /// <summary>Tells whether an element still has a request in the queue of this selector.</summary>
            /// <param name="element">The element.</param>
            /// <returns>Whether the request exists.</returns>
            private bool IsQueued(UIElement element) => measure ? element._measureRequest is not null : element._arrangeRequest is not null;

            /// <summary>Scans the queue once and keeps the requests of the smallest depth.</summary>
            /// <param name="queue">The newest-first request list.</param>
            /// <returns>The first of them, or null when the queue is empty.</returns>
            private UIElement? Collect(LinkedList<UIElement> queue)
            {
                _batch.Clear();
                _index = 0;
                var minimumDepth = int.MaxValue;
                for (var node = queue.First; node is not null; node = node.Next)
                {
                    var depth = GetDepth(node.Value);
                    if (depth < minimumDepth)
                    {
                        minimumDepth = depth;
                        _batch.Clear();
                    }

                    if (depth == minimumDepth)
                    {
                        _batch.Add(node.Value);
                    }
                }

                _parentChanges = ParentChangeCount;
                _valid = true;
                return _batch.Count == 0 ? null : _batch[0];
            }
        }
    }
}
