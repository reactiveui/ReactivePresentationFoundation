// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Windows.Data;

namespace System.Windows.Controls.Primitives;

/// <summary>Transparency, animation, drop-shadow and root-popup members of <see cref="Popup"/>.</summary>
public partial class Popup
{
    /// <summary>Identifies the property that selects the opening animation.</summary>
    public static readonly DependencyProperty PopupAnimationProperty = DependencyProperty.Register(
        nameof(PopupAnimation),
        typeof(PopupAnimation),
        typeof(Popup),
        new FrameworkPropertyMetadata(PopupAnimation.None, null, CoercePopupAnimation),
        static value => value is PopupAnimation animation && Enum.IsDefined(animation));

    /// <summary>Identifies the property that makes the popup surface per-pixel transparent.</summary>
    public static readonly DependencyProperty AllowsTransparencyProperty = Window.AllowsTransparencyProperty.AddOwner(
        typeof(Popup),
        new FrameworkPropertyMetadata(false, OnAllowsTransparencyChanged));

    /// <summary>Identifies the read-only property that reports whether a drop shadow is shown.</summary>
    public static readonly DependencyProperty HasDropShadowProperty = DependencyProperty.RegisterReadOnly(
        nameof(HasDropShadow),
        typeof(bool),
        typeof(Popup),
        new FrameworkPropertyMetadata(false, null, CoerceHasDropShadow)).DependencyProperty;

    /// <summary>Gets or sets the animation used when the popup opens.</summary>
    public PopupAnimation PopupAnimation
    {
        get => (PopupAnimation)GetValue(PopupAnimationProperty);
        set => SetValue(PopupAnimationProperty, value);
    }

    /// <summary>Gets or sets whether the popup surface supports per-pixel transparency.</summary>
    public bool AllowsTransparency
    {
        get => (bool)GetValue(AllowsTransparencyProperty);
        set => SetValue(AllowsTransparencyProperty, value);
    }

    /// <summary>Gets whether the popup shows a drop shadow.</summary>
    public bool HasDropShadow => (bool)GetValue(HasDropShadowProperty);

    /// <summary>Hosts a child in a popup and mirrors the child's placement properties.</summary>
    /// <param name="popup">The popup that receives the child.</param>
    /// <param name="child">The element to present.</param>
    public static void CreateRootPopup(Popup popup, UIElement child)
    {
        ArgumentNullException.ThrowIfNull(popup);
        ArgumentNullException.ThrowIfNull(child);
        if (LogicalTreeHelper.GetParent(child) is { } logicalParent)
        {
            throw new InvalidOperationException($"The child {child} already has logical parent {logicalParent}.");
        }

        if (VisualTreeHelper.GetParent(child) is { } visualParent)
        {
            throw new InvalidOperationException($"The child {child} already has visual parent {visualParent}.");
        }

        MirrorChildProperty(popup, child, PlacementTargetProperty, "PlacementTarget");
        popup.Child = child;
        MirrorChildProperty(popup, child, VerticalOffsetProperty, "VerticalOffset");
        MirrorChildProperty(popup, child, HorizontalOffsetProperty, "HorizontalOffset");
        MirrorChildProperty(popup, child, PlacementRectangleProperty, "PlacementRectangle");
        MirrorChildProperty(popup, child, PlacementProperty, "Placement");
        MirrorChildProperty(popup, child, CustomPopupPlacementCallbackProperty, "CustomPopupPlacementCallback");
        MirrorChildProperty(popup, child, StaysOpenProperty, "StaysOpen");
    }

    /// <summary>Raises the <see cref="Opened"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnOpened(EventArgs e) => Opened?.Invoke(this, e);

    /// <summary>Raises the <see cref="Closed"/> event.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnClosed(EventArgs e) => Closed?.Invoke(this, e);

    /// <summary>Binds a popup property one way to the same-named child property.</summary>
    /// <param name="popup">The popup to bind.</param>
    /// <param name="child">The source element.</param>
    /// <param name="property">The popup property.</param>
    /// <param name="path">The child property path.</param>
    private static void MirrorChildProperty(Popup popup, UIElement child, DependencyProperty property, string path) =>
        popup.SetBinding(property, new Binding(path) { Mode = BindingMode.OneWay, Source = child });

    /// <summary>Recomputes the drop shadow when transparency changes.</summary>
    /// <param name="d">The popup.</param>
    /// <param name="e">The change data.</param>
    private static void OnAllowsTransparencyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        d.CoerceValue(HasDropShadowProperty);
        d.CoerceValue(PopupAnimationProperty);
    }

    /// <summary>Limits the animation to none while the popup is not transparent, because a surface that is not transparent cannot fade or slide.</summary>
    /// <param name="d">The popup.</param>
    /// <param name="value">The proposed animation.</param>
    /// <returns>The animation that applies.</returns>
    private static object CoercePopupAnimation(DependencyObject d, object value) => ((Popup)d).AllowsTransparency ? value : PopupAnimation.None;

    /// <summary>Computes the drop-shadow state.</summary>
    /// <param name="d">The popup.</param>
    /// <param name="value">The proposed value.</param>
    /// <returns>Whether a shadow applies.</returns>
    private static object CoerceHasDropShadow(DependencyObject d, object value) => SystemParameters.DropShadow && ((Popup)d).AllowsTransparency;
}
