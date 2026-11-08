// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows;

/// <summary>Provides the layout and theme-style identifiers exposed by framework elements.</summary>
public partial class FrameworkElement
{
    /// <summary>Identifies the arranged width published after arrangement.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ActualWidthProperty = ActualSizeKeys.WidthKey.DependencyProperty;
#nullable restore annotations

    /// <summary>Identifies the arranged height published after arrangement.</summary>
#nullable disable annotations
    public static readonly DependencyProperty ActualHeightProperty = ActualSizeKeys.HeightKey.DependencyProperty;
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
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsMeasure));
#nullable restore annotations

    /// <summary>Identifies the key used to find this element's theme style.</summary>
#nullable disable annotations
    protected internal static readonly DependencyProperty DefaultStyleKeyProperty = DependencyProperty.Register(
        nameof(DefaultStyleKey),
        typeof(object),
        typeof(FrameworkElement),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure));
#nullable restore annotations

    /// <summary>The relative tolerance offset used by WPF size-change detection.</summary>
    private const double SizeToleranceOffset = 10.0;

    /// <summary>The double-precision epsilon used by WPF size-change detection.</summary>
    private const double SizeDoubleEpsilon = 2.2204460492503131e-016;

    /// <summary>Stores the render size last published through ActualWidth and ActualHeight.</summary>
    private Size _publishedRenderSize;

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
            : !ReferenceEquals(property, OpacityProperty) && !ReferenceEquals(property, ClipToBoundsProperty) &&
                !ReferenceEquals(property, VisibilityProperty) && !ReferenceEquals(property, FocusableProperty) && NeedsMeasure(metadata);

    /// <summary>Compares two dimensions with the relative tolerance of WPF's DoubleUtil.AreClose.</summary>
    /// <param name="value1">The first dimension.</param>
    /// <param name="value2">The second dimension.</param>
    /// <returns>Whether the dimensions are equal or within the relative tolerance.</returns>
    private static bool AreSizeClose(double value1, double value2)
    {
        // NaN never compares close. Infinities have no finite difference, so equal values are accepted before the epsilon test.
        if (double.IsNaN(value1) || double.IsNaN(value2))
        {
            return false;
        }

        if (!(value1 < value2) && !(value1 > value2))
        {
            return true;
        }

        var epsilon = (Math.Abs(value1) + Math.Abs(value2) + SizeToleranceOffset) * SizeDoubleEpsilon;
        var delta = value1 - value2;
        return -epsilon < delta && epsilon > delta;
    }

    /// <summary>Publishes changed arranged dimensions through the read-only ActualWidth and ActualHeight identifiers.</summary>
    private void PublishActualSize()
    {
        var size = RenderSize;
        PublishActualWidth(size.Width);
        PublishActualHeight(size.Height);
    }

    /// <summary>Publishes a changed arranged width and notifies its observers.</summary>
    /// <param name="width">The current arranged width.</param>
    private void PublishActualWidth(double width)
    {
        if (AreSizeClose(_publishedRenderSize.Width, width))
        {
            return;
        }

        // Record the accepted size before notifying so re-entrant arrangements compare against it.
        _publishedRenderSize = new(width, _publishedRenderSize.Height);
        SetValue(ActualSizeKeys.WidthKey, width);
    }

    /// <summary>Publishes a changed arranged height and notifies its observers.</summary>
    /// <param name="height">The current arranged height.</param>
    private void PublishActualHeight(double height)
    {
        if (AreSizeClose(_publishedRenderSize.Height, height))
        {
            return;
        }

        // Record the accepted size before notifying so re-entrant arrangements compare against it.
        _publishedRenderSize = new(_publishedRenderSize.Width, height);
        SetValue(ActualSizeKeys.HeightKey, height);
    }

    /// <summary>Holds the read-only authorization keys, initialized on first use before the public identifiers read them.</summary>
    private static class ActualSizeKeys
    {
        /// <summary>Authorizes publication of the arranged width.</summary>
        internal static readonly DependencyPropertyKey WidthKey = DependencyProperty.RegisterReadOnly(
            nameof(FrameworkElement.ActualWidth),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.None));

        /// <summary>Authorizes publication of the arranged height.</summary>
        internal static readonly DependencyPropertyKey HeightKey = DependencyProperty.RegisterReadOnly(
            nameof(FrameworkElement.ActualHeight),
            typeof(double),
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(0D, FrameworkPropertyMetadataOptions.None));
    }
}
