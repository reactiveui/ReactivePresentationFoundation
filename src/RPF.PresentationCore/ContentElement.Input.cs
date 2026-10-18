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
        new(false, static (_, _) => Input.Keyboard.ScheduleFocusReevaluation()));

    /// <summary>Identifies whether this content accepts interaction.</summary>
    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(ContentElement),
        new(true, static (_, _) => Input.Keyboard.ScheduleFocusReevaluation()));

    /// <summary>Identifies the read-only keyboard focus state.</summary>
    public static readonly DependencyProperty IsKeyboardFocusedProperty;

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

    /// <summary>Authorizes the keyboard manager to publish this element's focus state.</summary>
    private static readonly DependencyPropertyKey IsKeyboardFocusedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsKeyboardFocused), typeof(bool), typeof(ContentElement), new(false));

    /// <summary>Initializes static members of the <see cref="ContentElement"/> class.</summary>
    static ContentElement() => IsKeyboardFocusedProperty = IsKeyboardFocusedPropertyKey.DependencyProperty;

    /// <summary>Occurs when a physical key is pressed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    public event Input.KeyEventHandler KeyDown
    {
        add => AddHandler(KeyDownEvent, value);
        remove => RemoveHandler(KeyDownEvent, value);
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
    public bool IsKeyboardFocused => (bool)GetValue(IsKeyboardFocusedProperty)!;

    /// <summary>Attempts to set keyboard focus to this element.</summary>
    /// <returns>Whether this content holds focus after callbacks complete.</returns>
    public bool Focus() => ReferenceEquals(Input.Keyboard.Focus(this), this);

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
    internal void UpdateKeyboardFocused() => SetDerivedReadOnlyBoolean(IsKeyboardFocusedPropertyKey, static owner => ReferenceEquals(Input.Keyboard.FocusedElement, owner));
}
