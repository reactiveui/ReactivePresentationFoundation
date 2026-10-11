// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace System.Windows;

/// <summary>Provides input, focus and routed-event services for a three-dimensional visual.</summary>
[SuppressMessage(
    "StyleSharp",
    "SST1496",
    Justification = "Verified WPF reference metadata declares UIElement3D abstract with virtual hooks and no abstract members.")]
public abstract partial class UIElement3D : Visual3D, IInputElement
{
    /// <summary>Identifies whether this element is a drag-and-drop target.</summary>
    public static readonly DependencyProperty AllowDropProperty = UIElement.AllowDropProperty.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies the requested visibility.</summary>
    public static readonly DependencyProperty VisibilityProperty = UIElement.VisibilityProperty.AddOwner(
        typeof(UIElement3D),
        new(Visibility.Visible, static (owner, _) => ((UIElement3D)owner).UpdateIsVisible()));

    /// <summary>Identifies whether this element accepts interaction.</summary>
    public static readonly DependencyProperty IsEnabledProperty = UIElement.IsEnabledProperty.AddOwner(
        typeof(UIElement3D),
        new UIPropertyMetadata(true, static (owner, args) => ((UIElement3D)owner).OnIsEnabledChanged(args), static (owner, value) => CoerceFromParent(owner, value, true)));

    /// <summary>Identifies whether this element participates in hit testing.</summary>
    public static readonly DependencyProperty IsHitTestVisibleProperty = UIElement.IsHitTestVisibleProperty.AddOwner(
        typeof(UIElement3D),
        new UIPropertyMetadata(true, static (owner, args) => ((UIElement3D)owner).OnIsHitTestVisibleChanged(args), static (owner, value) => CoerceFromParent(owner, value, false)));

    /// <summary>Identifies the read-only effective visibility.</summary>
    public static readonly DependencyProperty IsVisibleProperty = UIElement.IsVisibleProperty.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies whether this element can take keyboard focus.</summary>
    public static readonly DependencyProperty FocusableProperty = UIElement.FocusableProperty.AddOwner(
        typeof(UIElement3D),
        new UIPropertyMetadata(false, static (owner, args) => ((UIElement3D)owner).OnFocusableChanged(args)));

    /// <summary>Identifies the read-only logical focus state.</summary>
    public static readonly DependencyProperty IsFocusedProperty = UIElement.IsFocusedProperty.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies acquired logical focus.</summary>
    public static readonly RoutedEvent GotFocusEvent = FocusManager.GotFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Identifies lost logical focus.</summary>
    public static readonly RoutedEvent LostFocusEvent = FocusManager.LostFocusEvent.AddOwner(typeof(UIElement3D));

    /// <summary>Stores the instance routed-event registrations.</summary>
    private readonly RoutedHandlerStore _handlers = new();

    /// <summary>Stores the command bindings once requested.</summary>
    private CommandBindingCollection? _commandBindings;

    /// <summary>Stores the input bindings once requested.</summary>
    private InputBindingCollection? _inputBindings;

    /// <summary>Stores the effective enabled-state observers.</summary>
    private DependencyPropertyChangedEventHandler? _isEnabledChangedHandlers;

    /// <summary>Stores the hit-test visibility observers.</summary>
    private DependencyPropertyChangedEventHandler? _isHitTestVisibleChangedHandlers;

    /// <summary>Stores the effective visibility observers.</summary>
    private DependencyPropertyChangedEventHandler? _isVisibleChangedHandlers;

    /// <summary>Stores the focusability observers.</summary>
    private DependencyPropertyChangedEventHandler? _focusableChangedHandlers;

    /// <summary>Stores the pending model update operation.</summary>
    private DispatcherOperation? _updateModelOperation;

    /// <summary>Stores the automation peer created for this element.</summary>
    private AutomationPeer? _automationPeer;

    /// <summary>Records whether the automation peer was requested.</summary>
    private bool _automationPeerCreated;

    /// <summary>Initializes a new instance of the <see cref="UIElement3D"/> class.</summary>
    protected UIElement3D()
    {
    }

    /// <summary>Occurs when this element acquires logical focus.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF routed-event delegate contract.")]
    public event RoutedEventHandler GotFocus
    {
        add => AddHandler(GotFocusEvent, value);
        remove => RemoveHandler(GotFocusEvent, value);
    }

    /// <summary>Occurs when this element loses logical focus.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF routed-event delegate contract.")]
    public event RoutedEventHandler LostFocus
    {
        add => AddHandler(LostFocusEvent, value);
        remove => RemoveHandler(LostFocusEvent, value);
    }

    /// <summary>Occurs when the effective enabled state changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
#nullable disable annotations
    public event DependencyPropertyChangedEventHandler IsEnabledChanged
    {
        add => _isEnabledChangedHandlers += value;
        remove => _isEnabledChangedHandlers -= value;
    }

    /// <summary>Occurs when the effective hit-test visibility changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsHitTestVisibleChanged
    {
        add => _isHitTestVisibleChangedHandlers += value;
        remove => _isHitTestVisibleChangedHandlers -= value;
    }

    /// <summary>Occurs when the effective visibility changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler IsVisibleChanged
    {
        add => _isVisibleChangedHandlers += value;
        remove => _isVisibleChangedHandlers -= value;
    }

    /// <summary>Occurs when the effective focusability changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler FocusableChanged
    {
        add => _focusableChangedHandlers += value;
        remove => _focusableChangedHandlers -= value;
    }
#nullable restore annotations

    /// <summary>Gets or sets whether this element is a drag-and-drop target.</summary>
    public bool AllowDrop
    {
        get => (bool)GetValue(AllowDropProperty)!;
        set => SetValue(AllowDropProperty, value);
    }

    /// <summary>Gets or sets the requested visibility.</summary>
    public Visibility Visibility
    {
        get => (Visibility)GetValue(VisibilityProperty)!;
        set => SetValue(VisibilityProperty, value);
    }

    /// <summary>Gets or sets whether this element accepts interaction.</summary>
    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty)!;
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>Gets or sets whether this element participates in hit testing.</summary>
    public bool IsHitTestVisible
    {
        get => (bool)GetValue(IsHitTestVisibleProperty)!;
        set => SetValue(IsHitTestVisibleProperty, value);
    }

    /// <summary>Gets a value indicating whether this element is effectively visible.</summary>
    public bool IsVisible => (bool)GetValue(IsVisibleProperty)!;

    /// <summary>Gets or sets whether this element can take keyboard focus.</summary>
    public bool Focusable
    {
        get => (bool)GetValue(FocusableProperty)!;
        set => SetValue(FocusableProperty, value);
    }

    /// <summary>Gets a value indicating whether this element holds logical focus.</summary>
    public bool IsFocused => (bool)GetValue(IsFocusedProperty)!;

    /// <summary>Gets a value indicating whether an input method is enabled for this element.</summary>
    public bool IsInputMethodEnabled => (bool)GetValue(InputMethod.IsInputMethodEnabledProperty)!;

    /// <summary>Gets the command handlers associated with this element.</summary>
    public CommandBindingCollection CommandBindings
    {
        get
        {
            VerifyAccess();
            return _commandBindings ??= new();
        }
    }

    /// <summary>Gets the gesture-to-command mappings associated with this element.</summary>
    public InputBindingCollection InputBindings
    {
        get
        {
            VerifyAccess();
            CommandManager.EnsureInitialized();
            return _inputBindings ??= new();
        }
    }

    /// <summary>Gets the stylus devices that captured this element.</summary>
    public IEnumerable<TouchDevice> TouchesCaptured => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Captured);

    /// <summary>Gets the stylus devices that captured this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesCapturedWithin => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.CapturedWithin);

    /// <summary>Gets the touch devices over this element or a descendant.</summary>
    public IEnumerable<TouchDevice> TouchesOver => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Over);

    /// <summary>Gets the touch devices directly over this element.</summary>
    public IEnumerable<TouchDevice> TouchesDirectlyOver => TouchDevice.FindDevices(this, TouchDevice.TouchRelation.DirectlyOver);

    /// <summary>Gets the enabled contribution of the implementation.</summary>
    protected virtual bool IsEnabledCore => true;

    /// <summary>Requests a deferred call to <see cref="OnUpdateModel"/>.</summary>
    public void InvalidateModel()
    {
        VerifyAccess();
        if (_updateModelOperation is { Status: DispatcherOperationStatus.Pending })
        {
            return;
        }

        _updateModelOperation = Dispatcher.BeginInvoke(OnUpdateModel, DispatcherPriority.Render);
    }

    /// <summary>Captures the mouse for this element.</summary>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureMouse() => Mouse.Capture(this);

    /// <summary>Releases mouse capture held by this element.</summary>
    public void ReleaseMouseCapture()
    {
        if (!ReferenceEquals(Mouse.Captured, this))
        {
            return;
        }

        _ = Mouse.Capture(null);
    }

    /// <summary>Captures the stylus for this element.</summary>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureStylus() => Stylus.Capture(this);

    /// <summary>Releases stylus capture held by this element.</summary>
    public void ReleaseStylusCapture() => _ = Stylus.Capture(null, CaptureMode.None);

    /// <summary>Captures a touch device for this element.</summary>
    /// <param name="touchDevice">The device to capture.</param>
    /// <returns>Whether capture succeeded.</returns>
    public bool CaptureTouch(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);
        return touchDevice.Capture(this);
    }

    /// <summary>Releases a touch device captured by this element.</summary>
    /// <param name="touchDevice">The device to release.</param>
    /// <returns>Whether the device was released.</returns>
    public bool ReleaseTouchCapture(TouchDevice touchDevice)
    {
        ArgumentNullException.ThrowIfNull(touchDevice);
        return ReferenceEquals(touchDevice.Captured, this) && touchDevice.Capture(null!);
    }

    /// <summary>Releases every touch device captured by this element.</summary>
    public void ReleaseAllTouchCaptures()
    {
        foreach (var device in TouchDevice.FindDevices(this, TouchDevice.TouchRelation.Captured))
        {
            _ = device.Capture(null);
        }
    }

    /// <summary>Attempts to set keyboard focus to this element.</summary>
    /// <returns>Whether this element holds focus afterwards.</returns>
    public bool Focus()
    {
        var focused = Keyboard.Focus(this, out var accepted);
        if (ReferenceEquals(focused, this))
        {
            return true;
        }

        if (accepted)
        {
            return false;
        }

        FocusManager.RememberUnacquiredFocus(this);
        return false;
    }

    /// <summary>Attempts to move keyboard focus in the requested direction.</summary>
    /// <param name="request">The traversal request.</param>
    /// <returns>Whether focus moved.</returns>
    public virtual bool MoveFocus(TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return false;
    }

    /// <summary>Predicts the element that would receive directional keyboard focus.</summary>
    /// <param name="direction">The navigation direction.</param>
    /// <returns>The predicted target, or null.</returns>
    public virtual DependencyObject? PredictFocus(FocusNavigationDirection direction) => null;

    /// <summary>Adds a handler for a routed event.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
#nullable disable annotations
    public void AddHandler(RoutedEvent routedEvent, Delegate handler) => AddHandler(routedEvent, handler, false);

    /// <summary>Adds a handler, optionally including handled events.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
    /// <param name="handledEventsToo">Whether handled events invoke the handler.</param>
    public void AddHandler(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo)
    {
        VerifyAccess();
        _handlers.Add(routedEvent, handler, handledEventsToo);
    }

    /// <summary>Removes a handler for a routed event.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler.</param>
    public void RemoveHandler(RoutedEvent routedEvent, Delegate handler)
    {
        VerifyAccess();
        _handlers.Remove(routedEvent, handler);
    }

    /// <summary>Raises a routed event from this element.</summary>
    /// <param name="e">The event data.</param>
    public void RaiseEvent(RoutedEventArgs e)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(e);
        e.BeginRoute();
        try
        {
            UIElement.PrepareRoutedInput(e);
            e.Source ??= this;
            foreach (var entry in RoutedEventRouteEntry.CaptureRoute(this, e.RoutedEvent))
            {
                entry.InvokeHandlers(e);
            }
        }
        finally
        {
            e.EndRoute();
        }
    }

    /// <summary>Adds this element's handlers to an event route.</summary>
    /// <param name="route">The route.</param>
    /// <param name="e">The event data.</param>
    public void AddToEventRoute(EventRoute route, RoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(route);
        ArgumentNullException.ThrowIfNull(e);
        _handlers.AddToRoute(route, this, e.RoutedEvent);
    }
#nullable restore annotations

    /// <summary>Reports whether the input bindings should be serialized.</summary>
    /// <returns>Whether any binding exists.</returns>
    [ComponentModel.EditorBrowsable(ComponentModel.EditorBrowsableState.Never)]
    public bool ShouldSerializeInputBindings() => _inputBindings is { Count: > 0 };

    /// <summary>Reports whether the command bindings should be serialized.</summary>
    /// <returns>Whether any binding exists.</returns>
    [ComponentModel.EditorBrowsable(ComponentModel.EditorBrowsableState.Never)]
    public bool ShouldSerializeCommandBindings() => _commandBindings is { Count: > 0 };

    /// <summary>Gets the cached automation peer, creating it on first use.</summary>
    /// <returns>The peer, or null.</returns>
    internal AutomationPeer? GetAutomationPeer()
    {
        if (!_automationPeerCreated)
        {
            _automationPeer = OnCreateAutomationPeer();
            _automationPeerCreated = true;
        }

        return _automationPeer;
    }

    /// <summary>Gets the automation peer only when it already exists.</summary>
    /// <returns>The cached peer, or null.</returns>
    internal AutomationPeer? PeekAutomationPeer() => _automationPeer;

    /// <summary>Gets existing command bindings without creating a collection.</summary>
    /// <returns>The existing collection, if any.</returns>
    internal CommandBindingCollection? GetCommandBindingsInternal() => _commandBindings;

    /// <summary>Gets existing input bindings without creating a collection.</summary>
    /// <returns>The existing collection, if any.</returns>
    internal InputBindingCollection? GetInputBindingsInternal() => _inputBindings;

    /// <summary>Captures the instance and class registrations for dispatch.</summary>
    /// <param name="routedEvent">The routed event.</param>
    /// <returns>The route entry.</returns>
    internal RoutedEventRouteEntry CaptureRouteEntry(RoutedEvent? routedEvent) =>
        new(this, routedEvent is null ? [] : EventManager.GetClassHandlers(GetType(), routedEvent), _handlers.Capture(routedEvent));

    /// <summary>Publishes the mouse capture state.</summary>
    /// <param name="value">Whether this element holds capture.</param>
    internal void SetMouseCaptured(bool value) => SetState(UIElement.IsMouseCapturedPropertyKey, value);

    /// <summary>Publishes the keyboard focus state.</summary>
    internal void UpdateKeyboardFocused()
    {
        var focused = ReferenceEquals(Keyboard.FocusedElement, this);
        SetState(UIElement.IsKeyboardFocusedPropertyKey, focused);
        UpdateKeyboardFocusWithin();
    }

    /// <summary>Publishes the keyboard focus within state of this element and of the elements above it, up to the viewport and beyond.</summary>
    internal void UpdateKeyboardFocusWithin()
    {
        var focused = Keyboard.FocusedElement as UIElement3D;
        DependencyObject? node = this;
        while (node is UIElement3D element)
        {
            element.SetState(UIElement.IsKeyboardFocusWithinPropertyKey, IsSelfOrAncestorOf(element, focused));
            node = element.GetUIParentCore();
        }

        (node as UIElement)?.UpdateKeyboardFocusWithin();
    }

    /// <summary>Gets the nearest two-dimensional element above this element.</summary>
    /// <returns>The element, or null when the element is not in a viewport.</returns>
    internal UIElement? GetUIElementAncestor()
    {
        var node = GetUIParentCore();
        while (node is UIElement3D element)
        {
            node = element.GetUIParentCore();
        }

        return node as UIElement;
    }

    /// <summary>Publishes logical focus and raises the routed notification.</summary>
    /// <param name="focused">The new logical focus state.</param>
    internal void UpdateLogicalFocused(bool focused)
    {
        if (IsFocused == focused)
        {
            return;
        }

        SetState(UIElement.IsFocusedPropertyKey, focused);
        RoutedEventArgs args = new(focused ? GotFocusEvent : LostFocusEvent);
        if (focused)
        {
            OnGotFocus(args);
        }
        else
        {
            OnLostFocus(args);
        }

        RaiseEvent(args);
    }

    /// <inheritdoc/>
    internal override void OnAncestorChanged() => RefreshInheritedState();

    /// <summary>Gets the nearest input-element ancestor.</summary>
    /// <returns>The ancestor, or null.</returns>
    [SuppressMessage("Design", "CA1024", Justification = "WPF exposes GetUIParentCore as a protected internal method.")]
    protected internal DependencyObject? GetUIParentCore()
    {
        DependencyObject? parent = Parent3D;
        while (parent is not null and not UIElement3D and not UIElement)
        {
            parent = parent is Visual3D visual3D ? visual3D.Parent3D : (parent as Visual)?.ParentVisual;
        }

        return parent;
    }

    /// <inheritdoc/>
    protected internal override void OnVisualParentChanged(DependencyObject? oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        RefreshInheritedState();
    }

    /// <summary>Called after the model update requested by <see cref="InvalidateModel"/> is due.</summary>
    protected virtual void OnUpdateModel()
    {
    }

    /// <summary>Invoked when an access key for this element is pressed.</summary>
    /// <param name="e">The access key data.</param>
    protected virtual void OnAccessKey(AccessKeyEventArgs e) => Focus();

    /// <summary>Creates the automation peer for this element.</summary>
    /// <returns>The peer, or null.</returns>
    protected virtual AutomationPeer? OnCreateAutomationPeer() => null;

    /// <summary>Tells whether an element is the focused element or one of its ancestors.</summary>
    /// <param name="element">The element.</param>
    /// <param name="focused">The focused element, or null.</param>
    /// <returns>Whether the element has or contains keyboard focus.</returns>
    private static bool IsSelfOrAncestorOf(UIElement3D element, UIElement3D? focused)
    {
        for (DependencyObject? node = focused; node is not null; node = UIParentOf(node))
        {
            if (ReferenceEquals(node, element))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets the nearest input-element ancestor of a node, which only an element of three dimensions has.</summary>
    /// <param name="node">The node.</param>
    /// <returns>The ancestor, or null.</returns>
    private static DependencyObject? UIParentOf(DependencyObject node) => node is UIElement3D element ? element.GetUIParentCore() : null;

    /// <summary>Registers metadata overrides that need access to private callbacks.</summary>
    private static void RegisterCoreMetadata() =>
        UIElement.IsVisiblePropertyKey.OverrideMetadata(typeof(UIElement3D), new(false, static (owner, args) => ((UIElement3D)owner).OnIsVisibleChanged(args)));

    /// <summary>Applies a parent constraint to a requested boolean value.</summary>
    /// <param name="owner">The element being coerced.</param>
    /// <param name="value">The requested value.</param>
    /// <param name="enabled">True to coerce the enabled state, false for hit-test visibility.</param>
    /// <returns>The effective value.</returns>
    private static object CoerceFromParent(DependencyObject owner, object? value, bool enabled)
    {
        var element = (UIElement3D)owner;
        var property = enabled ? UIElement.IsEnabledProperty : UIElement.IsHitTestVisibleProperty;
        return value is true && (!enabled || element.IsEnabledCore) && element.GetUIParentCore()?.GetValue(property) is not false;
    }

    /// <summary>Applies an action to the nearest input-element descendants.</summary>
    /// <param name="node">The visual whose descendants are visited.</param>
    /// <param name="action">The action to apply.</param>
    private static void RefreshDescendants(Visual3D node, Action<UIElement3D> action)
    {
        for (var i = 0; i < node.ChildCount; i++)
        {
            var child = node.ChildAt(i);
            if (child is UIElement3D element)
            {
                action(element);
            }
            else
            {
                RefreshDescendants(child, action);
            }
        }
    }

    /// <summary>Recomputes the state derived from ancestors.</summary>
    private void RefreshInheritedState()
    {
        CoerceValue(IsEnabledProperty);
        CoerceValue(IsHitTestVisibleProperty);
        UpdateIsVisible();
    }

    /// <summary>Publishes the effective visibility and updates descendants when it changes.</summary>
    private void UpdateIsVisible()
    {
        var parent = GetUIParentCore();
        var visible = Visibility == Visibility.Visible && parent switch
        {
            UIElement3D parent3D => parent3D.IsVisible,
            UIElement parent2D => parent2D.IsVisible,
            _ => false,
        };

        SetState(UIElement.IsVisiblePropertyKey, visible);
    }

    /// <summary>Notifies observers of an effective enabled change and refreshes descendants.</summary>
    /// <param name="args">The committed change.</param>
    private void OnIsEnabledChanged(DependencyPropertyChangedEventArgs args)
    {
        _isEnabledChangedHandlers?.Invoke(this, args);
        RefreshDescendants(this, static e => e.CoerceValue(IsEnabledProperty));
        Keyboard.ScheduleFocusReevaluation();
    }

    /// <summary>Notifies observers of a hit-test visibility change and refreshes descendants.</summary>
    /// <param name="args">The committed change.</param>
    private void OnIsHitTestVisibleChanged(DependencyPropertyChangedEventArgs args)
    {
        _isHitTestVisibleChangedHandlers?.Invoke(this, args);
        RefreshDescendants(this, static e => e.CoerceValue(IsHitTestVisibleProperty));
    }

    /// <summary>Notifies observers of an effective visibility change and refreshes descendants.</summary>
    /// <param name="args">The committed change.</param>
    private void OnIsVisibleChanged(DependencyPropertyChangedEventArgs args)
    {
        _isVisibleChangedHandlers?.Invoke(this, args);
        RefreshDescendants(this, static e => e.UpdateIsVisible());
    }

    /// <summary>Notifies observers of a focusability change.</summary>
    /// <param name="args">The committed change.</param>
    private void OnFocusableChanged(DependencyPropertyChangedEventArgs args)
    {
        _focusableChangedHandlers?.Invoke(this, args);
        Keyboard.ScheduleFocusReevaluation();
    }
}
