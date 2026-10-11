// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows;

/// <summary>Describes the mutable radius of each corner of a rectangle.</summary>
[System.ComponentModel.TypeConverter("System.Windows.CornerRadiusConverter, PresentationFramework")]
public struct CornerRadius : IEquatable<CornerRadius>
{
    /// <summary>Stores the four value components.</summary>
    private ValueState _value;

    /// <summary>Initializes a new instance of the <see cref="CornerRadius"/> struct with a uniform radius.</summary>
    /// <param name="uniformRadius">The radius applied to every corner.</param>
    public CornerRadius(double uniformRadius)
        : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CornerRadius"/> struct with independent radii.</summary>
    /// <param name="topLeft">The top-left radius.</param>
    /// <param name="topRight">The top-right radius.</param>
    /// <param name="bottomRight">The bottom-right radius.</param>
    /// <param name="bottomLeft">The bottom-left radius.</param>
    public CornerRadius(double topLeft, double topRight, double bottomRight, double bottomLeft) => _value = new(topLeft, topRight, bottomRight, bottomLeft);

    /// <summary>Gets or sets the top-left radius.</summary>
    public double TopLeft { get => _value.TopLeft; set => _value = _value with { TopLeft = value }; }

    /// <summary>Gets or sets the top-right radius.</summary>
    public double TopRight { get => _value.TopRight; set => _value = _value with { TopRight = value }; }

    /// <summary>Gets or sets the bottom-right radius.</summary>
    public double BottomRight { get => _value.BottomRight; set => _value = _value with { BottomRight = value }; }

    /// <summary>Gets or sets the bottom-left radius.</summary>
    public double BottomLeft { get => _value.BottomLeft; set => _value = _value with { BottomLeft = value }; }

    /// <summary>Compares the component values.</summary>
    /// <param name="cr1">The first value.</param>
    /// <param name="cr2">The second value.</param>
    /// <returns>Whether the component values are equal.</returns>
    public static bool operator ==(CornerRadius cr1, CornerRadius cr2) => cr1.Equals(cr2);

    /// <summary>Compares the component values for inequality.</summary>
    /// <param name="cr1">The first value.</param>
    /// <param name="cr2">The second value.</param>
    /// <returns>Whether the component values differ.</returns>
    public static bool operator !=(CornerRadius cr1, CornerRadius cr2) => !cr1.Equals(cr2);

    /// <summary>Copies the four component values as an additive RPF convenience.</summary>
    /// <param name="TopLeft">The top-left radius.</param>
    /// <param name="TopRight">The top-right radius.</param>
    /// <param name="BottomRight">The bottom-right radius.</param>
    /// <param name="BottomLeft">The bottom-left radius.</param>
    [SuppressMessage("Naming", "SST1313", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    [SuppressMessage("Naming", "SST1484", Justification = "Retains the parameter names of the existing public RPF record Deconstruct method.")]
    public readonly void Deconstruct(out double TopLeft, out double TopRight, out double BottomRight, out double BottomLeft) =>
        _value.Deconstruct(out TopLeft, out TopRight, out BottomRight, out BottomLeft);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "SST1318", Justification = "Pinned WPF 10.0.13 metadata names this IEquatable parameter cornerRadius.")]
    public bool Equals(CornerRadius cornerRadius) => _value.Equals(cornerRadius._value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is CornerRadius cornerRadius && Equals(cornerRadius);

    /// <inheritdoc/>
    [SuppressMessage("Design", "SST1482", Justification = "WPF geometry is a mutable value type; hash collections retain independent copied keys.")]
    public override int GetHashCode() => TopLeft.GetHashCode() ^ TopRight.GetHashCode() ^ BottomLeft.GetHashCode() ^ BottomRight.GetHashCode();

    /// <inheritdoc/>
    [SuppressMessage("Performance", "SST1460", Justification = "Pinned WPF 10.0.13 ToString metadata has no IsReadOnly method attribute.")]
    public override string ToString() => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{TopLeft},{TopRight},{BottomRight},{BottomLeft}");

    /// <summary>Retains the existing RPF component equality during the mutable API change.</summary>
    /// <param name="TopLeft">The top-left value.</param>
    /// <param name="TopRight">The top-right value.</param>
    /// <param name="BottomRight">The bottom-right value.</param>
    /// <param name="BottomLeft">The bottom-left value.</param>
    private readonly record struct ValueState(double TopLeft, double TopRight, double BottomRight, double BottomLeft);
}
