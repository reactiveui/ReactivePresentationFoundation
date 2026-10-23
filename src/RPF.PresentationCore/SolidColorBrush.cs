// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Paints with a dependency-property color and inherited animated opacity.</summary>
public sealed partial class SolidColorBrush : Brush
{
    /// <summary>Identifies the color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(SolidColorBrush),
        new(Colors.Transparent));

    /// <summary>Defines the sRGB transfer curve's linear segment threshold.</summary>
    private const float SrgbLinearThreshold = 0.04045F;

    /// <summary>Defines the sRGB transfer curve's linear segment divisor.</summary>
    private const float SrgbLinearDivisor = 12.92F;

    /// <summary>Defines the nonlinear sRGB transfer offset.</summary>
    private const float SrgbTransferOffset = 0.055F;

    /// <summary>Defines the nonlinear sRGB transfer scale.</summary>
    private const float SrgbTransferScale = 1.055F;

    /// <summary>Defines the nonlinear sRGB transfer exponent.</summary>
    private const double SrgbTransferExponent = 2.4;

    /// <summary>Initializes a new instance of the <see cref="SolidColorBrush"/> class. Its paint is transparent.</summary>
    public SolidColorBrush()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SolidColorBrush"/> class. Its paint uses the supplied color.</summary>
    /// <param name="color">The source color.</param>
    public SolidColorBrush(Color color) => Color = color;

    /// <summary>Gets or sets the color used to paint the surface.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty)!;
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Creates a mutable independent copy of base color and opacity values.</summary>
    /// <returns>The copied solid-color brush.</returns>
    public new SolidColorBrush Clone() => (SolidColorBrush)base.Clone();

    /// <summary>Creates a mutable independent copy of current effective color and opacity values.</summary>
    /// <returns>The copied current-value solid-color brush.</returns>
    public new SolidColorBrush CloneCurrentValue() => (SolidColorBrush)base.CloneCurrentValue();

    /// <inheritdoc/>
#nullable enable annotations
    internal override string ConvertToString(string? format, IFormatProvider? provider)
    {
        var color = Color;
        if (format is null)
        {
            return string.Create(provider, $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");
        }

        var separator = Globalization.NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator == "," ? "; " : ", ";
        var alpha = (color.A / (float)byte.MaxValue).ToString(format, provider);
        var red = ToLinear(color.R).ToString(format, provider);
        var green = ToLinear(color.G).ToString(format, provider);
        var blue = ToLinear(color.B).ToString(format, provider);
        return $"sc# {alpha}{separator}{red}{separator}{green}{separator}{blue}";
    }

#nullable disable annotations

    /// <inheritdoc/>
    internal override bool CanSerializeToString() =>
        !HasAnimatedProperties && Math.Abs(Opacity - 1.0) <= double.Epsilon && (Transform?.Value.IsIdentity ?? true);

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SolidColorBrush();

    /// <summary>Converts a byte sRGB channel into a linear-light scRGB channel for formatted color text.</summary>
    /// <param name="channel">The encoded eight-bit channel.</param>
    /// <returns>The finite linear-light channel value.</returns>
    private static float ToLinear(byte channel)
    {
        var encoded = channel / (float)byte.MaxValue;
        return encoded <= SrgbLinearThreshold
            ? encoded / SrgbLinearDivisor
            : (float)Math.Pow((encoded + SrgbTransferOffset) / SrgbTransferScale, SrgbTransferExponent);
    }
}
