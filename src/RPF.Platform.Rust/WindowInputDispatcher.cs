// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Rust;

/// <summary>Routes platform keyboard and pointer input to a single visual tree.</summary>
/// <param name="root">The window visual root.</param>
internal sealed class WindowInputDispatcher(UIElement root)
{
    /// <summary>The committed-text packet kind.</summary>
    private const uint TextKind = 3;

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
    ];

    /// <summary>Stores the visual receiving the current pointer gesture.</summary>
    private UIElement? _pointerTarget;

    /// <summary>Routes a native keyboard packet after validating its contract.</summary>
    /// <param name="input">The native packet.</param>
    internal void Dispatch(NativeInputEvent input)
    {
        root.VerifyAccess();
        if (input.Version != 1 || (input.Modifiers & ~ModifierMask) != 0 || input.Repeat > 1)
        {
            throw new InvalidOperationException("The native keyboard packet is incompatible.");
        }

        if (input.Kind == TextKind)
        {
            DispatchText(input.Scalar, input.Modifiers);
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
        var hit = VisualHitTester.HitTest(root, position);
        while (hit is not null && hit is not UIElement)
        {
            hit = hit.VisualParent;
        }

        if (hit is not UIElement target || !IsEnabled(target))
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

    /// <summary>Cancels capture and clears keyboard focus when native activation ends.</summary>
    internal void Deactivate()
    {
        var target = _pointerTarget;
        _pointerTarget = null;
        target?.DispatchPointerCanceled();
        if (FocusedTarget() is null)
        {
            return;
        }

        _ = Keyboard.Focus(null);
    }

    /// <summary>Routes a left-button press to the deepest enabled visual.</summary>
    /// <param name="position">The root-local position.</param>
    internal void PointerPressed(Point position)
    {
        var hit = VisualHitTester.HitTest(root, position);
        for (var ancestor = hit?.VisualParent; ancestor is not null; ancestor = ancestor.VisualParent)
        {
            if (ancestor is RichTextBox richEditor)
            {
                hit = richEditor;
                break;
            }
        }

        for (var current = hit; current is not null; current = current.VisualParent)
        {
            if (current is UIElement target && (target.Focusable || target is ButtonBase or Thumb) && IsEnabled(target))
            {
                target.DispatchPointerPressed(LocalPosition(target, position));
                _pointerTarget = target;
                return;
            }
        }
    }

    /// <summary>Routes a captured gesture even when the pointer leaves the target bounds.</summary>
    /// <param name="position">The root-local pointer position.</param>
    internal void PointerMoved(Point position)
    {
        if (_pointerTarget is not { } target || !IsEnabled(target))
        {
            return;
        }

        target.DispatchPointerMoved(LocalPosition(target, position));
    }

    /// <summary>Releases the visual captured by the current pointer gesture.</summary>
    /// <param name="position">The root-local pointer position.</param>
    internal void PointerReleased(Point position)
    {
        var target = _pointerTarget;
        _pointerTarget = null;
        target?.DispatchPointerReleased(LocalPosition(target, position));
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
    private static bool IsEnabled(UIElement target)
    {
        for (Visual? current = target; current is not null; current = current.VisualParent)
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
        for (Visual? current = target; current?.VisualParent is not null; current = current.VisualParent)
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

    /// <summary>Distinguishes text-suppressing shortcuts from AltGr text entry.</summary>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>Whether a shortcut should suppress committed text.</returns>
    private static bool IsTextShortcut(ModifierKeys modifiers) => (modifiers & ModifierKeys.Windows) != 0 ||
        ((modifiers & ModifierKeys.Control) != 0 && (modifiers & ModifierKeys.Alt) == 0);

    /// <summary>Returns the enabled keyboard target within this window.</summary>
    /// <returns>The focused target or null.</returns>
    private UIElement? FocusedTarget()
    {
        var focused = Keyboard.FocusedElement;
        if (focused is null || !IsEnabled(focused))
        {
            return null;
        }

        for (Visual? current = focused; current is not null; current = current.VisualParent)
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
    private void DispatchText(uint scalar, uint modifiers)
    {
        if (scalar > 0x10FFFF || !Rune.IsValid((int)scalar))
        {
            throw new InvalidOperationException("The native text scalar is invalid.");
        }

        if (scalar < FirstPrintableScalar || scalar == DeleteScalar || IsTextShortcut((ModifierKeys)modifiers))
        {
            return;
        }

        FocusedTarget()?.RaiseEvent(new TextCompositionEventArgs(new Rune((int)scalar).ToString()) { RoutedEvent = UIElement.TextInputEvent });
    }

    /// <summary>Moves focus through enabled visual descendants with wrapping.</summary>
    /// <param name="backward">Whether traversal moves backward.</param>
    private void MoveFocus(bool backward)
    {
        var targets = new List<UIElement>();
        CollectFocusTargets(root, targets);
        if (targets.Count == 0)
        {
            return;
        }

        var index = targets.IndexOf(Keyboard.FocusedElement!);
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

        var args = new KeyEventArgs(key, (ModifierKeys)input.Modifiers, input.Repeat != 0)
        {
            RoutedEvent = input.Kind == 1 ? UIElement.KeyDownEvent : UIElement.KeyUpEvent,
        };
        target?.RaiseEvent(args);
        if (input.Kind != 1 || key != Key.Tab || args.Handled)
        {
            return;
        }

        MoveFocus((input.Modifiers & ShiftModifier) != 0);
    }
}
