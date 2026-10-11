// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Provides routed keyboard input and managed keyboard focus for nonvisual content.</summary>
public partial class ContentElement
{
    /// <summary>Identifies whether this element accepts keyboard focus.</summary>
#nullable disable annotations
    public static readonly DependencyProperty FocusableProperty = DependencyProperty.Register(
        nameof(Focusable),
        typeof(bool),
        typeof(ContentElement),
        new(false, static (owner, args) => ((ContentElement)owner).OnFocusableChanged(args)));

    /// <summary>Identifies whether this content accepts interaction.</summary>
    public static readonly DependencyProperty IsEnabledProperty = UIElement.IsEnabledProperty.AddOwner(
        typeof(ContentElement),
        new UIPropertyMetadata(
            true,
            static (owner, args) => ((ContentElement)owner).OnEnabledChanged(args),
            static (owner, value) => CoerceEnabledConstraint(owner, value)));

    /// <summary>Identifies the read-only keyboard focus state.</summary>
    public static readonly DependencyProperty IsKeyboardFocusedProperty;

    /// <summary>Identifies the read-only logical focus state.</summary>
    public static readonly DependencyProperty IsFocusedProperty = UIElement.IsFocusedProperty.AddOwner(typeof(ContentElement));

    /// <summary>Identifies acquired logical focus.</summary>
    public static readonly RoutedEvent GotFocusEvent = Input.FocusManager.GotFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies lost logical focus.</summary>
    public static readonly RoutedEvent LostFocusEvent = Input.FocusManager.LostFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies acquired keyboard focus.</summary>
    public static readonly RoutedEvent GotKeyboardFocusEvent = Input.Keyboard.GotKeyboardFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies lost keyboard focus.</summary>
    public static readonly RoutedEvent LostKeyboardFocusEvent = Input.Keyboard.LostKeyboardFocusEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies a keyboard press.</summary>
    public static readonly RoutedEvent KeyDownEvent = Input.Keyboard.KeyDownEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies a keyboard release.</summary>
    public static readonly RoutedEvent KeyUpEvent = Input.Keyboard.KeyUpEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies committed Unicode text in the current managed input pipeline.</summary>
    public static readonly RoutedEvent TextInputEvent = UIElement.TextInputEvent;

    /// <summary>Identifies bubbling wheel input.</summary>
    public static readonly RoutedEvent MouseWheelEvent = Input.Mouse.MouseWheelEvent.AddOwner(typeof(ContentElement));

    /// <summary>Identifies tunneling wheel input.</summary>
    public static readonly RoutedEvent PreviewMouseWheelEvent = Input.Mouse.PreviewMouseWheelEvent.AddOwner(typeof(ContentElement));

    /// <summary>Initializes static members of the <see cref="ContentElement"/> class.</summary>
    static ContentElement()
    {
        IsKeyboardFocusedProperty = UIElement.IsKeyboardFocusedProperty.AddOwner(typeof(ContentElement));
        UIElement.IsKeyboardFocusedPropertyKey.OverrideMetadata(typeof(ContentElement), new(false, IsKeyboardFocused_Changed));
        IsKeyboardFocusWithinProperty = UIElement.IsKeyboardFocusWithinProperty.AddOwner(typeof(ContentElement));
        IsMouseDirectlyOverProperty = UIElement.IsMouseDirectlyOverProperty.AddOwner(typeof(ContentElement));
        IsMouseOverProperty = UIElement.IsMouseOverProperty.AddOwner(typeof(ContentElement));
        IsMouseCapturedProperty = UIElement.IsMouseCapturedProperty.AddOwner(typeof(ContentElement));
        IsMouseCaptureWithinProperty = UIElement.IsMouseCaptureWithinProperty.AddOwner(typeof(ContentElement));
        IsStylusOverProperty = UIElement.IsStylusOverProperty.AddOwner(typeof(ContentElement));
        AreAnyTouchesDirectlyOverProperty = UIElement.AreAnyTouchesDirectlyOverProperty.AddOwner(typeof(ContentElement));
        AreAnyTouchesOverProperty = UIElement.AreAnyTouchesOverProperty.AddOwner(typeof(ContentElement));
        AreAnyTouchesCapturedProperty = UIElement.AreAnyTouchesCapturedProperty.AddOwner(typeof(ContentElement));
        AreAnyTouchesCapturedWithinProperty = UIElement.AreAnyTouchesCapturedWithinProperty.AddOwner(typeof(ContentElement));
        IsStylusDirectlyOverProperty = UIElement.IsStylusDirectlyOverProperty.AddOwner(typeof(ContentElement));
        IsStylusCapturedProperty = UIElement.IsStylusCapturedProperty.AddOwner(typeof(ContentElement));
        IsStylusCaptureWithinProperty = UIElement.IsStylusCaptureWithinProperty.AddOwner(typeof(ContentElement));
        RegisterStateChangeCallbacks();
        RegisterInputClassHandlers();
    }

    /// <summary>Occurs when a physical key is pressed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.KeyEventHandler KeyDown
    {
        add => AddHandler(KeyDownEvent, value);
        remove => RemoveHandler(KeyDownEvent, value);
    }

    /// <summary>Occurs when the Focusable value changes.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes DependencyPropertyChangedEventHandler with struct event arguments.")]
    public event DependencyPropertyChangedEventHandler FocusableChanged
    {
        add => _focusableChangedHandlers += value;
        remove => _focusableChangedHandlers -= value;
    }

    /// <summary>Occurs when a physical key is released.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.KeyEventHandler KeyUp
    {
        add => AddHandler(KeyUpEvent, value);
        remove => RemoveHandler(KeyUpEvent, value);
    }

    /// <summary>Occurs when text is committed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.TextCompositionEventHandler TextInput
    {
        add => AddHandler(TextInputEvent, value);
        remove => RemoveHandler(TextInputEvent, value);
    }

    /// <summary>Occurs when this content acquires logical focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF routed-event delegate contract.")]
    public event RoutedEventHandler GotFocus
    {
        add => AddHandler(GotFocusEvent, value);
        remove => RemoveHandler(GotFocusEvent, value);
    }

    /// <summary>Occurs when this content loses logical focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF routed-event delegate contract.")]
    public event RoutedEventHandler LostFocus
    {
        add => AddHandler(LostFocusEvent, value);
        remove => RemoveHandler(LostFocusEvent, value);
    }

    /// <summary>Occurs when this content acquires keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.KeyboardFocusChangedEventHandler GotKeyboardFocus
    {
        add => AddHandler(GotKeyboardFocusEvent, value);
        remove => RemoveHandler(GotKeyboardFocusEvent, value);
    }

    /// <summary>Occurs when this content loses keyboard focus.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.KeyboardFocusChangedEventHandler LostKeyboardFocus
    {
        add => AddHandler(LostKeyboardFocusEvent, value);
        remove => RemoveHandler(LostKeyboardFocusEvent, value);
    }

    /// <summary>Occurs when wheel input bubbles through this content.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.MouseWheelEventHandler MouseWheel
    {
        add => AddHandler(MouseWheelEvent, value);
        remove => RemoveHandler(MouseWheelEvent, value);
    }

    /// <summary>Occurs when wheel input tunnels through this content.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.MouseWheelEventHandler PreviewMouseWheel
    {
        add => AddHandler(PreviewMouseWheelEvent, value);
        remove => RemoveHandler(PreviewMouseWheelEvent, value);
    }
#nullable restore annotations

    /// <summary>Gets or sets whether this content can receive keyboard focus.</summary>
    public bool Focusable { get => (bool)GetValue(FocusableProperty)!; set => SetValue(FocusableProperty, value); }

    /// <summary>Gets or sets whether this content accepts interaction.</summary>
    public bool IsEnabled { get => (bool)GetValue(IsEnabledProperty)!; set => SetValue(IsEnabledProperty, value); }

    /// <summary>Gets whether this content has keyboard focus.</summary>
    public bool IsKeyboardFocused => ReferenceEquals(Input.Keyboard.FocusedElement, this);

    /// <summary>Gets whether this content is the remembered target of a logical focus scope.</summary>
    public bool IsFocused => (bool)GetValue(IsFocusedProperty)!;

    /// <summary>Attempts to set keyboard focus to this element.</summary>
    /// <returns>Whether this content holds focus after callbacks complete.</returns>
    public bool Focus()
    {
        var focused = Input.Keyboard.Focus(this, out var accepted);
        if (ReferenceEquals(focused, this))
        {
            return true;
        }

        if (accepted)
        {
            return false;
        }

        Input.FocusManager.RememberUnacquiredFocus(this);
        return false;
    }

    /// <summary>Attempts to move keyboard focus in the requested direction.</summary>
    /// <param name="request">The traversal request.</param>
    /// <returns><see langword="true"/> when focus moved; otherwise, <see langword="false"/>.</returns>
    public virtual bool MoveFocus(Input.TraversalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return false;
    }

    /// <summary>Predicts the element that would receive directional keyboard focus.</summary>
    /// <param name="direction">The directional navigation request.</param>
    /// <returns>The predicted target, or null when no target is available.</returns>
    public virtual DependencyObject? PredictFocus(Input.FocusNavigationDirection direction) => null;

    /// <summary>Publishes the keyboard manager's selected focus state.</summary>
    internal void UpdateKeyboardFocused()
    {
        SetDerivedReadOnlyBoolean(UIElement.IsKeyboardFocusedPropertyKey, static owner => ReferenceEquals(Input.Keyboard.FocusedElement, owner));
        SetKeyboardFocusWithin(ReferenceEquals(Input.Keyboard.FocusedElement, this));
    }

    /// <summary>Publishes the keyboard focus within state of this content element.</summary>
    /// <param name="value">Whether this content element has keyboard focus.</param>
    internal void SetKeyboardFocusWithin(bool value) => SetDerivedReadOnlyBoolean(UIElement.IsKeyboardFocusWithinPropertyKey, _ => value);

    /// <summary>Publishes logical focus and its routed notification.</summary>
    /// <param name="focused">The new logical focus state.</param>
    internal void UpdateLogicalFocused(bool focused)
    {
        if (IsFocused == focused)
        {
            return;
        }

        SetDerivedReadOnlyBoolean(UIElement.IsFocusedPropertyKey, _ => focused);
        RaiseEvent(new(focused ? GotFocusEvent : LostFocusEvent));
    }

    /// <summary>Raises the Focusable change notification and schedules focus re-evaluation.</summary>
    /// <param name="args">The committed change.</param>
    private void OnFocusableChanged(DependencyPropertyChangedEventArgs args)
    {
        _focusableChangedHandlers?.Invoke(this, args);
        Input.Keyboard.ScheduleFocusReevaluation();
    }
}
