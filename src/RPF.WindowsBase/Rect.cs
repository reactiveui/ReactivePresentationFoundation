// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows;

#nullable disable annotations

/// <summary>Represents mutable, inclusive, axis-aligned bounds or empty bounds.</summary>
[System.ComponentModel.TypeConverter(typeof(RectConverter))]
[System.Windows.Markup.ValueSerializer(typeof(Converters.RectValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "Matches the WPF IFormattable contract without adding interfaces.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1460", Justification = "Canonical WPF Rect declares no readonly method or accessor attributes.")]
public struct Rect : IFormattable
{
    /// <summary>The horizontal position.</summary>
    private double _x;

    /// <summary>The vertical position.</summary>
    private double _y;

    /// <summary>The width or empty sentinel.</summary>
    private double _width;

    /// <summary>The height or empty sentinel.</summary>
    private double _height;

    /// <summary>Initializes a new instance of the <see cref="Rect"/> struct.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public Rect(double x, double y, double width, double height)
    {
        ValidateDimension(width);
        ValidateDimension(height);
        _x = x;
        _y = y;
        _width = width;
        _height = height;
    }

    /// <summary>Initializes a new instance of the <see cref="Rect"/> struct.</summary>
    /// <param name="location">The position.</param>
    /// <param name="size">The dimensions.</param>
    public Rect(Point location, Size size)
    {
        this = size.IsEmpty ? Empty : new(location.X, location.Y, size.Width, size.Height);
    }

    /// <summary>Initializes a new instance of the <see cref="Rect"/> struct.</summary>
    /// <param name="size">The dimensions.</param>
    public Rect(Size size)
        : this(default(Point), size)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="Rect"/> struct.</summary>
    /// <param name="point1">The first point.</param>
    /// <param name="point2">The second point.</param>
    public Rect(Point point1, Point point2)
    {
        _x = Math.Min(point1.X, point2.X);
        _y = Math.Min(point1.Y, point2.Y);
        _width = Math.Max(point1.X, point2.X) - _x;
        _height = Math.Max(point1.Y, point2.Y) - _y;
    }

    /// <summary>Initializes a new instance of the <see cref="Rect"/> struct.</summary>
    /// <param name="point">The starting point.</param>
    /// <param name="vector">The displacement.</param>
    public Rect(Point point, Vector vector)
        : this(point, new Point(point.X + vector.X, point.Y + vector.Y))
    {
    }

    /// <summary>Gets empty bounds.</summary>
    public static Rect Empty => new() { _x = double.PositiveInfinity, _y = double.PositiveInfinity, _width = double.NegativeInfinity, _height = double.NegativeInfinity };

    /// <summary>Gets whether these bounds are empty.</summary>
    public bool IsEmpty => _width < 0;

    /// <summary>Gets or sets the horizontal position.</summary>
    public double X
    {
        get => _x;
        set
        {
            CheckMutable();
            _x = value;
        }
    }

    /// <summary>Gets or sets the vertical position.</summary>
    public double Y
    {
        get => _y;
        set
        {
            CheckMutable();
            _y = value;
        }
    }

    /// <summary>Gets or sets the nonnegative width.</summary>
    public double Width
    {
        get => _width;
        set
        {
            CheckMutable();
            ValidateDimension(value);
            _width = value;
        }
    }

    /// <summary>Gets or sets the nonnegative height.</summary>
    public double Height
    {
        get => _height;
        set
        {
            CheckMutable();
            ValidateDimension(value);
            _height = value;
        }
    }

    /// <summary>Gets or sets the location.</summary>
    public Point Location
    {
        get => new(_x, _y);
        set
        {
            CheckMutable();
            _x = value.X;
            _y = value.Y;
        }
    }

    /// <summary>Gets or sets the dimensions.</summary>
    public Size Size
    {
        get => IsEmpty ? Size.Empty : new(_width, _height);
        set
        {
            if (value.IsEmpty)
            {
                this = Empty;
                return;
            }

            CheckMutable();
            _width = value.Width;
            _height = value.Height;
        }
    }

    /// <summary>Gets the left edge.</summary>
    public double Left => _x;

    /// <summary>Gets the top edge.</summary>
    public double Top => _y;

    /// <summary>Gets the right edge.</summary>
    public double Right => IsEmpty ? double.NegativeInfinity : _x + _width;

    /// <summary>Gets the bottom edge.</summary>
    public double Bottom => IsEmpty ? double.NegativeInfinity : _y + _height;

    /// <summary>Gets the top-left corner.</summary>
    public Point TopLeft => new(Left, Top);

    /// <summary>Gets the top-right corner.</summary>
    public Point TopRight => new(Right, Top);

    /// <summary>Gets the bottom-left corner.</summary>
    public Point BottomLeft => new(Left, Bottom);

    /// <summary>Gets the bottom-right corner.</summary>
    public Point BottomRight => new(Right, Bottom);

    /// <summary>Compares component values using numeric equality.</summary>
    /// <param name="rect1">The first bounds.</param>
    /// <param name="rect2">The second bounds.</param>
    /// <returns>Whether corresponding components compare equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF operators compare exact floating-point components.")]
    public static bool operator ==(Rect rect1, Rect rect2) => rect1._x == rect2._x && rect1._y == rect2._y && rect1._width == rect2._width && rect1._height == rect2._height;

    /// <summary>Compares component values using numeric inequality.</summary>
    /// <param name="rect1">The first bounds.</param>
    /// <param name="rect2">The second bounds.</param>
    /// <returns>Whether any component differs.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "WPF operators compare exact floating-point components.")]
    public static bool operator !=(Rect rect1, Rect rect2) => rect1._x != rect2._x || rect1._y != rect2._y || rect1._width != rect2._width || rect1._height != rect2._height;

    /// <summary>Computes the intersection.</summary>
    /// <param name="rect1">The first bounds.</param>
    /// <param name="rect2">The second bounds.</param>
    /// <returns>The intersection.</returns>
    public static Rect Intersect(Rect rect1, Rect rect2)
    {
        rect1.Intersect(rect2);
        return rect1;
    }

    /// <summary>Computes enclosing bounds.</summary>
    /// <param name="rect1">The first bounds.</param>
    /// <param name="rect2">The second bounds.</param>
    /// <returns>The enclosing bounds.</returns>
    public static Rect Union(Rect rect1, Rect rect2)
    {
        rect1.Union(rect2);
        return rect1;
    }

    /// <summary>Computes bounds enclosing a rectangle and point.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="point">The point.</param>
    /// <returns>The enclosing bounds.</returns>
    public static Rect Union(Rect rect, Point point)
    {
        rect.Union(point);
        return rect;
    }

    /// <summary>Returns displaced bounds.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    /// <returns>The displaced bounds.</returns>
    public static Rect Offset(Rect rect, double offsetX, double offsetY)
    {
        rect.Offset(offsetX, offsetY);
        return rect;
    }

    /// <summary>Returns displaced bounds.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="offsetVector">The displacement.</param>
    /// <returns>The displaced bounds.</returns>
    public static Rect Offset(Rect rect, Vector offsetVector)
    {
        rect.Offset(offsetVector);
        return rect;
    }

    /// <summary>Returns expanded bounds.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="width">The horizontal amount.</param>
    /// <param name="height">The vertical amount.</param>
    /// <returns>The expanded bounds.</returns>
    public static Rect Inflate(Rect rect, double width, double height)
    {
        rect.Inflate(width, height);
        return rect;
    }

    /// <summary>Returns expanded bounds.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="size">The amounts.</param>
    /// <returns>The expanded bounds.</returns>
    public static Rect Inflate(Rect rect, Size size)
    {
        rect.Inflate(size);
        return rect;
    }

    /// <summary>Compares values, treating corresponding NaNs as equal.</summary>
    /// <param name="rect1">The first bounds.</param>
    /// <param name="rect2">The second bounds.</param>
    /// <returns>Whether the values are equal.</returns>
    public static bool Equals(Rect rect1, Rect rect2) => rect1.Equals(rect2);

    /// <summary>Parses invariant bounds or the Empty token.</summary>
    /// <param name="source">The representation.</param>
    /// <returns>The parsed bounds.</returns>
    public static Rect Parse(string source) => Parse(source, CultureInfo.InvariantCulture);

    /// <summary>Computes axis-aligned bounds after an affine transformation.</summary>
    /// <param name="rect">The bounds.</param>
    /// <param name="matrix">The transformation.</param>
    /// <returns>The enclosing transformed bounds.</returns>
    public static Rect Transform(Rect rect, Media.Matrix matrix)
    {
        rect.Transform(matrix);
        return rect;
    }

    /// <summary>Tests inclusive point containment.</summary>
    /// <param name="point">The point.</param>
    /// <returns>Whether the point lies within the bounds.</returns>
    public bool Contains(Point point) => Contains(point.X, point.Y);

    /// <summary>Tests inclusive coordinate containment.</summary>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <returns>Whether the coordinates lie within the bounds.</returns>
    public bool Contains(double x, double y) => !IsEmpty && x >= _x && x - _width <= _x && y >= _y && y - _height <= _y;

    /// <summary>Tests inclusive bounds containment.</summary>
    /// <param name="rect">The bounds.</param>
    /// <returns>Whether all bounds lie within this rectangle.</returns>
    public bool Contains(Rect rect) => !IsEmpty && !rect.IsEmpty && rect.Left >= Left && rect.Top >= Top && rect.Right <= Right && rect.Bottom <= Bottom;

    /// <summary>Tests whether bounds overlap or touch.</summary>
    /// <param name="rect">The other bounds.</param>
    /// <returns>Whether an intersection exists.</returns>
    public bool IntersectsWith(Rect rect) => !IsEmpty && !rect.IsEmpty && rect.Left <= Right && rect.Right >= Left && rect.Top <= Bottom && rect.Bottom >= Top;

    /// <summary>Replaces these bounds with their intersection.</summary>
    /// <param name="rect">The other bounds.</param>
    public void Intersect(Rect rect)
    {
        if (!IntersectsWith(rect))
        {
            this = Empty;
            return;
        }

        var right = Math.Min(Right, rect.Right);
        var bottom = Math.Min(Bottom, rect.Bottom);
        _x = Math.Max(_x, rect.X);
        _y = Math.Max(_y, rect.Y);
        _width = Math.Max(right - _x, 0);
        _height = Math.Max(bottom - _y, 0);
    }

    /// <summary>Expands these bounds to include other bounds.</summary>
    /// <param name="rect">The other bounds.</param>
    public void Union(Rect rect)
    {
        if (IsEmpty)
        {
            this = rect;
            return;
        }

        if (rect.IsEmpty)
        {
            return;
        }

        var right = Math.Max(Right, rect.Right);
        var bottom = Math.Max(Bottom, rect.Bottom);
        _x = Math.Min(_x, rect.X);
        _y = Math.Min(_y, rect.Y);
        _width = double.IsPositiveInfinity(_width) || double.IsPositiveInfinity(rect.Width) ? double.PositiveInfinity : Math.Max(right - _x, 0);
        _height = double.IsPositiveInfinity(_height) || double.IsPositiveInfinity(rect.Height) ? double.PositiveInfinity : Math.Max(bottom - _y, 0);
    }

    /// <summary>Expands these bounds to include a point.</summary>
    /// <param name="point">The point.</param>
    public void Union(Point point) => Union(new Rect(point, point));

    /// <summary>Moves these bounds.</summary>
    /// <param name="offsetX">The horizontal displacement.</param>
    /// <param name="offsetY">The vertical displacement.</param>
    public void Offset(double offsetX, double offsetY)
    {
        CheckMutable();
        _x += offsetX;
        _y += offsetY;
    }

    /// <summary>Moves these bounds.</summary>
    /// <param name="offsetVector">The displacement.</param>
    public void Offset(Vector offsetVector) => Offset(offsetVector.X, offsetVector.Y);

    /// <summary>Expands each edge by the specified amount, or contracts for negative amounts.</summary>
    /// <param name="width">The horizontal amount.</param>
    /// <param name="height">The vertical amount.</param>
    public void Inflate(double width, double height)
    {
        CheckMutable();
        _x -= width;
        _y -= height;
        _width += width;
        _width += width;
        _height += height;
        _height += height;
        if ((_width >= 0 || double.IsNaN(_width)) && (_height >= 0 || double.IsNaN(_height)))
        {
            return;
        }

        this = Empty;
    }

    /// <summary>Expands each edge by the specified dimensions.</summary>
    /// <param name="size">The amounts.</param>
    public void Inflate(Size size) => Inflate(size.Width, size.Height);

    /// <summary>Scales bounds around the origin, maintaining nonnegative dimensions.</summary>
    /// <param name="scaleX">The horizontal factor.</param>
    /// <param name="scaleY">The vertical factor.</param>
    public void Scale(double scaleX, double scaleY)
    {
        if (IsEmpty)
        {
            return;
        }

        _x *= scaleX;
        _y *= scaleY;
        _width *= scaleX;
        _height *= scaleY;
        if (scaleX < 0)
        {
            _x += _width;
            _width = -_width;
        }

        if (scaleY >= 0 || double.IsNaN(scaleY))
        {
            return;
        }

        _y += _height;
        _height = -_height;
    }

    /// <summary>Replaces bounds with the axis-aligned enclosure of their affine image.</summary>
    /// <param name="matrix">The transformation.</param>
    public void Transform(Media.Matrix matrix)
    {
        if (IsEmpty || matrix.IsIdentity)
        {
            return;
        }

        if (matrix.M12 == 0 && matrix.M21 == 0)
        {
            Scale(matrix.M11, matrix.M22);
            Offset(matrix.OffsetX, matrix.OffsetY);
            return;
        }

        var topLeft = matrix.Transform(TopLeft);
        var topRight = matrix.Transform(TopRight);
        var bottomLeft = matrix.Transform(BottomLeft);
        var bottomRight = matrix.Transform(BottomRight);
        this = new(topLeft, topRight);
        Union(bottomLeft);
        Union(bottomRight);
    }

    /// <summary>Compares values, treating corresponding NaNs as equal.</summary>
    /// <param name="value">The other bounds.</param>
    /// <returns>Whether the values are equal.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1473", Justification = "Value equality must preserve exact component and NaN semantics.")]
    public bool Equals(Rect value) => (IsEmpty && value.IsEmpty) || (_x.Equals(value._x) && _y.Equals(value._y) && _width.Equals(value._width) && _height.Equals(value._height));

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "WPF names this argument o.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "WPF names this argument o.")]
    public override bool Equals(object o) => o is Rect rect && Equals(rect);

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1482", Justification = "Mutable value types are copied into collections; hashes describe the copied components.")]
    public override int GetHashCode() => IsEmpty ? 0 : _x.GetHashCode() ^ _y.GetHashCode() ^ _width.GetHashCode() ^ _height.GetHashCode();

    /// <inheritdoc/>
    public override string ToString() => ToString(CultureInfo.CurrentCulture);

    /// <summary>Formats bounds using a culture's list separator.</summary>
    /// <param name="provider">The formatting culture.</param>
    /// <returns>The formatted bounds.</returns>
    public string ToString(IFormatProvider provider) => ((IFormattable)this).ToString(null, provider);

    /// <summary>Extracts components for compatibility with earlier RPF releases.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    public void Deconstruct(out double x, out double y, out double width, out double height)
    {
        x = _x;
        y = _y;
        width = _width;
        height = _height;
    }

    /// <summary>Parses bounds using a converter's culture.</summary>
    /// <param name="source">The representation.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The parsed bounds.</returns>
    internal static Rect Parse(string source, IFormatProvider provider)
    {
        if (source.AsSpan().Trim().SequenceEqual("Empty"))
        {
            return Empty;
        }

        var remaining = source.AsSpan().Trim();
        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        Span<double> components = stackalloc double[4];
        for (var index = 0; index < components.Length; index++)
        {
            components[index] = ReadNumber(ref remaining, separator, provider);
            if (index < components.Length - 1 && !remaining.IsEmpty && remaining[0] == separator)
            {
                remaining = remaining[1..].TrimStart();
            }
        }

        if (!remaining.IsEmpty)
        {
            throw new InvalidOperationException("Unexpected rectangle content.");
        }

        return new(components[0], components[1], components[2], components[3]);
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider formatProvider)
    {
        if (IsEmpty)
        {
            return "Empty";
        }

        var separator = NumberFormatInfo.GetInstance(formatProvider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var template = string.Concat("{0:", format, "}{4}{1:", format, "}{4}{2:", format, "}{4}{3:", format, "}");
        return string.Format(formatProvider, template, _x, _y, _width, _height, separator);
    }

    /// <summary>Consumes one numeric component.</summary>
    /// <param name="remaining">The unconsumed text.</param>
    /// <param name="separator">The list separator.</param>
    /// <param name="provider">The numeric culture.</param>
    /// <returns>The numeric component.</returns>
    private static double ReadNumber(ref ReadOnlySpan<char> remaining, char separator, IFormatProvider provider)
    {
        var end = 0;
        while (end < remaining.Length && remaining[end] != separator && !char.IsWhiteSpace(remaining[end]))
        {
            end++;
        }

        if (end == 0)
        {
            throw new InvalidOperationException("A rectangle requires four numbers.");
        }

        var value = double.Parse(remaining[..end], NumberStyles.Float, provider);
        remaining = remaining[end..].TrimStart();
        return value;
    }

    /// <summary>Rejects negative dimensions.</summary>
    /// <param name="value">The dimension.</param>
    private static void ValidateDimension(double value)
    {
        if (value >= 0 || double.IsNaN(value))
        {
            return;
        }

        throw new ArgumentException("Dimensions cannot be negative.");
    }

    /// <summary>Rejects modification of empty bounds.</summary>
    private void CheckMutable()
    {
        if (!IsEmpty)
        {
            return;
        }

        throw new InvalidOperationException("Empty bounds cannot be modified.");
    }
}
