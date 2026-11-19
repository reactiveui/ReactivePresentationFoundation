// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

/// <summary>Describes the mutable thickness of the four sides of a rectangle.</summary>
[System.ComponentModel.TypeConverter("System.Windows.ThicknessConverter, PresentationFramework")]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public struct Thickness : IEquatable<Thickness>
{
    /// <summary>Stores the four value components.</summary>
    private ValueState _value;

    /// <summary>Initializes a new instance of the <see cref="Thickness"/> struct with a uniform length.</summary>
    /// <param name="uniformLength">The length applied to every side.</param>
    public Thickness(double uniformLength)
        : this(uniformLength, uniformLength, uniformLength, uniformLength)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Thickness"/> struct with independent lengths.</summary>
    /// <param name="left">The left length.</param>
    /// <param name="top">The top length.</param>
    /// <param name="right">The right length.</param>
    /// <param name="bottom">The bottom length.</param>
    public Thickness(double left, double top, double right, double bottom) => _value = new(left, top, right, bottom);

    /// <summary>Gets or sets the left length.</summary>
    public double Left { get => _value.Left; set => _value = _value with { Left = value }; }

    /// <summary>Gets or sets the top length.</summary>
    public double Top { get => _value.Top; set => _value = _value with { Top = value }; }

    /// <summary>Gets or sets the right length.</summary>
    public double Right { get => _value.Right; set => _value = _value with { Right = value }; }

    /// <summary>Gets or sets the bottom length.</summary>
    public double Bottom { get => _value.Bottom; set => _value = _value with { Bottom = value }; }

    /// <summary>Compares the component values.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the component values are equal.</returns>
    public static bool operator ==(Thickness t1, Thickness t2) => t1.Equals(t2);

    /// <summary>Compares the component values for inequality.</summary>
    /// <param name="t1">The first value.</param>
    /// <param name="t2">The second value.</param>
    /// <returns>Whether the component values differ.</returns>
    public static bool operator !=(Thickness t1, Thickness t2) => !t1.Equals(t2);

    /// <summary>Copies the four component values as an additive RPF convenience.</summary>
    /// <param name="Left">The left length.</param>
    /// <param name="Top">The top length.</param>
    /// <param name="Right">The right length.</param>
    /// <param name="Bottom">The bottom length.</param>
    [SuppressMessage("Naming", "SST1313", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    [SuppressMessage("Naming", "SST1484", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    public readonly void Deconstruct(out double Left, out double Top, out double Right, out double Bottom) =>
        _value.Deconstruct(out Left, out Top, out Right, out Bottom);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "SST1318", Justification = "Pinned WPF 10.0.13 metadata names this IEquatable parameter thickness.")]
    public bool Equals(Thickness thickness) => _value.Equals(thickness._value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is Thickness thickness && Equals(thickness);

    /// <inheritdoc/>
    [SuppressMessage("Design", "SST1482", Justification = "WPF geometry is a mutable value type; hash collections retain independent copied keys.")]
    public override int GetHashCode() => HashCode.Combine(Left, Top, Right, Bottom);

    /// <inheritdoc/>
    [SuppressMessage("Performance", "SST1460", Justification = "Pinned WPF 10.0.13 ToString metadata has no IsReadOnly method attribute.")]
    public override string ToString() => ThicknessConverter.Format(this, CultureInfo.InvariantCulture);

    /// <summary>Retains the existing RPF component equality and hashing during the mutable API change.</summary>
    /// <param name="Left">The left value.</param>
    /// <param name="Top">The top value.</param>
    /// <param name="Right">The right value.</param>
    /// <param name="Bottom">The bottom value.</param>
    private readonly record struct ValueState(double Left, double Top, double Right, double Bottom);
}
