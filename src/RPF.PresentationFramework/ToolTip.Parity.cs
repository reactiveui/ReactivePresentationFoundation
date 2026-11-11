// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Controls;

/// <summary>Drop-shadow, keyboard-focus and lifecycle hooks of <see cref="ToolTip"/>.</summary>
public partial class ToolTip
{
    /// <summary>Identifies the property that requests a drop shadow.</summary>
    public static readonly DependencyProperty HasDropShadowProperty = ToolTipService.HasDropShadowProperty.AddOwner(typeof(ToolTip));

    /// <summary>Identifies the property that shows the tooltip when keyboard focus arrives.</summary>
    public static readonly DependencyProperty ShowsToolTipOnKeyboardFocusProperty = ToolTipService.ShowsToolTipOnKeyboardFocusProperty.AddOwner(typeof(ToolTip));

    /// <summary>Gets or sets whether the tooltip has a drop shadow.</summary>
    public bool HasDropShadow
    {
        get => (bool)GetValue(HasDropShadowProperty);
        set => SetValue(HasDropShadowProperty, value);
    }

    /// <summary>Gets or sets whether keyboard focus shows the tooltip.</summary>
    public bool? ShowsToolTipOnKeyboardFocus
    {
        get => (bool?)GetValue(ShowsToolTipOnKeyboardFocusProperty);
        set => SetValue(ShowsToolTipOnKeyboardFocusProperty, value);
    }

    /// <summary>Raises the <see cref="Opened"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnOpened(RoutedEventArgs e) => RaiseEvent(e);

    /// <summary>Raises the <see cref="Closed"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnClosed(RoutedEventArgs e) => RaiseEvent(e ?? throw new ArgumentNullException(nameof(e)));
}
