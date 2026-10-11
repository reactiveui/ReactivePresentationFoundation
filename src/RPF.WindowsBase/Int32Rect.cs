// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows;

#nullable disable annotations

/// <summary>Represents a mutable rectangle with integer coordinates and dimensions.</summary>
[System.ComponentModel.TypeConverter(typeof(Int32RectConverter))]
[System.Windows.Markup.ValueSerializer(typeof(Converters.Int32RectValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "Matches the WPF IFormattable contract without adding interfaces.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Canonical WPF Int32Rect declares no readonly method or accessor attributes.")]
public struct Int32Rect : IFormattable
{
    /// <summary>The horizontal coordinate.</summary>
    private int _x;

    /// <summary>The vertical coordinate.</summary>
    private int _y;

    /// <summary>The width.</summary>
    private int _width;

    /// <summary>The height.</summary>
    private int _height;

    /// <summary>Initializes a new instance of the <see cref="Int32Rect"/> struct.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Preserves the explicit canonical WPF value constructor and field initialization.")]
    public Int32Rect(int x, int y, int width, int height)
    {
        _x = x;
        _y = y;
        _width = width;
        _height = height;
    }

    /// <summary>Gets the rectangle with all components zero.</summary>
    public static Int32Rect Empty => default;

    /// <summary>Gets whether every component is zero.</summary>
    public bool IsEmpty => _x == 0 && _y == 0 && _width == 0 && _height == 0;

    /// <summary>Gets whether both dimensions are positive.</summary>
    public bool HasArea => _width > 0 && _height > 0;

    /// <summary>Gets or sets the horizontal coordinate.</summary>
    public int X { get => _x; set => _x = value; }

    /// <summary>Gets or sets the vertical coordinate.</summary>
    public int Y { get => _y; set => _y = value; }

    /// <summary>Gets or sets the width.</summary>
    public int Width { get => _width; set => _width = value; }

    /// <summary>Gets or sets the height.</summary>
    public int Height { get => _height; set => _height = value; }

    /// <summary>Compares every rectangle component.</summary>
    /// <param name="int32Rect1">The first rectangle.</param>
    /// <param name="int32Rect2">The second rectangle.</param>
    /// <returns>Whether the components match.</returns>
    public static bool operator ==(Int32Rect int32Rect1, Int32Rect int32Rect2) =>
        int32Rect1.X == int32Rect2.X && int32Rect1.Y == int32Rect2.Y && int32Rect1.Width == int32Rect2.Width && int32Rect1.Height == int32Rect2.Height;

    /// <summary>Compares every rectangle component for inequality.</summary>
    /// <param name="int32Rect1">The first rectangle.</param>
    /// <param name="int32Rect2">The second rectangle.</param>
    /// <returns>Whether any component differs.</returns>
    public static bool operator !=(Int32Rect int32Rect1, Int32Rect int32Rect2) => !Equals(int32Rect1, int32Rect2);

    /// <summary>Compares rectangle values.</summary>
    /// <param name="int32Rect1">The first rectangle.</param>
    /// <param name="int32Rect2">The second rectangle.</param>
    /// <returns>Whether the components match.</returns>
    public static bool Equals(Int32Rect int32Rect1, Int32Rect int32Rect2) => int32Rect1 == int32Rect2;

    /// <summary>Parses invariant integer rectangle text.</summary>
    /// <param name="source">Four integer components or Empty.</param>
    /// <returns>The parsed rectangle.</returns>
    public static Int32Rect Parse(string source)
    {
        var index = 0;
        var first = Vector.ReadToken(source, ref index, ',');
        var value = first.SequenceEqual("Empty") ? Empty : new Int32Rect(
            int.Parse(first, CultureInfo.InvariantCulture),
            int.Parse(Vector.ReadToken(source, ref index, ','), CultureInfo.InvariantCulture),
            int.Parse(Vector.ReadToken(source, ref index, ','), CultureInfo.InvariantCulture),
            int.Parse(Vector.ReadToken(source, ref index, ','), CultureInfo.InvariantCulture));
        Vector.RequireEnd(source, index);
        return value;
    }

    /// <summary>Compares this rectangle with another value.</summary>
    /// <param name="value">The other rectangle.</param>
    /// <returns>Whether the components match.</returns>
    public bool Equals(Int32Rect value) => Equals(this, value);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF reference parameter name is o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF reference parameter name is o.")]
    public override bool Equals(object o) => o is Int32Rect value && Equals(value);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "WPF mutable rectangle hashing uses its current components.")]
    public override int GetHashCode() => X.GetHashCode() ^ Y.GetHashCode() ^ Width.GetHashCode() ^ Height.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => Format(null, null);

    /// <summary>Formats the rectangle using the supplied numeric culture.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The formatted rectangle.</returns>
    public string ToString(IFormatProvider provider) => Format(null, provider);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF explicit IFormattable names the parameter provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => Format(format, provider);

    /// <summary>Formats four integer components, preserving custom formatter argument order.</summary>
    /// <param name="format">The integer format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The formatted rectangle.</returns>
    private string Format(string format, IFormatProvider provider)
    {
        if (IsEmpty)
        {
            return "Empty";
        }

        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        return string.Format(provider, string.Concat("{1:", format, "}{0}{2:", format, "}{0}{3:", format, "}{0}{4:", format, "}"), separator, _x, _y, _width, _height);
    }
}
