// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Cycles between checked states when activated.</summary>
public class ToggleButton : ButtonBase
{
    /// <summary>Identifies the checked state.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked), typeof(bool?), typeof(ToggleButton), new(false));

    /// <summary>Identifies three-state cycling.</summary>
    public static readonly DependencyProperty IsThreeStateProperty = DependencyProperty.Register(nameof(IsThreeState), typeof(bool), typeof(ToggleButton), new(false));

    /// <summary>Identifies the checked event.</summary>
    public static readonly RoutedEvent CheckedEvent = new(nameof(Checked));

    /// <summary>Identifies the unchecked event.</summary>
    public static readonly RoutedEvent UncheckedEvent = new(nameof(Unchecked));

    /// <summary>Identifies the indeterminate event.</summary>
    public static readonly RoutedEvent IndeterminateEvent = new(nameof(Indeterminate));

    /// <summary>Initializes a new instance of the <see cref="ToggleButton"/> class.</summary>
    public ToggleButton() => Click += OnClick;

    /// <summary>Occurs when the control becomes checked.</summary>
    public event EventHandler<RoutedEventArgs> Checked { add => AddHandler(CheckedEvent, value); remove => RemoveHandler(CheckedEvent, value); }

    /// <summary>Occurs when the control becomes unchecked.</summary>
    public event EventHandler<RoutedEventArgs> Unchecked { add => AddHandler(UncheckedEvent, value); remove => RemoveHandler(UncheckedEvent, value); }

    /// <summary>Occurs when the control becomes indeterminate.</summary>
    public event EventHandler<RoutedEventArgs> Indeterminate { add => AddHandler(IndeterminateEvent, value); remove => RemoveHandler(IndeterminateEvent, value); }

    /// <summary>Gets or sets the checked state.</summary>
    public bool? IsChecked { get => (bool?)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }

    /// <summary>Gets or sets whether activation cycles through indeterminate.</summary>
    public bool IsThreeState { get => (bool?)GetValue(IsThreeStateProperty) ?? false; set => SetValue(IsThreeStateProperty, value); }

    /// <summary>Raises the state-specific event after a checked-state change.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property != IsCheckedProperty)
        {
            return;
        }

        InvalidateVisual();
        RaiseEvent(new(IsChecked switch { true => CheckedEvent, false => UncheckedEvent, _ => IndeterminateEvent }) { Source = this });
    }

    /// <summary>Cycles checked state after activation.</summary>
    /// <param name="sender">The button.</param>
    /// <param name="args">The routed activation.</param>
    private void OnClick(object? sender, RoutedEventArgs args) => IsChecked = IsChecked switch { false => true, true => IsThreeState ? null : false, _ => false };
}
