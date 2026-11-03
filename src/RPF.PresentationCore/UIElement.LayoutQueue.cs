// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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

    /// <summary>Gets the slot assigned to this element by the last arrange.</summary>
    internal Rect LayoutSlot => _previousFinalRect;

    /// <summary>Completes pending measurement and arrangement throughout this dispatcher.</summary>
    public void UpdateLayout()
    {
        VerifyAccess();
        GetLayoutState().Update();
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

    /// <summary>Finds the nearest actual layout parent through non-layout visual bridges.</summary>
    /// <returns>The nearest visual ancestor that participates in layout.</returns>
    private UIElement? GetLayoutParent()
    {
        for (var visual = VisualParent; visual is not null; visual = visual.VisualParent)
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

    /// <summary>Holds dispatcher-affine queues and prevents nested layout flushing.</summary>
    /// <param name="dispatcher">The owner-thread dispatcher shared by the pending elements.</param>
    private sealed class LayoutState(Threading.Dispatcher dispatcher)
    {
        /// <summary>Bounds one synchronous drain before yielding to other dispatcher work.</summary>
        private const int IterationLimit = 153;

        /// <summary>Measurement requests, with newest requests at the head like native layout.</summary>
        private readonly LinkedList<UIElement> _measures = new();

        /// <summary>Arrangement requests, with newest requests at the head like native layout.</summary>
        private readonly LinkedList<UIElement> _arranges = new();

        /// <summary>The posted render-priority layout drain.</summary>
        private Threading.DispatcherOperation? _scheduled;

        /// <summary>The last queue-owned failing element whose subtree must recover on the next drain.</summary>
        private UIElement? _recoveryElement;

        /// <summary>Preserves an existing render request, then yields subsequent failures to application idle.</summary>
        private Threading.DispatcherPriority _recoveryPriority = Threading.DispatcherPriority.ApplicationIdle;

        /// <summary>The number of active explicit layout callbacks.</summary>
        private int _depth;

        /// <summary>Whether a drain already owns the queues.</summary>
        private bool _updating;

        /// <summary>Allows input and shutdown to run when callbacks keep requesting more layout.</summary>
        private bool _yielding;

        /// <summary>Gets the last queue-owned failing element, or null.</summary>
        internal UIElement? RecoveryElement => _recoveryElement;

        /// <summary>Enters one accepted explicit layout pass.</summary>
        internal void Enter() => _depth++;

        /// <summary>Releases a pass before posting any remaining work.</summary>
        internal void Exit()
        {
            _depth--;
            Schedule();
        }

        /// <summary>Queues one previously measured element.</summary>
        /// <param name="element">The locally invalidated element.</param>
        internal void QueueMeasure(UIElement element)
        {
            if (element.IsLayoutSuspended)
            {
                return;
            }

            element._measureRequest ??= _measures.AddFirst(element);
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

            element._arrangeRequest ??= _arranges.AddFirst(element);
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

        /// <summary>Drains all local measurements before each highest-ancestor arrangement.</summary>
        internal void Update()
        {
            if (_depth != 0 || _updating || dispatcher.HasShutdownStarted)
            {
                return;
            }

            var pendingPriority = _scheduled?.Priority;
            CancelScheduled();
            _updating = true;
            _yielding = false;
            UIElement? currentElement = null;
            try
            {
                using var processing = dispatcher.DisableProcessing();
                RecoverFailedTree();
                Drain(ref currentElement);
            }
            catch
            {
                _recoveryElement = currentElement;
                _recoveryPriority = pendingPriority ?? Threading.DispatcherPriority.ApplicationIdle;
                throw;
            }
            finally
            {
                _updating = false;
                Schedule();
            }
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

        /// <summary>Chooses the first highest ancestor in native newest-first request order.</summary>
        /// <param name="queue">The newest-first native request list.</param>
        /// <returns>The highest ancestor still awaiting layout.</returns>
        private static UIElement? GetTopMost(LinkedList<UIElement> queue)
        {
            UIElement? result = null;
            var minimumDepth = int.MaxValue;
            for (var node = queue.First; node is not null; node = node.Next)
            {
                var depth = GetDepth(node.Value);
                if (depth < minimumDepth)
                {
                    minimumDepth = depth;
                    result = node.Value;
                }
            }

            return result;
        }

        /// <summary>Counts actual visual ancestry without invoking application equality callbacks.</summary>
        /// <param name="element">The pending layout element.</param>
        /// <returns>The visual tree depth.</returns>
        private static int GetDepth(UIElement element)
        {
            var depth = 0;
            for (var parent = element.VisualParent; parent is not null; parent = parent.VisualParent)
            {
                depth++;
                if (parent.IsLayoutIslandRoot)
                {
                    break;
                }
            }

            return depth;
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

        /// <summary>Processes native measure-before-arrange ordering until clean or the bounded yield point.</summary>
        /// <param name="currentElement">The current queue owner retained for exception recovery.</param>
        private void Drain(ref UIElement? currentElement)
        {
            for (var iteration = 0; iteration < IterationLimit; iteration++)
            {
                if (GetTopMost(_measures) is { } measure)
                {
                    currentElement = measure;
                    measure.Measure(measure._previousAvailableSize);
                }
                else if (GetTopMost(_arranges) is { } arrange)
                {
                    currentElement = arrange;
                    arrange.Arrange(GetArrangeRect(arrange));
                }
                else
                {
                    return;
                }
            }

            _yielding = true;
        }

        /// <summary>Posts a single layout drain without synchronously reentering active callbacks.</summary>
        private void Schedule()
        {
            if (_scheduled is not null || _updating || _depth != 0 || dispatcher.HasShutdownStarted || (_measures.Count == 0 && _arranges.Count == 0))
            {
                return;
            }

            var priority = _recoveryElement is not null ? _recoveryPriority : GetPendingPriority();
            _scheduled = dispatcher.BeginInvoke(PostedUpdate, priority);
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
            if (_measures.Count != 0 || _arranges.Count != 0)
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
    }
}
