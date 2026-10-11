// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Defines thread-affine, animatable paint resources that become shareable after freezing.</summary>
[System.ComponentModel.TypeConverter(typeof(BrushConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
[System.Windows.Markup.ValueSerializer(typeof(Converters.BrushValueSerializer))]
public abstract class Brush : Animatable, IFormattable
{
    /// <summary>Identifies the opacity dependency property.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(Brush),
        new(1.0),
        IsValidOpacity);

    /// <summary>Identifies the transform applied in painted-area coordinates.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform),
        typeof(Brush),
        new(System.Windows.Media.Transform.Identity));

    /// <summary>Identifies the transform applied in normalized painted-area coordinates.</summary>
    public static readonly DependencyProperty RelativeTransformProperty = DependencyProperty.Register(
        nameof(RelativeTransform),
        typeof(Transform),
        typeof(Brush),
        new(System.Windows.Media.Transform.Identity));

    /// <summary>Initializes a new instance of the <see cref="Brush"/> class. The mutable resource belongs to the current dispatcher.</summary>
    protected Brush()
    {
    }

    /// <summary>Gets or sets the fraction of source alpha, between zero and one.</summary>
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty)!;
        set
        {
            ArgumentOutOfRangeException.ThrowIfNegative(value);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(value, 1);
            if (!double.IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            SetValue(OpacityProperty, value);
        }
    }

    /// <summary>Gets or sets the transform applied after mapping the brush to the painted area.</summary>
    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Gets or sets the transform applied in the unit rectangle before the absolute transform.</summary>
    public Transform RelativeTransform
    {
        get => (Transform)GetValue(RelativeTransformProperty);
        set => SetValue(RelativeTransformProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base paint values without attached clocks.</summary>
    /// <returns>The independent brush.</returns>
    public new Brush Clone() => (Brush)base.Clone();

    /// <summary>Creates a mutable deep copy of current effective paint values without attached clocks.</summary>
    /// <returns>The independent current-value brush.</returns>
    public new Brush CloneCurrentValue() => (Brush)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the current paint resource using the supplied culture.</summary>
    /// <param name="provider">The formatting culture, or null for the current culture.</param>
    /// <returns>The brush's text representation.</returns>
    public string ToString(IFormatProvider provider)
    {
        ReadPreamble();
        return ConvertToString(null, provider);
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1318", Justification = "WPF names this explicit IFormattable implementation parameter provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider)
    {
        ReadPreamble();
        return ConvertToString(format, provider);
    }

    /// <summary>Formats paint data after the caller has verified read access.</summary>
    /// <param name="format">The numeric format, or null for canonical ARGB paint text.</param>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The brush's text representation.</returns>
#nullable enable annotations
    internal abstract string ConvertToString(string? format, IFormatProvider? provider);
#nullable disable annotations

    /// <summary>Determines whether the complete brush state has a reversible scalar representation.</summary>
    /// <returns>Whether a value serializer may emit this brush as text.</returns>
    internal virtual bool CanSerializeToString() => false;

    /// <summary>Checks direct and animated dependency-property values before publication.</summary>
    /// <param name="value">The requested opacity.</param>
    /// <returns>Whether the requested opacity is a finite value in the closed unit interval.</returns>
#nullable enable annotations
    private static bool IsValidOpacity(object? value) => value is double opacity && double.IsFinite(opacity) && opacity >= 0 && opacity <= 1;
#nullable disable annotations
}
