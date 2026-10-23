// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Defines common color-stop, mapping, spread, and interpolation behavior for gradient brushes.</summary>
[System.Windows.Markup.ContentProperty(nameof(GradientStops))]
public abstract class GradientBrush : Brush
{
    /// <summary>Identifies the color interpolation mode dependency property.</summary>
    public static readonly DependencyProperty ColorInterpolationModeProperty = DependencyProperty.Register(
        nameof(ColorInterpolationMode),
        typeof(ColorInterpolationMode),
        typeof(GradientBrush),
        new(ColorInterpolationMode.SRgbLinearInterpolation),
        IsValidColorInterpolationMode);

    /// <summary>Identifies the coordinate mapping mode dependency property.</summary>
    public static readonly DependencyProperty MappingModeProperty = DependencyProperty.Register(
        nameof(MappingMode),
        typeof(BrushMappingMode),
        typeof(GradientBrush),
        new(BrushMappingMode.RelativeToBoundingBox),
        IsValidMappingMode);

    /// <summary>Identifies the spread method dependency property.</summary>
    public static readonly DependencyProperty SpreadMethodProperty = DependencyProperty.Register(
        nameof(SpreadMethod),
        typeof(GradientSpreadMethod),
        typeof(GradientBrush),
        new(GradientSpreadMethod.Pad),
        IsValidSpreadMethod);

    /// <summary>Identifies the gradient stops dependency property.</summary>
    public static readonly DependencyProperty GradientStopsProperty = DependencyProperty.Register(
        nameof(GradientStops),
        typeof(GradientStopCollection),
        typeof(GradientBrush),
        PropertyMetadata.CreateFreezableDefault(CreateEmptyStops()));

    /// <summary>Initializes a new instance of the <see cref="GradientBrush"/> class with documented defaults.</summary>
    protected GradientBrush() => _ = GradientStops;

    /// <summary>Initializes a new instance of the <see cref="GradientBrush"/> class using a supplied stop collection.</summary>
    /// <param name="gradientStopCollection">The stop collection.</param>
    protected GradientBrush(GradientStopCollection gradientStopCollection) => GradientStops = gradientStopCollection;

    /// <summary>Gets or sets the color space used to interpolate between stops.</summary>
    public ColorInterpolationMode ColorInterpolationMode
    {
        get => (ColorInterpolationMode)GetValue(ColorInterpolationModeProperty)!;
        set => SetValue(ColorInterpolationModeProperty, value);
    }

    /// <summary>Gets or sets whether gradient coordinates are absolute or relative to the painted bounds.</summary>
    public BrushMappingMode MappingMode
    {
        get => (BrushMappingMode)GetValue(MappingModeProperty)!;
        set => SetValue(MappingModeProperty, value);
    }

    /// <summary>Gets or sets how the gradient extends outside its axis.</summary>
    public GradientSpreadMethod SpreadMethod
    {
        get => (GradientSpreadMethod)GetValue(SpreadMethodProperty)!;
        set => SetValue(SpreadMethodProperty, value);
    }

    /// <summary>Gets or sets the ordered gradient stops.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF contract exposes a replaceable collection dependency property.")]
    public GradientStopCollection GradientStops
    {
        get => (GradientStopCollection)GetValue(GradientStopsProperty)!;
        set => SetValue(GradientStopsProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientBrush Clone() => (GradientBrush)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientBrush CloneCurrentValue() => (GradientBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
#nullable enable annotations
    internal override string ConvertToString(string? format, IFormatProvider? provider) => GetType().FullName!;
#nullable disable annotations

    /// <summary>Creates the shared frozen empty metadata collection.</summary>
    /// <returns>The frozen empty prototype.</returns>
    private static GradientStopCollection CreateEmptyStops()
    {
        var stops = new GradientStopCollection();
        stops.Freeze();
        return stops;
    }

    /// <summary>Validates interpolation enum values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
#nullable enable annotations
    private static bool IsValidColorInterpolationMode(object? value) => value is ColorInterpolationMode.ScRgbLinearInterpolation or ColorInterpolationMode.SRgbLinearInterpolation;
#nullable disable annotations

    /// <summary>Validates mapping enum values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
#nullable enable annotations
    private static bool IsValidMappingMode(object? value) => value is BrushMappingMode.Absolute or BrushMappingMode.RelativeToBoundingBox;
#nullable disable annotations

    /// <summary>Validates spread enum values.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>Whether the value is defined.</returns>
#nullable enable annotations
    private static bool IsValidSpreadMethod(object? value) => value is GradientSpreadMethod.Pad or GradientSpreadMethod.Reflect or GradientSpreadMethod.Repeat;
#nullable disable annotations
}
