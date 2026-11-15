// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Controls.Primitives;

/// <summary>Provides pointer and keyboard activation for button controls.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares this class abstract with only virtual members.")]
public abstract partial class ButtonBase : ContentControl
{
    /// <summary>Stores the click event.</summary>
    public static readonly RoutedEvent ClickEvent = EventManager.RegisterRoutedEvent(
        nameof(Click),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ButtonBase));

    /// <summary>Identifies when a button raises its click event.</summary>
    public static readonly DependencyProperty ClickModeProperty = DependencyProperty.Register(
        nameof(ClickMode),
        typeof(ClickMode),
        typeof(ButtonBase),
        new(ClickMode.Release),
        static value => value is ClickMode.Release or ClickMode.Press or ClickMode.Hover);

    /// <summary>Identifies the button's effective pressed state.</summary>
    public static readonly DependencyProperty IsPressedProperty;

    /// <summary>Authorizes updates to the pressed state.</summary>
    private static readonly DependencyPropertyKey IsPressedPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(IsPressed),
        typeof(bool),
        typeof(ButtonBase),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Darkens the effective button background during activation.</summary>
    private static readonly Brush PressedOverlay = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#20000000"));

    /// <summary>Fades the effective button background while disabled.</summary>
    private static readonly Brush DisabledOverlay = RPF.Presentation.FrozenBrushes.Create(Color.Parse("#80FFFFFF"));

    /// <summary>Draws the normal default button outline.</summary>
    private static readonly Pen NormalOutline = RPF.Presentation.FrozenPens.Create(RPF.Presentation.FrozenBrushes.Create(Color.Parse("#707070")), 1);

    /// <summary>Draws the activated default button outline.</summary>
    private static readonly Pen PressedOutline = RPF.Presentation.FrozenPens.Create(RPF.Presentation.FrozenBrushes.Create(Color.Parse("#404040")), 1);

    /// <summary>Draws the disabled default button outline.</summary>
    private static readonly Pen DisabledOutline = RPF.Presentation.FrozenPens.Create(RPF.Presentation.FrozenBrushes.Create(Color.Parse("#B8B8B8")), 1);

    /// <summary>Tracks the captured pointer gesture.</summary>
    private bool _pointerHeld;

    /// <summary>Tracks whether the pointer is inside the button.</summary>
    private bool _pointerInside;

    /// <summary>Tracks a physical Space press independently of native key repeats.</summary>
    private bool _spaceHeld;

    /// <summary>Initializes focus behavior for button controls.</summary>
    static ButtonBase()
    {
        IsPressedProperty = IsPressedPropertyKey.DependencyProperty;
        InitializeCommandMetadata();
        FocusableProperty.OverrideMetadata(typeof(ButtonBase), new FrameworkPropertyMetadata(true));
    }

    /// <summary>Initializes a new instance of the <see cref="ButtonBase"/> class.</summary>
    protected ButtonBase() => Unloaded += OnUnloaded;

    /// <summary>Gets or sets when the button raises its click event.</summary>
    public ClickMode ClickMode { get => (ClickMode)GetValue(ClickModeProperty)!; set => SetValue(ClickModeProperty, value); }

    /// <summary>Gets whether a pointer, Space key, or hover gesture presses the button.</summary>
    public bool IsPressed { get => (bool)GetValue(IsPressedProperty)!; protected set => SetValue(IsPressedPropertyKey, value); }

    /// <summary>Observes click events using the routed-event subscription lifetime.</summary>
    /// <returns>The operation result.</returns>
    public IObservable<RoutedEventArgs> ObserveClick() => ObserveEvent(ClickEvent);

    /// <summary>Checks interaction state through every visual ancestor.</summary>
    /// <returns>Whether the complete visual tree permits activation.</returns>
    internal bool CanActivate()
    {
        for (Visual? current = this; current is not null; current = current.VisualParent)
        {
            if (current is UIElement { IsEnabled: false } or UIElement { Visibility: not Visibility.Visible })
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Ends every active input gesture without raising a release click.</summary>
    internal void CancelActivation()
    {
        VerifyAccess();
        _pointerHeld = false;
        _pointerInside = false;
        _spaceHeld = false;
        IsPressed = false;
    }

    /// <summary>Clicks the button on behalf of an automation client.</summary>
    internal void PerformAutomationClick()
    {
        VerifyAccess();
        OnClick();
    }

    /// <summary>Raises the bubbling click event.</summary>
    protected virtual void OnClick()
    {
        RaiseEvent(new(ClickEvent) { Source = this });
        if (Automation.Peers.AutomationPeer.ListenerExists(Automation.Peers.AutomationEvents.InvokePatternOnInvoked))
        {
            Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(this)?.RaiseAutomationEvent(Automation.Peers.AutomationEvents.InvokePatternOnInvoked);
        }

        ExecuteCommand();
    }

    /// <summary>Draws portable default button states before the content visual is rendered.</summary>
    /// <param name="drawingContext">The drawing command collector.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (Template is not null || this is not (Button or RepeatButton))
        {
            return;
        }

        var bounds = new Rect(0, 0, RenderSize.Width, RenderSize.Height);
        drawingContext.DrawRectangle(Background, null, bounds);
        var enabled = CanActivate();
        var activeOverlay = IsPressed ? PressedOverlay : null;
        var activeOutline = IsPressed ? PressedOutline : NormalOutline;
        var overlay = enabled ? activeOverlay : DisabledOverlay;
        var outline = enabled ? activeOutline : DisabledOutline;
        drawingContext.DrawRectangle(overlay, outline, bounds);
    }

    /// <summary>Begins a captured pointer gesture and activates press-mode buttons.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerPressed(Point position)
    {
        base.OnPointerPressed(position);
        if (!CanActivate() || ClickMode == ClickMode.Hover)
        {
            return;
        }

        _pointerHeld = true;
        _pointerInside = ContainsPointer(position);
        IsPressed = _spaceHeld || _pointerInside;
        if (!IsPressed || ClickMode != ClickMode.Press)
        {
            return;
        }

        OnClick();
    }

    /// <summary>Suspends captured pointer activation outside the button and handles hover entry.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerMoved(Point position)
    {
        base.OnPointerMoved(position);
        if (!CanActivate())
        {
            CancelActivation();
            return;
        }

        _pointerInside = ContainsPointer(position);
        if (ClickMode == ClickMode.Hover)
        {
            UpdateHoverActivation();
            return;
        }

        if (!_pointerHeld)
        {
            return;
        }

        IsPressed = _spaceHeld || _pointerInside;
    }

    /// <summary>Activates hover-mode buttons as the pointer enters their bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerEntered(Point position)
    {
        base.OnPointerEntered(position);
        if (ClickMode != ClickMode.Hover)
        {
            return;
        }

        OnPointerMoved(position);
    }

    /// <summary>Ends hover activation when the pointer leaves the target or its hit-test route.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerExited(Point position)
    {
        base.OnPointerExited(position);
        if (ClickMode != ClickMode.Hover)
        {
            return;
        }

        CancelActivation();
    }

    /// <summary>Completes a pointer gesture and activates release-mode buttons inside their bounds.</summary>
    /// <param name="position">The element-local pointer position.</param>
    protected override void OnPointerReleased(Point position)
    {
        base.OnPointerReleased(position);
        if (ClickMode == ClickMode.Hover)
        {
            return;
        }

        var click = _pointerHeld && !_spaceHeld && ContainsPointer(position) && CanActivate() && ClickMode == ClickMode.Release;
        _pointerHeld = false;
        IsPressed = _spaceHeld;
        if (!click)
        {
            return;
        }

        OnClick();
    }

    /// <summary>Cancels activation when native pointer capture is lost.</summary>
    protected override void OnPointerCanceled()
    {
        base.OnPointerCanceled();
        CancelActivation();
    }

    /// <summary>Starts Space activation, handles Enter, and cancels with Escape.</summary>
    /// <param name="e">The physical-key event.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || !CanActivate() || ClickMode == ClickMode.Hover)
        {
            return;
        }

        _ = e.Key switch
        {
            Input.Key.Escape => HandleEscapeKey(e),
            Input.Key.Space => HandleSpaceKey(e),
            Input.Key.Return => HandleEnterKey(e),
            _ => false,
        };
    }

    /// <summary>Ends Space activation without duplicating press-mode clicks.</summary>
    /// <param name="e">The physical-key event.</param>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        base.OnKeyUp(e);
        if (e.Handled || e.Key != Input.Key.Space || !_spaceHeld)
        {
            return;
        }

        e.Handled = true;
        _spaceHeld = false;
        var click = IsPressed && !_pointerHeld && CanActivate() && ClickMode == ClickMode.Release;
        IsPressed = _pointerHeld && _pointerInside && CanActivate();
        if (!click)
        {
            return;
        }

        OnClick();
    }

    /// <summary>Cancels keyboard and pointer activation when focus leaves the control.</summary>
    /// <param name="e">The focus event.</param>
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        CancelActivation();
    }

    /// <summary>Cancels activation after disabling, hiding, or changing the click mode.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == IsPressedProperty)
        {
            OnIsPressedChanged(e);
        }

        if ((e.Property == IsEnabledProperty && !IsEnabled) ||
            (e.Property == VisibilityProperty && Visibility != Visibility.Visible) || e.Property == ClickModeProperty)
        {
            CancelActivation();
        }

        if (e.Property != IsEnabledProperty)
        {
            return;
        }

        InvalidateVisual();
    }

    /// <summary>Cancels active gestures when this control is detached from its visual tree.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        if (VisualParent is not null)
        {
            return;
        }

        CancelActivation();
    }

    /// <summary>Updates hover state and activates only on entry.</summary>
    private void UpdateHoverActivation()
    {
        var entered = _pointerInside && !IsPressed;
        IsPressed = _pointerInside;
        if (!entered)
        {
            return;
        }

        OnClick();
    }

    /// <summary>Cancels a held keyboard or pointer gesture in response to Escape.</summary>
    /// <param name="e">The physical-key event.</param>
    /// <returns>Whether the key was handled.</returns>
    private bool HandleEscapeKey(KeyEventArgs e)
    {
        if (!_spaceHeld && !_pointerHeld)
        {
            return false;
        }

        CancelActivation();
        e.Handled = true;
        return true;
    }

    /// <summary>Starts one Space gesture while rejecting shortcut modifiers and native repeat packets.</summary>
    /// <param name="e">The physical-key event.</param>
    /// <returns>Whether the key was handled.</returns>
    private bool HandleSpaceKey(KeyEventArgs e)
    {
        if ((e.Modifiers & (Input.ModifierKeys.Alt | Input.ModifierKeys.Control | Input.ModifierKeys.Windows)) != Input.ModifierKeys.None)
        {
            return false;
        }

        e.Handled = true;
        if (_spaceHeld || e.IsRepeat)
        {
            return true;
        }

        _spaceHeld = true;
        IsPressed = true;
        if (ClickMode != ClickMode.Press)
        {
            return true;
        }

        OnClick();
        return true;
    }

    /// <summary>Raises one Enter activation without starting a repeating gesture.</summary>
    /// <param name="e">The physical-key event.</param>
    /// <returns>Whether the key was handled.</returns>
    private bool HandleEnterKey(KeyEventArgs e)
    {
        e.Handled = true;
        CancelActivation();
        if (e.IsRepeat)
        {
            return true;
        }

        OnClick();
        return true;
    }

    /// <summary>Tests the pointer against the arranged button rectangle.</summary>
    /// <param name="position">The element-local pointer position.</param>
    /// <returns>Whether the pointer is inside the control.</returns>
    private bool ContainsPointer(Point position) => position.X >= 0 && position.Y >= 0 && position.X < RenderSize.Width && position.Y < RenderSize.Height;

    /// <summary>Releases all input state when presentation ends.</summary>
    /// <param name="sender">The unloaded element.</param>
    /// <param name="args">The lifetime event.</param>
    private void OnUnloaded(object? sender, RoutedEventArgs args) => CancelActivation();
}
