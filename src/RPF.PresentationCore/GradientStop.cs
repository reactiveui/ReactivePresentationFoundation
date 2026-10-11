// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Animation;

namespace System.Windows.Media;

/// <summary>Describes one color and offset within a gradient brush.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class GradientStop : Animatable, IFormattable
{
    /// <summary>Identifies the color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(GradientStop),
        new(Colors.Transparent));

    /// <summary>Identifies the offset dependency property.</summary>
    public static readonly DependencyProperty OffsetProperty = DependencyProperty.Register(
        nameof(Offset),
        typeof(double),
        typeof(GradientStop),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="GradientStop"/> class with a transparent color at offset zero.</summary>
    public GradientStop()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GradientStop"/> class with the supplied color and offset.</summary>
    /// <param name="color">The stop color.</param>
    /// <param name="offset">The position along the gradient axis.</param>
    public GradientStop(Color color, double offset)
    {
        Color = color;
        Offset = offset;
    }

    /// <summary>Gets or sets the stop color.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty)!;
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Gets or sets the position along the gradient axis.</summary>
    public double Offset
    {
        get => (double)GetValue(OffsetProperty)!;
        set => SetValue(OffsetProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientStop Clone() => (GradientStop)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GradientStop CloneCurrentValue() => (GradientStop)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the stop using the supplied culture.</summary>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The formatted stop.</returns>
    public string ToString(IFormatProvider? provider) => ConvertToString(null, provider);

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ConvertToString(format, formatProvider);

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GradientStop();

    /// <summary>Formats the color and offset with the culture's numeric list separator.</summary>
    /// <param name="format">The optional numeric format.</param>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The formatted stop.</returns>
    private string ConvertToString(string? format, IFormatProvider? provider)
    {
        ReadPreamble();
        var separator = Globalization.NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator == "," ? ";" : ",";
        return string.Create(provider, $"{Color}{separator}{Offset.ToString(format, provider)}");
    }
}
