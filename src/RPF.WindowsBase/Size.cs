// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Represents mutable, nonnegative width and height dimensions or an empty sentinel.</summary>
[Serializable]
[TypeConverter(typeof(SizeConverter))]
[System.Windows.Markup.ValueSerializer(typeof(System.Windows.Converters.SizeValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "WPF Size implements IFormattable only.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Preserve WPF members without added readonly metadata.")]
public struct Size : IFormattable
{
    /// <summary>The stored width, or negative infinity for Empty.</summary>
    private double _width;

    /// <summary>The stored height, or negative infinity for Empty.</summary>
    private double _height;

    /// <summary>Initializes a new instance of the <see cref="Size"/> struct.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public Size(double width, double height)
    {
        if (width < 0 || height < 0)
        {
            throw new ArgumentException("Dimensions cannot be negative.");
        }

        _width = width;
        _height = height;
    }

    /// <summary>Gets the empty size, whose dimensions are negative infinity.</summary>
    public static Size Empty => new() { _width = double.NegativeInfinity, _height = double.NegativeInfinity };

    /// <summary>Gets whether this size is the empty sentinel.</summary>
    public bool IsEmpty => _width < 0;

    /// <summary>Gets or sets the nonnegative width.</summary>
    public double Width
    {
        get => _width;
        set
        {
            ValidateMutation(value);
            _width = value;
        }
    }

    /// <summary>Gets or sets the nonnegative height.</summary>
    public double Height
    {
        get => _height;
        set
        {
            ValidateMutation(value);
            _height = value;
        }
    }

    /// <summary>Compares sizes with NaN-aware component equality.</summary>
    /// <param name="size1">The first size.</param>
    /// <param name="size2">The second size.</param>
    /// <returns>Whether the sizes match.</returns>
    public static bool Equals(Size size1, Size size2) => size1.Equals(size2);

    /// <summary>Parses invariant dimensions or the case-sensitive Empty sentinel.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <returns>The parsed size.</returns>
    public static Size Parse(string source) => Parse(source, CultureInfo.InvariantCulture);

    /// <summary>Compares sizes using IEEE component equality.</summary>
    /// <param name="size1">The first size.</param>
    /// <param name="size2">The second size.</param>
    /// <returns>Whether the dimensions match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF equality operators require exact IEEE equality, including NaN inequality.")]
    public static bool operator ==(Size size1, Size size2) => size1.Width == size2.Width && size1.Height == size2.Height;

    /// <summary>Compares sizes using IEEE component inequality.</summary>
    /// <param name="size1">The first size.</param>
    /// <param name="size2">The second size.</param>
    /// <returns>Whether either dimension differs.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF inequality requires exact IEEE comparison.")]
    public static bool operator !=(Size size1, Size size2) => size1.Width != size2.Width || size1.Height != size2.Height;

    /// <summary>Converts dimensions to point coordinates.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The corresponding point.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without an additional named method.")]
    public static explicit operator Point(Size size) => new(size.Width, size.Height);

    /// <summary>Converts dimensions to displacement components.</summary>
    /// <param name="size">The size.</param>
    /// <returns>The corresponding vector.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA2225", Justification = "WPF exposes this conversion without an additional named method.")]
    public static explicit operator Vector(Size size) => new(size.Width, size.Height);

    /// <summary>Compares sizes with NaN-aware component equality.</summary>
    /// <param name="value">The other size.</param>
    /// <returns>Whether the sizes match.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1473", Justification = "WPF Equals uses exact Double.Equals, including NaN equality.")]
    public bool Equals(Size value) => IsEmpty ? value.IsEmpty : Width.Equals(value.Width) && Height.Equals(value.Height);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF reference parameter name is o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF reference parameter name is o.")]
    public override bool Equals(object o) => o is Size value && Equals(value);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1482", Justification = "WPF mutable size hashing uses its current dimensions.")]
    public override int GetHashCode() => IsEmpty ? 0 : Width.GetHashCode() ^ Height.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => ToString(CultureInfo.CurrentCulture);

    /// <summary>Formats dimensions using the supplied numeric culture.</summary>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The representation.</returns>
    public string ToString(IFormatProvider provider) => Format(null, provider);

    /// <summary>Preserves dimension deconstruction supported by earlier RPF releases.</summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Deconstruct(out double width, out double height) => (width, height) = (Width, Height);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF explicit interface parameter name is provider.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "The canonical WPF explicit interface parameter name is provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => Format(format, provider);

    /// <summary>Parses dimensions using the converter's culture.</summary>
    /// <param name="source">The numeric representation.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The parsed size.</returns>
    internal static Size Parse(string source, IFormatProvider provider)
    {
        var position = 0;
        var token = Vector.ReadToken(source, ref position, ',');
        Size result;
        if (token.SequenceEqual("Empty"))
        {
            result = Empty;
        }
        else
        {
            var width = double.Parse(token, NumberStyles.Float, provider);
            var height = double.Parse(Vector.ReadToken(source, ref position, ','), NumberStyles.Float, provider);
            if (width < 0 || height < 0)
            {
                throw new ArgumentException("Width and Height must be non-negative.");
            }

            result = new(width, height);
        }

        Vector.RequireEnd(source, position);
        return result;
    }

    /// <summary>Formats numeric dimensions or the empty sentinel.</summary>
    /// <param name="format">The numeric format.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The representation.</returns>
    private string Format(string format, IFormatProvider provider) => IsEmpty ? "Empty" : ((IFormattable)new Vector(Width, Height)).ToString(format, provider);

    /// <summary>Checks the sentinel's immutability and the new dimension.</summary>
    /// <param name="value">The proposed dimension.</param>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1208", Justification = "Validate sentinel immutability before the proposed dimension.")]
    private void ValidateMutation(double value)
    {
        if (IsEmpty)
        {
            throw new InvalidOperationException("The empty size cannot be modified.");
        }

        if (value < 0)
        {
            throw new ArgumentException("Dimensions cannot be negative.");
        }
    }
}
