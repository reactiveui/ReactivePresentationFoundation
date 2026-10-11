// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls.Primitives;

/// <summary>Cycles between checked states when activated.</summary>
public partial class ToggleButton : ButtonBase
{
    /// <summary>Identifies the checked state.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool?),
        typeof(ToggleButton),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Identifies three-state cycling.</summary>
    public static readonly DependencyProperty IsThreeStateProperty = DependencyProperty.Register(nameof(IsThreeState), typeof(bool), typeof(ToggleButton), new(false));

    /// <summary>Identifies the checked event.</summary>
    public static readonly RoutedEvent CheckedEvent = EventManager.RegisterRoutedEvent(
        nameof(Checked),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ToggleButton));

    /// <summary>Identifies the unchecked event.</summary>
    public static readonly RoutedEvent UncheckedEvent = EventManager.RegisterRoutedEvent(
        nameof(Unchecked),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ToggleButton));

    /// <summary>Identifies the indeterminate event.</summary>
    public static readonly RoutedEvent IndeterminateEvent = EventManager.RegisterRoutedEvent(
        nameof(Indeterminate),
        RoutingStrategy.Bubble,
        typeof(RoutedEventHandler),
        typeof(ToggleButton));

    /// <summary>Selects the theme style of the toggle button by its type, as WPF does.</summary>
    static ToggleButton() => DefaultStyleKeyProperty.OverrideMetadata(typeof(ToggleButton), new FrameworkPropertyMetadata(typeof(ToggleButton)));

    /// <summary>Initializes a new instance of the <see cref="ToggleButton"/> class.</summary>
    public ToggleButton() => Click += OnClick;

    /// <summary>Gets or sets the checked state.</summary>
    [TypeConverter(typeof(NullableBoolConverter))]
    public bool? IsChecked { get => (bool?)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }

    /// <summary>Gets or sets whether activation cycles through indeterminate.</summary>
    public bool IsThreeState { get => (bool?)GetValue(IsThreeStateProperty) ?? false; set => SetValue(IsThreeStateProperty, value); }

    /// <summary>Cycles the checked state while preserving its binding.</summary>
    protected internal virtual void OnToggle() => SetCurrentValue(IsCheckedProperty, IsChecked switch { false => true, true => IsThreeState ? null : false, _ => false });

    /// <summary>Raises the checked routed event.</summary>
    /// <param name="e">The state event.</param>
    protected virtual void OnChecked(RoutedEventArgs e)
    {
        e.RoutedEvent ??= CheckedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the unchecked routed event.</summary>
    /// <param name="e">The state event.</param>
    protected virtual void OnUnchecked(RoutedEventArgs e)
    {
        e.RoutedEvent ??= UncheckedEvent;
        RaiseEvent(e);
    }

    /// <summary>Raises the indeterminate routed event.</summary>
    /// <param name="e">The state event.</param>
    protected virtual void OnIndeterminate(RoutedEventArgs e)
    {
        e.RoutedEvent ??= IndeterminateEvent;
        RaiseEvent(e);
    }

    /// <summary>Creates the automation peer for this toggle button.</summary>
    /// <returns>The peer.</returns>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ToggleButtonAutomationPeer(this);

    /// <summary>Raises the state-specific event after a checked-state change.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property != IsCheckedProperty)
        {
            return;
        }

        if (Automation.Peers.AutomationPeer.ListenerExists(Automation.Peers.AutomationEvents.PropertyChanged))
        {
            (Automation.Peers.UIElementAutomationPeer.FromElement(this) as Automation.Peers.ToggleButtonAutomationPeer)?.RaiseToggleStatePropertyChangedEvent((bool?)e.OldValue, (bool?)e.NewValue);
        }

        InvalidateVisual();
        if (IsChecked == true)
        {
            OnChecked(new(CheckedEvent) { Source = this });
        }
        else if (IsChecked == false)
        {
            OnUnchecked(new(UncheckedEvent) { Source = this });
        }
        else
        {
            OnIndeterminate(new(IndeterminateEvent) { Source = this });
        }
    }

    /// <summary>Cycles checked state after activation.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed activation.</param>
    private void OnClick(object? sender, RoutedEventArgs args)
    {
        if (args.Source is not null && !ReferenceEquals(args.Source, this))
        {
            return;
        }

        OnToggle();
    }
}
