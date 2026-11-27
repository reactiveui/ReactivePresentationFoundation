// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Controls;
using System.Windows.Threading;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Routes platform keyboard and pointer input to a single visual tree.</summary>
/// <param name="root">The window visual root.</param>
internal sealed partial class WindowInputDispatcher(UIElement root)
{
    /// <summary>The committed-text packet kind.</summary>
    private const uint TextKind = 3;

    /// <summary>The packet kind of the accent of a dead key.</summary>
    private const uint DeadTextKind = 4;

    /// <summary>The released-key packet kind.</summary>
    private const uint ReleasedKind = 2;

    /// <summary>The ABI modifier mask.</summary>
    private const uint ModifierMask = 15;

    /// <summary>The ABI shift modifier bit.</summary>
    private const uint ShiftModifier = 4;

    /// <summary>The first printable Unicode scalar.</summary>
    private const uint FirstPrintableScalar = 32;

    /// <summary>The Unicode delete control scalar.</summary>
    private const uint DeleteScalar = 127;

    /// <summary>Maps the explicitly assigned ABI codes to managed key identities.</summary>
    private static readonly Key[] KeyCodes =
    [
        Key.None,
        Key.Back,
        Key.Tab,
        Key.Return,
        Key.Escape,
        Key.Space,
        Key.Delete,
        Key.Left,
        Key.Right,
        Key.Up,
        Key.Down,
        Key.Home,
        Key.End,
        Key.A,
        Key.B,
        Key.C,
        Key.D,
        Key.E,
        Key.F,
        Key.G,
        Key.H,
        Key.I,
        Key.J,
        Key.K,
        Key.L,
        Key.M,
        Key.N,
        Key.O,
        Key.P,
        Key.Q,
        Key.R,
        Key.S,
        Key.T,
        Key.U,
        Key.V,
        Key.W,
        Key.X,
        Key.Y,
        Key.Z,
        Key.D0,
        Key.D1,
        Key.D2,
        Key.D3,
        Key.D4,
        Key.D5,
        Key.D6,
        Key.D7,
        Key.D8,
        Key.D9,
        Key.LeftShift,
        Key.RightShift,
        Key.LeftCtrl,
        Key.RightCtrl,
        Key.LeftAlt,
        Key.RightAlt,
        Key.LWin,
        Key.RWin,
        Key.NumPad0,
        Key.NumPad1,
        Key.NumPad2,
        Key.NumPad3,
        Key.NumPad4,
        Key.NumPad5,
        Key.NumPad6,
        Key.NumPad7,
        Key.NumPad8,
        Key.NumPad9,
        Key.Add,
        Key.Decimal,
    ];

    /// <summary>Stores the visual receiving the current pointer gesture.</summary>
    private UIElement? _pointerTarget;

    /// <summary>Remembers the gesture's original visual ancestry to recognize a detached containing subtree.</summary>
    private List<Visual>? _pointerAncestry;

    /// <summary>Identifies the native button gesture that acquired the implicit target, independently of explicit mouse capture.</summary>
    private ulong _pointerNativeGestureGeneration;

    /// <summary>Distinguishes captures even when a later gesture uses the same element.</summary>
    private ulong _captureGeneration;

    /// <summary>Coalesces hit-test visibility changes for the current capture.</summary>
    private DispatcherOperation? _captureReevaluationOperation;

    /// <summary>Stores the enabled element currently below an uncaptured pointer.</summary>
    private UIElement? _hoverTarget;

    /// <summary>Invalidates outer input calls when handlers dispatch another pointer operation.</summary>
    private long _pointerEpoch;

    /// <summary>Routes a native keyboard packet after validating its contract.</summary>
    /// <param name="input">The native packet.</param>
    internal void Dispatch(NativeInputEvent input)
    {
        root.VerifyAccess();
        if (input.Version != 1 || (input.Modifiers & ~ModifierMask) != 0 || input.Repeat > 1)
        {
            throw new InvalidOperationException("The native keyboard packet is incompatible.");
        }

        if (input.Kind is TextKind or DeadTextKind)
        {
            DispatchText(input.Scalar, input.Modifiers, input.Kind == DeadTextKind);
            return;
        }

        if (input.Kind is not (1 or ReleasedKind))
        {
            throw new InvalidOperationException("The native keyboard event kind is invalid.");
        }

        DispatchKey(input);
    }

    /// <summary>Routes validated wheel input to the enabled pointer target.</summary>
    /// <param name="input">The independent wheel packet.</param>
    internal void DispatchWheel(NativeWheelEvent input)
    {
        root.VerifyAccess();
        ValidateWheelPacket(input);

        var position = new Point(input.X, input.Y);
        if ((FindWheelTarget(position) ?? FindCaptureTarget()) is not { } target)
        {
            return;
        }

        if (input.Vertical != 0)
        {
            target.DispatchMouseWheel(position, input.Vertical, (input.Modifiers & ShiftModifier) != 0, (ModifierKeys)input.Modifiers);
        }

        if (input.Horizontal == 0)
        {
            return;
        }

        target.DispatchMouseWheel(position, input.Horizontal, true, (ModifierKeys)input.Modifiers);
    }

    /// <summary>Cancels gestures and clears focus when native activation ends.</summary>
    internal void Deactivate()
    {
        TextInputReports.CompleteDeadKeyComposition();
        CancelNativeInput(true);
    }

    /// <summary>Routes a press to an enabled interactive element.</summary>
    /// <param name="position">The root-local position.</param>
    internal void PointerPressed(Point position)
        => PointerPressed(position, 0UL);

    /// <summary>Routes a native press with its independent button-gesture ownership.</summary>
    /// <param name="position">The root-local position.</param>
    /// <param name="nativeGestureGeneration">The native gesture identity, or zero for managed input.</param>
    internal void PointerPressed(Point position, ulong nativeGestureGeneration)
    {
        root.VerifyAccess();
        ValidatePosition(position);
        var epoch = ++_pointerEpoch;
        CancelPointer();
        if (epoch != _pointerEpoch)
        {
            return;
        }

        var target = HoverAndFindPressTarget(position);
        if (epoch != _pointerEpoch || (target is not null && !CanReceivePointer(target)))
        {
            return;
        }

        _pointerTarget = target;
        _pointerNativeGestureGeneration = nativeGestureGeneration;
        _pointerAncestry = GetVisualAncestry(target, root);
        try
        {
            if (target is null)
            {
                return;
            }

            _captureGeneration = unchecked(_captureGeneration + 1);
            target.IsHitTestVisibleChanged += OnCapturedHitTestVisibilityChanged;
            if (!target.IsHitTestVisible)
            {
                ScheduleCaptureReevaluation(target);
            }

            FocusPressTarget(target);
            if (epoch != _pointerEpoch)
            {
                return;
            }

            if (!CanReceivePointer(target))
            {
                CancelPointer();
                return;
            }

            target.DispatchPointerPressed(LocalPosition(target, position));
            CancelIneligibleCapture(target, epoch);
        }
        catch
        {
            if (epoch == _pointerEpoch)
            {
                CancelPointer();
            }

            throw;
        }
    }

    /// <summary>Routes motion to captured gestures or reports uncaptured hover.</summary>
    /// <param name="position">The root-local pointer position.</param>
    internal void PointerMoved(Point position)
    {
        root.VerifyAccess();
        ValidatePosition(position);
        var epoch = ++_pointerEpoch;
        if (_pointerTarget is { } target)
        {
            if (!CanReceivePointer(target))
            {
                CancelPointer();
            }
            else
            {
                target.DispatchPointerMoved(LocalPosition(target, position));
                return;
            }
        }

        if (epoch != _pointerEpoch)
        {
            return;
        }

        var hovered = FindPointerTarget(position);
        UpdateHover(hovered, position);
        var mover = hovered ?? FindCaptureTarget();
        if (epoch != _pointerEpoch || mover is null || !CanReceivePointer(mover))
        {
            return;
        }

        mover.DispatchPointerMoved(LocalPosition(mover, position));
    }

    /// <summary>Cancels native capture loss without producing a release click.</summary>
    internal void PointerCanceled() => CancelNativeInput(false);

    /// <summary>Retires only the implicit and explicit ownership represented by a queued native loss.</summary>
    /// <param name="nativeGestureGeneration">The button gesture that lost native capture.</param>
    /// <param name="releaseMouseCapture">Whether this loss still belongs to the explicit native capture request.</param>
    internal void PointerCanceled(ulong nativeGestureGeneration, bool releaseMouseCapture) =>
        CancelNativeInput(false, nativeGestureGeneration, releaseMouseCapture);

    /// <summary>Ends hover when the native pointer leaves while preserving a captured gesture.</summary>
    internal void PointerExited()
    {
        root.VerifyAccess();
        _pointerEpoch++;
        UpdateHover(null, new());
    }

    /// <summary>Releases a valid gesture or cancels one disconnected from this window.</summary>
    /// <param name="position">The root-local pointer position.</param>
    internal void PointerReleased(Point position)
    {
        root.VerifyAccess();
        ValidatePosition(position);
        var epoch = ++_pointerEpoch;
        var target = ReleasePointerTarget();
        if (target is not null)
        {
            if (CanReceivePointer(target))
            {
                target.DispatchPointerReleased(LocalPosition(target, position));
            }
            else
            {
                target.DispatchPointerCanceled();
            }
        }

        if (epoch != _pointerEpoch)
        {
            return;
        }

        UpdateHover(FindPointerTarget(position), position);
    }

    /// <summary>Rejects invalid native coordinates before dispatch.</summary>
    /// <param name="position">The root-local point.</param>
    private static void ValidatePosition(Point position)
    {
        if (double.IsFinite(position.X) && double.IsFinite(position.Y))
        {
            return;
        }

        throw new InvalidOperationException("The native pointer position must be finite.");
    }

    /// <summary>Preserves menu and button activation through their displayed header or content hosts.</summary>
    /// <param name="target">The deepest focusable target.</param>
    /// <returns>The target or its containing button.</returns>
    private static UIElement InteractionOwner(UIElement target)
    {
        for (var ancestor = VisualTreeHelper.GetParent(target) as Visual; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor) as Visual)
        {
            if (ancestor is MenuItem menuItem)
            {
                return menuItem;
            }
        }

        if (target is not ContentControl or ButtonBase)
        {
            return target;
        }

        for (var ancestor = VisualTreeHelper.GetParent(target) as Visual; ancestor is not null; ancestor = VisualTreeHelper.GetParent(ancestor) as Visual)
        {
            if (ancestor is ButtonBase button)
            {
                return button;
            }
        }

        return target;
    }

    /// <summary>Rejects incompatible wheel packet fields before hit testing.</summary>
    /// <param name="input">The wheel packet.</param>
    private static void ValidateWheelPacket(NativeWheelEvent input)
    {
        if (input.Version == 1 && (input.Modifiers & ~ModifierMask) == 0 && float.IsFinite(input.X) && float.IsFinite(input.Y))
        {
            return;
        }

        throw new InvalidOperationException("The native wheel packet is incompatible.");
    }

    /// <summary>Converts the ABI key code without relying on runtime enum ordinals.</summary>
    /// <param name="code">The stable key code.</param>
    /// <returns>The managed key identity.</returns>
    private static Key DecodeKey(uint code) => code < KeyCodes.Length ? KeyCodes[code] : throw new InvalidOperationException("The native physical-key code is invalid.");

    /// <summary>Checks enabled state through all visual ancestors.</summary>
    /// <param name="target">The target element.</param>
    /// <returns>Whether the full ancestor chain allows interaction.</returns>
    private static bool IsEnabled(Visual target)
    {
        for (Visual? current = target; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Converts a root-relative point into target-relative coordinates.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="position">The root-relative point.</param>
    /// <returns>The target-relative point.</returns>
    private static Point LocalPosition(UIElement target, Point position)
    {
        for (Visual? current = target; current is not null && VisualTreeHelper.GetParent(current) is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            position = new(position.X - current.Bounds.X, position.Y - current.Bounds.Y);
        }

        return position;
    }

    /// <summary>Collects enabled focus targets in visual order.</summary>
    /// <param name="element">The visual subtree.</param>
    /// <param name="targets">The collected targets.</param>
    private static void CollectFocusTargets(Visual element, List<UIElement> targets)
    {
        if (element is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
        {
            return;
        }

        if (element is UIElement { Focusable: true } target)
        {
            targets.Add(target);
        }

        foreach (var child in element.VisualChildren)
        {
            CollectFocusTargets(child, targets);
        }
    }

    /// <summary>
    /// Reports whether a character typed with these modifiers is system text: Alt without Control, which is not AltGr, as WPF reports it.
    /// macOS has no access keys and uses Option, which arrives as Alt, to type characters, so text typed there is always text.
    /// </summary>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>Whether the character is system text.</returns>
    private static bool IsSystemText(ModifierKeys modifiers) => !OperatingSystem.IsMacOS() &&
        (modifiers & ModifierKeys.Alt) != 0 && (modifiers & ModifierKeys.Control) == 0;

    /// <summary>Distinguishes text-suppressing shortcuts from AltGr text entry.</summary>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>Whether a shortcut should suppress committed text.</returns>
    private static bool IsTextShortcut(ModifierKeys modifiers) => (modifiers & ModifierKeys.Windows) != 0 ||
        ((modifiers & ModifierKeys.Control) != 0 && (modifiers & ModifierKeys.Alt) == 0);

    /// <summary>
    /// Stages keyboard input for its target through the input manager of this thread, as WPF does, so the monitors of the input pipeline see
    /// it before and after it is routed.
    /// </summary>
    /// <param name="target">The element the input goes to, or null when there is none.</param>
    /// <param name="args">The input.</param>
    private static void Stage(IInputElement? target, InputEventArgs args)
    {
        if (target is not (UIElement or UIElement3D or ContentElement))
        {
            target?.RaiseEvent(args);
            return;
        }

        args.Source = target;
        _ = InputManager.Current.ProcessInput(args);
    }

    /// <summary>Runs one independent cleanup action while preserving its failure for propagation.</summary>
    /// <param name="cleanup">The cleanup action.</param>
    /// <param name="failure">The collected callback failure.</param>
    private static void RunCancellationCleanup(Action cleanup, ref System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure)
    {
        try
        {
            cleanup();
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure is null ? exception : new AggregateException(failure.SourceException, exception));
        }
    }

    /// <summary>Recognizes capture in a detached gesture subtree without taking capture from a reparented window.</summary>
    /// <param name="captured">The explicit capture owner.</param>
    /// <param name="ancestry">The visual ancestry when this window's gesture began.</param>
    /// <returns>Whether the old gesture subtree is now detached and still owns capture.</returns>
    private static bool IsDetachedCapture(IInputElement captured, List<Visual>? ancestry)
    {
        var current = InputTargetTraversal.GetContainingVisual(captured);
        if (ancestry is null || current is null)
        {
            return false;
        }

        while (VisualTreeHelper.GetParent(current) is Visual parent)
        {
            current = parent;
        }

        return ancestry.Contains(current);
    }

    /// <summary>Records the visual roots that could result from detaching part of an active gesture's tree.</summary>
    /// <param name="target">The initial gesture target.</param>
    /// <param name="gestureRoot">The visual root owned by the dispatcher.</param>
    /// <returns>The ancestry, or null without a target.</returns>
    private static List<Visual>? GetVisualAncestry(UIElement? target, UIElement gestureRoot)
    {
        if (target is null)
        {
            return null;
        }

        List<Visual> ancestry = [];
        for (Visual? current = target; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            ancestry.Add(current);
            if (ReferenceEquals(current, gestureRoot))
            {
                break;
            }
        }

        return ancestry;
    }

    /// <summary>Completes independent native cancellation cleanup even when application callbacks fail.</summary>
    /// <param name="deactivate">Whether unchanged window focus must also be cleared.</param>
    /// <param name="nativeGestureGeneration">The queued native gesture identity, or null for unconditional cancellation.</param>
    /// <param name="releaseMouseCapture">Whether this event still owns explicit native capture.</param>
    private void CancelNativeInput(bool deactivate, ulong? nativeGestureGeneration = null, bool releaseMouseCapture = true)
    {
        root.VerifyAccess();
        if (nativeGestureGeneration.HasValue && !ShouldProcessNativeCancellation(nativeGestureGeneration.Value, releaseMouseCapture))
        {
            return;
        }

        var originalFocus = Keyboard.FocusedElement;
        var epoch = ++_pointerEpoch;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RunCancellationCleanup(() => CancelNativePointer(deactivate, nativeGestureGeneration, releaseMouseCapture), ref failure);
        RunCancellationCleanup(
            () =>
            {
                if (epoch != _pointerEpoch || (nativeGestureGeneration.HasValue && _pointerTarget is not null))
                {
                    return;
                }

                UpdateHover(null, new());
            },
            ref failure);
        RunCancellationCleanup(
            () =>
            {
                if (!deactivate || _pointerTarget is not null || Keyboard.FocusedElement is not { } focused || !ReferenceEquals(focused, originalFocus) || !BelongsToRoot(focused))
                {
                    return;
                }

                _ = Keyboard.Focus(null);
            },
            ref failure);

        failure?.Throw();
    }

    /// <summary>Retires native gesture capture and the explicit mouse capture owned by this window.</summary>
    /// <param name="deactivate">Whether this source is deactivating.</param>
    /// <param name="nativeGestureGeneration">The queued gesture identity, or null for unconditional cancellation.</param>
    /// <param name="releaseMouseCapture">Whether explicit native capture can be retired.</param>
    private void CancelNativePointer(bool deactivate, ulong? nativeGestureGeneration, bool releaseMouseCapture)
    {
        var retireGesture = !nativeGestureGeneration.HasValue || OwnsNativeGesture(nativeGestureGeneration.Value);
        var ancestry = retireGesture ? _pointerAncestry : null;
        var target = retireGesture ? ReleasePointerTarget() : null;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        try
        {
            if (releaseMouseCapture)
            {
                ReleaseWindowMouseCapture(deactivate, ancestry);
            }
        }
        catch (Exception exception)
        {
            failure = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
        }

        try
        {
            // A replacement gesture on this element owns its current state. Other
            // reentrant input and callback failures must still retire the old state.
            if (target is not null && !ReferenceEquals(target, _pointerTarget))
            {
                target.DispatchPointerCanceled();
            }
        }
        catch (Exception exception) when (failure is not null)
        {
            throw new AggregateException(failure.SourceException, exception);
        }

        failure?.Throw();
    }

    /// <summary>Ends implicit capture before callbacks can start another gesture.</summary>
    private void CancelPointer()
    {
        var target = ReleasePointerTarget();
        target?.DispatchPointerCanceled();
    }

    /// <summary>Retires capture and its visibility subscription before invoking gesture callbacks.</summary>
    /// <returns>The formerly captured target, if any.</returns>
    private UIElement? ReleasePointerTarget()
    {
        var target = _pointerTarget;
        if (target is null)
        {
            return null;
        }

        _pointerTarget = null;
        _pointerNativeGestureGeneration = 0;
        _pointerAncestry = null;
        target.IsHitTestVisibleChanged -= OnCapturedHitTestVisibilityChanged;
        _captureGeneration = unchecked(_captureGeneration + 1);
        return target;
    }

    /// <summary>Queues a current-capture check when its effective hit-test visibility changes.</summary>
    /// <param name="sender">The captured element.</param>
    /// <param name="args">The committed property change.</param>
    private void OnCapturedHitTestVisibilityChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not UIElement target || !ReferenceEquals(target, _pointerTarget))
        {
            return;
        }

        ScheduleCaptureReevaluation(target);
    }

    /// <summary>Coalesces hit-test visibility changes until input-priority dispatch.</summary>
    /// <param name="target">The current capture.</param>
    private void ScheduleCaptureReevaluation(UIElement target)
    {
        if (_captureReevaluationOperation?.Status == DispatcherOperationStatus.Pending)
        {
            return;
        }

        _captureReevaluationOperation = target.Dispatcher.BeginInvoke(ReevaluateCapture, DispatcherPriority.Input);
    }

    /// <summary>Rechecks the current capture after queued visibility changes settle.</summary>
    private void ReevaluateCapture()
    {
        _captureReevaluationOperation = null;
        var target = _pointerTarget;
        if (target is null)
        {
            return;
        }

        var generation = _captureGeneration;
        if (target.IsHitTestVisible && CanReceivePointer(target))
        {
            return;
        }

        if (generation != _captureGeneration || !ReferenceEquals(target, _pointerTarget))
        {
            return;
        }

        _pointerEpoch++;
        CancelPointer();
    }

    /// <summary>Cancels a gesture invalidated by its press callback without disturbing a new gesture.</summary>
    /// <param name="target">The original pressed element.</param>
    /// <param name="epoch">The original pointer operation.</param>
    private void CancelIneligibleCapture(UIElement target, long epoch)
    {
        if (epoch != _pointerEpoch || CanReceivePointer(target))
        {
            return;
        }

        CancelPointer();
    }

    /// <summary>Publishes hover transitions without changing keyboard focus.</summary>
    /// <param name="target">The newly hovered element.</param>
    /// <param name="position">The current root-local point.</param>
    private void UpdateHover(UIElement? target, Point position)
    {
        if (ReferenceEquals(target, _hoverTarget))
        {
            return;
        }

        var previous = _hoverTarget;
        _hoverTarget = null;
        var epoch = _pointerEpoch;
        System.Runtime.ExceptionServices.ExceptionDispatchInfo? failure = null;
        RunCancellationCleanup(() => previous?.DispatchPointerExited(LocalPosition(previous, position)), ref failure);
        if (epoch != _pointerEpoch)
        {
            failure?.Throw();
            return;
        }

        if (target is null)
        {
            RunCancellationCleanup(() => WindowPointerRouter.PointerLeft(root), ref failure);
            failure?.Throw();
            return;
        }

        if (!CanReceivePointer(target))
        {
            failure?.Throw();
            return;
        }

        _hoverTarget = target;
        RunCancellationCleanup(() => target.DispatchPointerEntered(LocalPosition(target, position)), ref failure);
        failure?.Throw();
    }

    /// <summary>Finds the element a wheel turn goes to: the deepest enabled element under the pointer, as WPF's input hit test finds it.</summary>
    /// <param name="position">The root-local point.</param>
    /// <returns>The enabled element, if the pointer is over one.</returns>
    private UIElement? FindWheelTarget(Point position)
    {
        var hit = root.InputHitTest(position) as DependencyObject;
        while (hit is ContentElement content)
        {
            hit = LogicalTreeHelper.GetParent(content);
        }

        for (var current = hit; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (current is UIElement element)
            {
                return IsEnabled(element) ? element : null;
            }
        }

        return null;
    }

    /// <summary>Checks that a captured element still belongs to this enabled window.</summary>
    /// <param name="target">The captured element.</param>
    /// <returns>Whether it can complete its gesture.</returns>
    private bool CanReceivePointer(UIElement target)
    {
        if (!IsEnabled(target))
        {
            return false;
        }

        return BelongsToRoot(target);
    }

    /// <summary>Checks window membership independently of current input eligibility.</summary>
    /// <param name="target">The candidate element.</param>
    /// <returns>Whether the element belongs to this visual root.</returns>
    private bool BelongsToRoot(IInputElement target)
    {
        for (var current = InputTargetTraversal.GetContainingVisual(target); current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Finds the enabled interaction owner underneath displayed content.</summary>
    /// <param name="position">The root-local point.</param>
    /// <returns>The interaction owner, if present.</returns>
    private UIElement? FindPointerTarget(Point position)
    {
        var hit = VisualHitTester.HitTest(root, position);
        for (var current = hit; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (current is RichTextBox richEditor)
            {
                return IsEnabled(richEditor) ? richEditor : null;
            }
        }

        for (var current = hit; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (current is UIElement target && (target.Focusable || target is ButtonBase or System.Windows.Controls.Primitives.Thumb) && IsEnabled(target))
            {
                return InteractionOwner(target);
            }
        }

        return FindContentHost(hit, position);
    }

    /// <summary>Finds the text host under the pointer when it shows content that the pointer is over, such as a link in text with no interactive element around it.</summary>
    /// <param name="hit">The deepest visual under the pointer, or null.</param>
    /// <param name="position">The root-local point.</param>
    /// <returns>The enabled text host, or null when the pointer is not over content.</returns>
    private UIElement? FindContentHost(Visual? hit, Point position)
    {
        if (root.InputHitTest(position) is not ContentElement)
        {
            return null;
        }

        for (var current = hit; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (current is UIElement and IContentHost host)
            {
                return IsEnabled((Visual)host) ? (UIElement)host : null;
            }
        }

        return null;
    }

    /// <summary>Returns the enabled keyboard target within this window.</summary>
    /// <returns>The focused target or null.</returns>
    private IInputElement? FocusedTarget()
    {
        var focused = Keyboard.FocusedElement;
        var visual = InputTargetTraversal.GetContainingVisual(focused, requireEnabled: true);
        if (visual is null || !IsEnabled(visual))
        {
            return null;
        }

        for (var current = visual; current is not null; current = VisualTreeHelper.GetParent(current) as Visual)
        {
            if (ReferenceEquals(current, root))
            {
                return focused;
            }
        }

        return null;
    }

    /// <summary>Routes valid committed Unicode scalars independently of physical keys.</summary>
    /// <param name="scalar">The committed scalar.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <param name="dead">Whether the scalar is the accent of a dead key, which the character typed next completes.</param>
    private void DispatchText(uint scalar, uint modifiers, bool dead)
    {
        if (scalar > 0x10FFFF || !Rune.IsValid((int)scalar))
        {
            throw new InvalidOperationException("The native text scalar is invalid.");
        }

        var target = FocusedTarget();
        var text = new Rune((int)scalar).ToString();
        var isSystem = IsSystemText((ModifierKeys)modifiers);
        var filtered = scalar < FirstPrintableScalar || scalar == DeleteScalar || IsTextShortcut((ModifierKeys)modifiers);
        if (dead && filtered)
        {
            return;
        }

        // The text composition manager follows the Alt-numpad entry and the dead key compositions, which complete with this character.
        if (TextInputReports.ProcessText(target, text, isSystem, filtered, dead) || filtered)
        {
            return;
        }

        // The text composition manager of the input pipeline stages the bubbling text input event behind an unhandled preview event.
        var composition = isSystem
            ? new SystemTextComposition(InputManager.Current, target!, text)
            : new TextComposition(InputManager.Current, target, text, TextCompositionAutoComplete.Off);
        Stage(target, new TextCompositionEventArgs(Keyboard.PrimaryDevice, composition) { RoutedEvent = UIElement.PreviewTextInputEvent });
    }

    /// <summary>Moves focus through enabled visual descendants when no framework navigation service accepts the request.</summary>
    /// <param name="backward">Whether traversal moves backward.</param>
    private void MoveFocusFallback(bool backward)
    {
        var targets = new List<UIElement>();
        CollectFocusTargets(root, targets);
        if (targets.Count == 0)
        {
            return;
        }

        var index = Keyboard.FocusedElement is UIElement focused ? targets.IndexOf(focused) : -1;
        var previousIndex = index <= 0 ? targets.Count - 1 : index - 1;
        index = backward ? previousIndex : (index + 1) % targets.Count;
        _ = targets[index].Focus();
    }

    /// <summary>Routes a physical key and performs unhandled Tab navigation.</summary>
    /// <param name="input">The physical-key packet.</param>
    private void DispatchKey(NativeInputEvent input)
    {
        var key = DecodeKey(input.Key);
        var target = FocusedTarget();
        if (target is null && key != Key.Tab)
        {
            return;
        }

        var preview = new KeyEventArgs(key, (ModifierKeys)input.Modifiers, input.Repeat != 0)
        {
            RoutedEvent = input.Kind == 1 ? UIElement.PreviewKeyDownEvent : UIElement.PreviewKeyUpEvent,
        };
        Stage(target, preview);
        var args = new KeyEventArgs(key, (ModifierKeys)input.Modifiers, input.Repeat != 0)
        {
            RoutedEvent = input.Kind == 1 ? UIElement.KeyDownEvent : UIElement.KeyUpEvent,
            Handled = preview.Handled,
        };
        Stage(target, args);

        // A framework element that received the key was navigated by the key driver of the keyboard navigation in the post-process stage of the input manager.
        if (input.Kind != 1 || key != Key.Tab || args.Handled || target is FrameworkElement or FrameworkContentElement)
        {
            return;
        }

        NavigateTab(target, (input.Modifiers & ShiftModifier) != 0);
    }

    /// <summary>Uses framework navigation for Tab and preserves legacy base-element traversal as a fallback.</summary>
    /// <param name="target">The current input target, or null.</param>
    /// <param name="backward">Whether Shift requests reverse traversal.</param>
    private void NavigateTab(IInputElement? target, bool backward)
    {
        var entryDirection = backward ? FocusNavigationDirection.Last : FocusNavigationDirection.First;
        var relativeDirection = backward ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next;
        var direction = target is null ? entryDirection : relativeDirection;
        var request = new TraversalRequest(direction);
        var frameworkNavigation = target is FrameworkElement or FrameworkContentElement || (target is null && root is FrameworkElement);
        var moved = target switch
        {
            UIElement element => element.MoveFocus(request),
            ContentElement content => content.MoveFocus(request),
            _ when root is FrameworkElement element => element.MoveFocus(request),
            _ => false,
        };
        if (moved || frameworkNavigation)
        {
            return;
        }

        MoveFocusFallback(backward);
    }
}
