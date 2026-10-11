// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/KeyTipControl.cs.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>The control that shows a key tip: the keys to type to reach an element, drawn over that element.</summary>
public partial class KeyTipControl : Control
{
    /// <summary>Identifies the <see cref="Text"/> dependency property.</summary>
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(KeyTipControl),
        new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Initializes static members of the <see cref="KeyTipControl"/> class.</summary>
    static KeyTipControl()
    {
        var ownerType = typeof(KeyTipControl);
        DefaultStyleKeyProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(ownerType));
        IsHitTestVisibleProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        FocusableProperty.OverrideMetadata(ownerType, new FrameworkPropertyMetadata(false));
        EventManager.RegisterClassHandler(ownerType, SizeChangedEvent, new SizeChangedEventHandler(OnSizeChanged), true);
        DefaultControlStyle.RegisterStyle(ownerType, CreateDefaultStyle());
    }

    /// <summary>Gets or sets the text of the key tip.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the adorner that shows this control, which places it again when its size changes.</summary>
    internal KeyTipAdorner KeyTipAdorner { get; set; }

    /// <summary>Tells the adorner of a key tip control that the size of the control changed.</summary>
    /// <param name="sender">The key tip control.</param>
    /// <param name="e">The change of size.</param>
    private static void OnSizeChanged(object sender, SizeChangedEventArgs e) => (sender as KeyTipControl)?.KeyTipAdorner?.OnKeyTipControlSizeChanged(e);
}
