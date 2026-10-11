// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the layout and theme-style identifiers exposed by framework elements.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the read-only actual width.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ActualWidthProperty = ActualSizeProperties.Width;
#nullable restore annotations

    /// <summary>Identifies the read-only actual height.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ActualHeightProperty = ActualSizeProperties.Height;
#nullable restore annotations

    /// <summary>Identifies the direct event raised when the rendered size changes.</summary>
#nullable disable annotations
    public static readonly RoutedEvent SizeChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(SizeChanged),
        RoutingStrategy.Direct,
        typeof(SizeChangedEventHandler),
        typeof(FrameworkElement));
#nullable restore annotations

    /// <summary>Identifies whether layout rounding applies to this element and is inherited by its descendants.</summary>
#nullable disable annotations
    public static readonly DependencyProperty UseLayoutRoundingProperty = DependencyProperty.Register(
        nameof(UseLayoutRounding),
        typeof(bool),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure));
#nullable restore annotations

    /// <summary>Identifies the transform applied to this element during layout.</summary>
#nullable disable annotations
    public static readonly DependencyProperty LayoutTransformProperty = DependencyProperty.Register(
        nameof(LayoutTransform),
        typeof(Transform),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(Transform.Identity, FrameworkPropertyMetadataOptions.AffectsMeasure));
#nullable restore annotations

    /// <summary>Identifies whether the current style ignores properties supplied by the theme style.</summary>
#nullable disable annotations
    public static readonly DependencyProperty OverridesDefaultStyleProperty = DependencyProperty.Register(
        nameof(OverridesDefaultStyle),
        typeof(bool),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure, OnThemeStyleKeyChanged));
#nullable restore annotations

    /// <summary>Identifies the key used to find this element's theme style.</summary>
#nullable disable annotations
    protected internal static readonly DependencyProperty DefaultStyleKeyProperty = DependencyProperty.Register(
        nameof(DefaultStyleKey),
        typeof(object),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, OnThemeStyleKeyChanged));
#nullable restore annotations

    /// <summary>Whether a change to the actual width has been delivered.</summary>
    private bool _hasWidthChanged;

    /// <summary>Whether a change to the actual height has been delivered.</summary>
    private bool _hasHeightChanged;

    /// <summary>Occurs after layout when the rendered width or height changes.</summary>
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 requires the SizeChangedEventHandler delegate identity.")]
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 requires the SizeChangedEventHandler delegate identity.")]
#nullable disable annotations
    public event SizeChangedEventHandler SizeChanged
#nullable restore annotations
    {
        add => AddWpfTypedHandler(SizeChangedEvent, value, static (handler, sender, e) => handler(sender, (SizeChangedEventArgs)e));
        remove => RemoveHandler(SizeChangedEvent, value);
    }

    /// <summary>Gets or sets whether layout rounding applies to this element and is inherited by its descendants.</summary>
    public bool UseLayoutRounding { get => (bool)GetValue(UseLayoutRoundingProperty)!; set => SetValue(UseLayoutRoundingProperty, value); }

    /// <summary>Gets or sets the transform applied to this element during layout.</summary>
#nullable disable annotations
    public Transform LayoutTransform
#nullable restore annotations
    { get => (Transform)GetValue(LayoutTransformProperty)!; set => SetValue(LayoutTransformProperty, value); }

    /// <summary>Gets or sets whether the current style ignores properties supplied by the theme style.</summary>
    public bool OverridesDefaultStyle { get => (bool)GetValue(OverridesDefaultStyleProperty)!; set => SetValue(OverridesDefaultStyleProperty, value); }

    /// <summary>Gets or sets the key used to find this element's theme style.</summary>
#nullable disable annotations
    protected internal object DefaultStyleKey
#nullable restore annotations
    { get => GetValue(DefaultStyleKeyProperty); set => SetValue(DefaultStyleKeyProperty, value); }

    /// <summary>Publishes the changed dimensions before raising the direct size event.</summary>
    /// <param name="sizeInfo">The coalesced render-size change.</param>
    [SuppressMessage("Naming", "CA1725", Justification = "WPF 10.0.13 names the FrameworkElement override parameter sizeInfo.")]
    [SuppressMessage("Style", "SST1318", Justification = "WPF 10.0.13 names the FrameworkElement override parameter sizeInfo.")]
#nullable disable annotations
    protected internal override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
#nullable restore annotations
    {
        var args = new SizeChangedEventArgs(this, sizeInfo) { RoutedEvent = SizeChangedEvent };
        if (sizeInfo.WidthChanged)
        {
            _hasWidthChanged = true;
            NotifyComputedPropertyChange(ActualWidthProperty, sizeInfo.PreviousSize.Width, sizeInfo.NewSize.Width);
        }

        if (sizeInfo.HeightChanged)
        {
            _hasHeightChanged = true;
            NotifyComputedPropertyChange(ActualHeightProperty, sizeInfo.PreviousSize.Height, sizeInfo.NewSize.Height);
        }

        RaiseEvent(args);
    }

    /// <summary>Checks explicit measure effects or legacy metadata without layout flags.</summary>
    /// <param name="metadata">The property metadata.</param>
    /// <returns>Whether changing the property requires measurement.</returns>
    private static bool NeedsMeasure(FrameworkPropertyMetadata? metadata) => metadata?.AffectsMeasure != false ||
        metadata is { HasExplicitLayoutFlags: false, AffectsArrange: false, AffectsRender: false, AffectsParentMeasure: false, AffectsParentArrange: false };

    /// <summary>Checks metadata measurement effects while preserving properties with dedicated layout handling.</summary>
    /// <param name="property">The changed dependency property.</param>
    /// <param name="metadata">The property metadata.</param>
    /// <returns>Whether the property requires the general measurement invalidation path.</returns>
    private static bool NeedsPropertyMeasure(DependencyProperty property, FrameworkPropertyMetadata? metadata) =>
        ReferenceEquals(property, IsVisibleProperty) || ReferenceEquals(property, ClipProperty)
            ? metadata?.AffectsMeasure == true
            : !IsInputState(property, metadata) && !ReferenceEquals(property, OpacityProperty) && !ReferenceEquals(property, ClipToBoundsProperty) &&
                !ReferenceEquals(property, VisibilityProperty) && !ReferenceEquals(property, FocusableProperty) &&
                !ReferenceEquals(property, SnapsToDevicePixelsProperty) && NeedsMeasure(metadata);

    /// <summary>Checks whether a property is the read-only input state of an element, which WPF registers without framework metadata and which never changes layout.</summary>
    /// <param name="property">The changed dependency property.</param>
    /// <param name="metadata">The property metadata.</param>
    /// <returns>Whether the property is a read-only property of the input system.</returns>
    private static bool IsInputState(DependencyProperty property, FrameworkPropertyMetadata? metadata) =>
        metadata is null && property.ReadOnly && property.OwnerType == typeof(UIElement);

    /// <summary>Holds the read-only size registrations until their public identifiers are initialized.</summary>
    private static class ActualSizeProperties
    {
        /// <summary>Identifies the computed width.</summary>
        internal static readonly DependencyProperty Width = DependencyProperty.RegisterReadOnly(
            nameof(FrameworkElement.ActualWidth),
            typeof(double),
            typeof(FrameworkElement),
            new ActualSizeMetadata(static owner => (FrameworkElement)owner is { _hasWidthChanged: true } element
                ? (element.ActualWidth, BaseValueSourceInternal.Local)
                : (0D, BaseValueSourceInternal.Default))).DependencyProperty;

        /// <summary>Identifies the computed height.</summary>
        internal static readonly DependencyProperty Height = DependencyProperty.RegisterReadOnly(
            nameof(FrameworkElement.ActualHeight),
            typeof(double),
            typeof(FrameworkElement),
            new ActualSizeMetadata(static owner => (FrameworkElement)owner is { _hasHeightChanged: true } element
                ? (element.ActualHeight, BaseValueSourceInternal.Local)
                : (0D, BaseValueSourceInternal.Default))).DependencyProperty;
    }

    /// <summary>Provides a live read of a render dimension after its first notification.</summary>
    /// <param name="read">The dimension reader.</param>
    private sealed class ActualSizeMetadata(Func<DependencyObject, (object Value, BaseValueSourceInternal Source)> read)
        : FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.None)
    {
        /// <inheritdoc/>
        internal override Func<DependencyObject, (object Value, BaseValueSourceInternal Source)> ReadOnlyValueGetter { get; } = read;
    }
}
