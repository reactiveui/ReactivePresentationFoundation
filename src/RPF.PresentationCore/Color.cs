// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Numeric and formatting behavior adapted from dotnet/wpf v10.0.13 Color.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>A mutable color with synchronized sRGB bytes and linear scRGB channels.</summary>
[System.ComponentModel.TypeConverter(typeof(ColorConverter))]
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public partial struct Color : IFormattable, IEquatable<Color>
{
    /// <summary>The opaque alpha and maximum sRGB channel value.</summary>
    private const byte MaximumChannelValue = byte.MaxValue;

    /// <summary>The single-precision scale between byte and normalized channels.</summary>
    private const float ChannelScale = 255.0F;

    /// <summary>The single-precision rounding adjustment used by color factories.</summary>
    private const float RoundingAdjustment = 0.5F;

    /// <summary>The double-precision sRGB threshold for linear conversion.</summary>
    private const double SRgbLinearThreshold = 0.04045;

    /// <summary>The double-precision scRGB threshold for linear conversion.</summary>
    private const double ScRgbLinearThreshold = 0.0031308;

    /// <summary>The single-precision scale for the linear conversion segment.</summary>
    private const float LinearScale = 12.92F;

    /// <summary>The double-precision offset used when converting sRGB to scRGB.</summary>
    private const double SRgbGammaOffset = 0.055;

    /// <summary>The double-precision scale used when converting sRGB to scRGB.</summary>
    private const double SRgbGammaScale = 1.055;

    /// <summary>The single-precision offset used when converting scRGB to sRGB.</summary>
    private const float ScRgbGammaOffset = 0.055F;

    /// <summary>The single-precision scale used when converting scRGB to sRGB.</summary>
    private const float ScRgbGammaScale = 1.055F;

    /// <summary>The double-precision exponent of the sRGB transfer function.</summary>
    private const double GammaExponent = 2.4;

    /// <summary>The round-trip format used for colors created from scRGB channels.</summary>
    private const string ScRgbDefaultFormat = "R";

    /// <summary>The size of the initial hexadecimal formatting buffer.</summary>
    private const int FormattingBufferLength = 128;

    /// <summary>The number of hexadecimal digits in an RGB representation.</summary>
    private const int RgbHexadecimalLength = 6;

    /// <summary>The number of hexadecimal digits in an ARGB representation.</summary>
    private const int ArgbHexadecimalLength = 8;

    /// <summary>The bit offset of alpha in a packed ARGB value.</summary>
    private const int AlphaShift = 24;

    /// <summary>The bit offset of red in a packed ARGB value.</summary>
    private const int RedShift = 16;

    /// <summary>The bit offset of green in a packed ARGB value.</summary>
    private const int GreenShift = 8;

    /// <summary>The single-precision comparison tolerance used by WPF.</summary>
    private const float CloseEpsilon = 1.192092896E-07F;

    /// <summary>The absolute tolerance contribution used by WPF.</summary>
    private const float CloseOffset = 10.0F;

    /// <summary>The sRGB alpha byte.</summary>
    private byte _a;

    /// <summary>The sRGB red byte.</summary>
    private byte _r;

    /// <summary>The sRGB green byte.</summary>
    private byte _g;

    /// <summary>The sRGB blue byte.</summary>
    private byte _b;

    /// <summary>The linear scRGB alpha channel.</summary>
    private float _linearAlpha;

    /// <summary>The linear scRGB red channel.</summary>
    private float _linearRed;

    /// <summary>The linear scRGB green channel.</summary>
    private float _linearGreen;

    /// <summary>The linear scRGB blue channel.</summary>
    private float _linearBlue;

    /// <summary>Whether the color originated in the scRGB factory.</summary>
    private bool _isFromScRgb;

    /// <summary>The ICC profile for a profile-backed color, or null for an ordinary color.</summary>
    private ColorContext _colorContext;

    /// <summary>The privately owned native profile channels, when a profile is present.</summary>
    private float[] _nativeColorValues;

    /// <summary>The parsed, supported matrix and tone curves of a profile-backed color.</summary>
    private IccMatrixProfile _profileTransform;

    /// <summary>Initializes a new instance of the <see cref="Color"/> struct from sRGB bytes.</summary>
    /// <param name="A">The alpha byte.</param>
    /// <param name="R">The red byte.</param>
    /// <param name="G">The green byte.</param>
    /// <param name="B">The blue byte.</param>
    [SuppressMessage("Naming", "SST1313", Justification = "Retained project constructor parameter names preserve existing named source calls.")]
    [SuppressMessage("Naming", "SST1484", Justification = "Retained project constructor parameter names preserve existing named source calls.")]
    public Color(byte A, byte R, byte G, byte B) => this = FromArgb(A, R, G, B);

    /// <summary>Gets or sets the sRGB alpha byte.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public byte A
    {
        get => _a;
        set
        {
            _linearAlpha = value / ChannelScale;
            _a = value;
        }
    }

    /// <summary>Gets the color profile associated with this color.</summary>
    /// <remarks>Only RGB matrix and tone-curve profiles are supported for profile-backed colors.</remarks>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public ColorContext ColorContext => _colorContext;

    /// <summary>Gets or sets the sRGB red byte.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public byte R
    {
        get => _r;
        set
        {
            EnsureRgbChannelWritable();
            _linearRed = SRgbToScRgb(value);
            _r = value;
        }
    }

    /// <summary>Gets or sets the sRGB green byte.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public byte G
    {
        get => _g;
        set
        {
            EnsureRgbChannelWritable();
            _linearGreen = SRgbToScRgb(value);
            _g = value;
        }
    }

    /// <summary>Gets or sets the sRGB blue byte.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public byte B
    {
        get => _b;
        set
        {
            EnsureRgbChannelWritable();
            _linearBlue = SRgbToScRgb(value);
            _b = value;
        }
    }

    /// <summary>Gets or sets the linear scRGB alpha channel.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public float ScA
    {
        get => _linearAlpha;
        set
        {
            _linearAlpha = value;
            _a = ConvertScAlphaToByte(value);
        }
    }

    /// <summary>Gets or sets the linear scRGB red channel.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public float ScR
    {
        get => _linearRed;
        set
        {
            EnsureRgbChannelWritable();
            _linearRed = value;
            _r = ScRgbToSRgb(value);
        }
    }

    /// <summary>Gets or sets the linear scRGB green channel.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public float ScG
    {
        get => _linearGreen;
        set
        {
            EnsureRgbChannelWritable();
            _linearGreen = value;
            _g = ScRgbToSRgb(value);
        }
    }

    /// <summary>Gets or sets the linear scRGB blue channel.</summary>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color accessor metadata without an added IsReadOnlyAttribute.")]
    public float ScB
    {
        get => _linearBlue;
        set
        {
            EnsureRgbChannelWritable();
            _linearBlue = value;
            _b = ScRgbToSRgb(value);
        }
    }

    /// <summary>Adds each pair of linear color channels.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>The color retaining the unbounded linear sums.</returns>
    public static Color operator +(Color color1, Color color2) => color1._colorContext is not null || color2._colorContext is not null
        ? CombineProfileColors(color1, color2, subtract: false)
        : FromScRgb(
        color1._linearAlpha + color2._linearAlpha,
        color1._linearRed + color2._linearRed,
        color1._linearGreen + color2._linearGreen,
        color1._linearBlue + color2._linearBlue);

    /// <summary>Subtracts the second color's linear channels from the first.</summary>
    /// <param name="color1">The minuend.</param>
    /// <param name="color2">The subtrahend.</param>
    /// <returns>The color retaining the unbounded linear differences.</returns>
    public static Color operator -(Color color1, Color color2) => color1._colorContext is not null || color2._colorContext is not null
        ? CombineProfileColors(color1, color2, subtract: true)
        : FromScRgb(
        color1._linearAlpha - color2._linearAlpha,
        color1._linearRed - color2._linearRed,
        color1._linearGreen - color2._linearGreen,
        color1._linearBlue - color2._linearBlue);

    /// <summary>Multiplies each linear channel, including alpha, by a coefficient.</summary>
    /// <param name="color">The color.</param>
    /// <param name="coefficient">The coefficient.</param>
    /// <returns>The color retaining the unbounded linear products.</returns>
    public static Color operator *(Color color, float coefficient) => MultiplyColor(color, coefficient);

    /// <summary>Compares the linear channels using WPF's single-precision tolerance.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>Whether every linear channel is close.</returns>
    /// <remarks>NaN never compares close; signed zeros and matching infinities compare close.</remarks>
    public static bool AreClose(Color color1, Color color2) => AreProfileColorsClose(color1, color2);

    /// <summary>Adds each pair of linear color channels.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>The color retaining the unbounded linear sums.</returns>
    public static Color Add(Color color1, Color color2) => color1 + color2;

    /// <summary>Subtracts the second color's linear channels from the first.</summary>
    /// <param name="color1">The minuend.</param>
    /// <param name="color2">The subtrahend.</param>
    /// <returns>The color retaining the unbounded linear differences.</returns>
    public static Color Subtract(Color color1, Color color2) => color1 - color2;

    /// <summary>Multiplies each linear channel, including alpha, by a coefficient.</summary>
    /// <param name="color">The color.</param>
    /// <param name="coefficient">The coefficient.</param>
    /// <returns>The color retaining the unbounded linear products.</returns>
    public static Color Multiply(Color color, float coefficient) => color * coefficient;

    /// <summary>Tests exact scRGB channel equality, treating NaN as unequal.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>Whether all four linear channels compare equal.</returns>
    [SuppressMessage("Reliability", "SST1473", Justification = "Pinned WPF v10.0.13 Color compares scRGB floats exactly and treats NaN as unequal.")]
    public static bool operator ==(Color color1, Color color2)
    {
        if (color1._colorContext is not null || color2._colorContext is not null)
        {
            return ProfileColorsEqual(color1, color2);
        }

        if (color1._linearRed != color2._linearRed)
        {
            return false;
        }

        if (color1._linearGreen != color2._linearGreen)
        {
            return false;
        }

        if (color1._linearBlue != color2._linearBlue)
        {
            return false;
        }

        return color1._linearAlpha == color2._linearAlpha;
    }

    /// <summary>Tests whether any scRGB channel compares unequal.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>Whether exact channel equality fails.</returns>
    public static bool operator !=(Color color1, Color color2) => !Equals(color1, color2);

    /// <summary>Creates a color from alpha and sRGB channel bytes.</summary>
    /// <param name="a">The alpha byte.</param>
    /// <param name="r">The red byte.</param>
    /// <param name="g">The green byte.</param>
    /// <param name="b">The blue byte.</param>
    /// <returns>The color with synchronized byte and linear channels.</returns>
    public static Color FromArgb(byte a, byte r, byte g, byte b)
    {
        Color color = default;
        color._linearAlpha = a / ChannelScale;
        color._linearRed = SRgbToScRgb(r);
        color._linearGreen = SRgbToScRgb(g);
        color._linearBlue = SRgbToScRgb(b);
        color._a = a;
        color._r = ScRgbToSRgb(color._linearRed);
        color._g = ScRgbToSRgb(color._linearGreen);
        color._b = ScRgbToSRgb(color._linearBlue);
        return color;
    }

    /// <summary>Creates an opaque color from sRGB channel bytes.</summary>
    /// <param name="r">The red byte.</param>
    /// <param name="g">The green byte.</param>
    /// <param name="b">The blue byte.</param>
    /// <returns>The opaque color.</returns>
    public static Color FromRgb(byte r, byte g, byte b) => FromArgb(MaximumChannelValue, r, g, b);

    /// <summary>Creates a color from linear scRGB channels.</summary>
    /// <param name="a">The unbounded linear alpha channel.</param>
    /// <param name="r">The unbounded linear red channel.</param>
    /// <param name="g">The unbounded linear green channel.</param>
    /// <param name="b">The unbounded linear blue channel.</param>
    /// <returns>The color retaining its input channels and scRGB formatting provenance.</returns>
    public static Color FromScRgb(float a, float r, float g, float b)
    {
        Color color = default;
        color._linearAlpha = a;
        color._linearRed = r;
        color._linearGreen = g;
        color._linearBlue = b;
        if (a < 0.0F)
        {
            a = 0.0F;
        }
        else if (a > 1.0F)
        {
            a = 1.0F;
        }

        color._a = unchecked((byte)((a * ChannelScale) + RoundingAdjustment));
        color._r = ScRgbToSRgb(r);
        color._g = ScRgbToSRgb(g);
        color._b = ScRgbToSRgb(b);
        color._isFromScRgb = true;
        return color;
    }

    /// <summary>Tests two colors using exact linear channel comparisons.</summary>
    /// <param name="color1">The first color.</param>
    /// <param name="color2">The second color.</param>
    /// <returns>Whether the colors compare equal.</returns>
    public static bool Equals(Color color1, Color color2) => color1 == color2;

    /// <summary>Parses a named color or an RGB or ARGB hexadecimal representation.</summary>
    /// <param name="value">The named color or hexadecimal representation.</param>
    /// <returns>The parsed color.</returns>
    public static Color Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (!value.StartsWith('#'))
        {
            return GeneratedNamedColor.TryParse(value, out var named)
                ? named
                : throw new NotSupportedException($"Color '{value}' is not supported. Use #RRGGBB or #AARRGGBB.");
        }

        var hex = value.AsSpan(1);
        var number = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return hex.Length switch
        {
            RgbHexadecimalLength => new(MaximumChannelValue, (byte)(number >> RedShift), (byte)(number >> GreenShift), (byte)number),
            ArgbHexadecimalLength => new((byte)(number >> AlphaShift), (byte)(number >> RedShift), (byte)(number >> GreenShift), (byte)number),
            _ => throw new FormatException("Use #RRGGBB or #AARRGGBB."),
        };
    }

    /// <summary>Clamps the linear channels and refreshes the synchronized sRGB bytes.</summary>
    public void Clamp()
    {
        _linearRed = ClampScChannel(_linearRed);
        _linearGreen = ClampScChannel(_linearGreen);
        _linearBlue = ClampScChannel(_linearBlue);
        _linearAlpha = ClampScChannel(_linearAlpha);
        _a = unchecked((byte)(_linearAlpha * ChannelScale));
        _r = ScRgbToSRgb(_linearRed);
        _g = ScRgbToSRgb(_linearGreen);
        _b = ScRgbToSRgb(_linearBlue);
    }

    /// <summary>Gets a copy of the native channels of a profile-backed color.</summary>
    /// <returns>The native channel values.</returns>
    /// <exception cref="InvalidOperationException">The color has no profile.</exception>
    /// <remarks>The returned array is independent of the color's stored channels.</remarks>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color method metadata without an added IsReadOnlyAttribute.")]
    public float[] GetNativeColorValues() => _nativeColorValues is null
        ? throw new InvalidOperationException("Color context is null.")
        : (float[])_nativeColorValues.Clone();

    /// <summary>Tests this color against another color using exact linear channels.</summary>
    /// <param name="color">The other color.</param>
    /// <returns>Whether the colors compare equal.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    [SuppressMessage("Style", "SST1318", Justification = "Pinned WPF v10.0.13 Color names its typed equality parameter color.")]
    public bool Equals(Color color) => this == color;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Pinned WPF v10.0.13 Color names its object equality parameter o.")]
    [SuppressMessage("Style", "SST1318", Justification = "Pinned WPF v10.0.13 Color names its object equality parameter o.")]
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    public override bool Equals(object o) => o is Color color && this == color;

    /// <inheritdoc/>
    [SuppressMessage("Reliability", "SST1482", Justification = "Pinned WPF v10.0.13 Color hashes its mutable scRGB channel values with XOR.")]
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    public override int GetHashCode() => _linearAlpha.GetHashCode() ^ _linearRed.GetHashCode() ^ _linearGreen.GetHashCode() ^ _linearBlue.GetHashCode();

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    public override string ToString() => ConvertToString(_isFromScRgb ? ScRgbDefaultFormat : null, null);

    /// <summary>Formats this color using its construction provenance and the requested provider.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The hexadecimal or linear channel representation.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    public string ToString(IFormatProvider provider) => ConvertToString(_isFromScRgb ? ScRgbDefaultFormat : null, provider);

    /// <summary>Copies the sRGB channel bytes into separate output values.</summary>
    /// <param name="A">Receives the alpha byte.</param>
    /// <param name="R">Receives the red byte.</param>
    /// <param name="G">Receives the green byte.</param>
    /// <param name="B">Receives the blue byte.</param>
    [SuppressMessage("Naming", "SST1313", Justification = "Retained project Deconstruct parameter names preserve existing named source calls.")]
    [SuppressMessage("Style", "SST1460", Justification = "Preserve the retained project Deconstruct method metadata without an added IsReadOnlyAttribute.")]
    public void Deconstruct(out byte A, out byte R, out byte G, out byte B)
    {
        A = _a;
        R = _r;
        G = _g;
        B = _b;
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    [SuppressMessage("Style", "SST1318", Justification = "Pinned WPF v10.0.13 Color names its explicit IFormattable provider parameter provider.")]
    string IFormattable.ToString(string format, IFormatProvider provider) => ConvertToString(format, provider);

    /// <summary>Applies the pinned FloatUtil.AreClose operation sequence.</summary>
    /// <param name="a">The first channel.</param>
    /// <param name="b">The second channel.</param>
    /// <returns>Whether the channels compare equal or fall strictly within tolerance.</returns>
    /// <remarks>Signed zeros and equal infinities compare close; NaN never compares close.</remarks>
    [SuppressMessage("Reliability", "SST1473", Justification = "Pinned WPF FloatUtil accepts exact equality first, including same-sign infinities.")]
    private static bool AreChannelsClose(float a, float b)
    {
        if (a == b)
        {
            return true;
        }

        var epsilon = (Math.Abs(a) + Math.Abs(b) + CloseOffset) * CloseEpsilon;
        var delta = a - b;
        return -epsilon < delta && epsilon > delta;
    }

    /// <summary>Clamps a linear channel while preserving NaN and signed zero behavior.</summary>
    /// <param name="value">The channel value.</param>
    /// <returns>The channel constrained to zero through one, or its original NaN.</returns>
    private static float ClampScChannel(float value)
    {
        if (value < 0)
        {
            return 0;
        }

        return value > 1.0F ? 1.0F : value;
    }

    /// <summary>Converts linear alpha to its byte representation without rounding.</summary>
    /// <param name="value">The linear alpha channel.</param>
    /// <returns>The clamped and truncated alpha byte.</returns>
    private static byte ConvertScAlphaToByte(float value)
    {
        if (value < 0.0F)
        {
            return 0;
        }

        return value > 1.0F ? MaximumChannelValue : unchecked((byte)(value * ChannelScale));
    }

    /// <summary>Converts an sRGB byte to a linear scRGB channel.</summary>
    /// <param name="bval">The encoded sRGB byte.</param>
    /// <returns>The corresponding linear channel.</returns>
    private static float SRgbToScRgb(byte bval)
    {
        var val = bval / ChannelScale;
        if (!(val > 0.0))
        {
            return 0.0F;
        }

        if (val <= SRgbLinearThreshold)
        {
            return val / LinearScale;
        }

        return val < 1.0F ? (float)Math.Pow((val + SRgbGammaOffset) / SRgbGammaScale, GammaExponent) : 1.0F;
    }

    /// <summary>Converts a linear scRGB channel to an sRGB byte.</summary>
    /// <param name="val">The linear scRGB channel.</param>
    /// <returns>The encoded byte, with NaN mapped to zero.</returns>
    private static byte ScRgbToSRgb(float val)
    {
        if (!(val > 0.0))
        {
            return 0;
        }

        if (val <= ScRgbLinearThreshold)
        {
            return unchecked((byte)((ChannelScale * val * LinearScale) + RoundingAdjustment));
        }

        return val < 1.0
            ? unchecked((byte)((ChannelScale * ((ScRgbGammaScale * (float)Math.Pow(val, 1.0 / GammaExponent)) - ScRgbGammaOffset)) + RoundingAdjustment))
            : MaximumChannelValue;
    }

    /// <summary>Formats hexadecimal bytes or linear channels using the requested format.</summary>
    /// <param name="format">The numeric format, or null to format hexadecimal bytes.</param>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The formatted color.</returns>
    [SuppressMessage("Style", "SST1460", Justification = "Preserve pinned WPF v10.0.13 Color instance method metadata without an added IsReadOnlyAttribute.")]
    private string ConvertToString(string format, IFormatProvider provider)
    {
        if (_colorContext is not null)
        {
            return FormatProfileColor(provider);
        }

        if (format is null)
        {
            return string.Create(provider, stackalloc char[FormattingBufferLength], $"#{_a:X2}{_r:X2}{_g:X2}{_b:X2}");
        }

        var numberFormat = NumberFormatInfo.GetInstance(provider);
        var separator = numberFormat.NumberDecimalSeparator.Length > 0 && numberFormat.NumberDecimalSeparator[0] == ',' ? ';' : ',';
        return string.Format(provider, $"sc#{{1:{format}}}{{0}} {{2:{format}}}{{0}} {{3:{format}}}{{0}} {{4:{format}}}", separator, _linearAlpha, _linearRed, _linearGreen, _linearBlue);
    }
}
