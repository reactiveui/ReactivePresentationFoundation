// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Default and cancel button members of <see cref="Button"/>, ported from WPF.</summary>
public partial class Button
{
    /// <summary>Identifies the property that makes this button respond to the Escape key.</summary>
    public static readonly DependencyProperty IsCancelProperty =
        DependencyProperty.Register(nameof(IsCancel), typeof(bool), typeof(Button), new FrameworkPropertyMetadata(false, OnIsCancelChanged));

    /// <summary>Identifies the property that makes this button respond to the Enter key.</summary>
    public static readonly DependencyProperty IsDefaultProperty =
        DependencyProperty.Register(nameof(IsDefault), typeof(bool), typeof(Button), new FrameworkPropertyMetadata(false, OnIsDefaultChanged));

    /// <summary>Identifies the read-only property that reports whether this default button is currently activated by Enter.</summary>
    public static readonly DependencyProperty IsDefaultedProperty;

    /// <summary>The key of <see cref="IsDefaultedProperty"/>.</summary>
    private static readonly DependencyPropertyKey IsDefaultedPropertyKey = DependencyProperty.RegisterReadOnly(nameof(IsDefaulted), typeof(bool), typeof(Button), new FrameworkPropertyMetadata(false));

    /// <summary>Gets or sets whether this button is a cancel button.</summary>
    public bool IsCancel
    {
        get => (bool)GetValue(IsCancelProperty);
        set => SetValue(IsCancelProperty, value);
    }

    /// <summary>Gets or sets whether this button is the default button.</summary>
    public bool IsDefault
    {
        get => (bool)GetValue(IsDefaultProperty);
        set => SetValue(IsDefaultProperty, value);
    }

    /// <summary>Gets whether this button is the default button and is activated by Enter.</summary>
    public bool IsDefaulted => (bool)GetValue(IsDefaultedProperty);

    /// <summary>Clicks the button and, for a cancel button with no command, closes the dialog that contains it.</summary>
    protected override void OnClick()
    {
        try
        {
            base.OnClick();
        }
        finally
        {
            if (Command is null && IsCancel)
            {
                ExecuteDialogCancel();
            }
        }
    }
}
