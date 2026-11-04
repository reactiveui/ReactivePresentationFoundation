// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides profile-backed color operations.</summary>
public partial struct Color
{
    /// <summary>The number of native channels in an RGB profile.</summary>
    private const int ProfileChannelCount = 3;

    /// <summary>Creates an opaque color using the native values of an ICC profile.</summary>
    /// <param name="values">The three native channel values.</param>
    /// <param name="profileUri">The absolute ICC profile URI.</param>
    /// <returns>The profile-backed color.</returns>
    public static Color FromValues(float[] values, Uri profileUri) => FromAValues(1F, values, profileUri);

    /// <summary>Creates a color using the native values of an ICC profile.</summary>
    /// <param name="a">The alpha channel.</param>
    /// <param name="values">The three native channel values.</param>
    /// <param name="profileUri">The absolute ICC profile URI.</param>
    /// <returns>The profile-backed color.</returns>
    /// <remarks>RGB matrix and curve profiles are supported. Windows uses the system color manager; other platforms use a managed approximation.</remarks>
    public static Color FromAValues(float a, float[] values, Uri profileUri)
    {
        var context = new ColorContext(profileUri);
        var profile = IccMatrixProfile.Parse(context.GetProfileBytes());
        if (values is null || values.Length != ProfileChannelCount)
        {
            throw new ArgumentException("Color context dimensions mismatch.");
        }

        Color result = default;
        result._colorContext = context;
        result._profileTransform = profile;
        result._nativeColorValues = (float[])values.Clone();
        result.ComputeProfileRgb();
        result._linearAlpha = a;
        result._a = unchecked((byte)((ClampScChannel(a) * ChannelScale) + RoundingAdjustment));
        return result;
    }

    /// <summary>Transforms native channels to sRGB using the platform color manager or managed approximation.</summary>
    /// <param name="color">The color containing the profile.</param>
    /// <param name="r">The native red channel.</param>
    /// <param name="g">The native green channel.</param>
    /// <param name="b">The native blue channel.</param>
    /// <returns>The converted sRGB channels.</returns>
    private static (float R, float G, float B) TransformProfile(Color color, float r, float g, float b) =>
        OperatingSystem.IsWindows()
            ? WindowsIccColorTransform.Convert(color._colorContext.GetProfileBytes(), r, g, b)
            : color._profileTransform.ConvertToSrgb(NormalizeProfileChannel(r), NormalizeProfileChannel(g), NormalizeProfileChannel(b));

    /// <summary>Normalizes a channel for the managed profile transform.</summary>
    /// <param name="value">The native channel value.</param>
    /// <returns>A finite value in the supported range.</returns>
    private static float NormalizeProfileChannel(float value) => float.IsNaN(value) ? 0F : Math.Clamp(value, 0F, 1F);

    /// <summary>Adds or subtracts profile colors with matching contexts.</summary>
    /// <param name="first">The first operand.</param>
    /// <param name="second">The second operand.</param>
    /// <param name="subtract">Whether to subtract rather than add.</param>
    /// <returns>The combined color.</returns>
    private static Color CombineProfileColors(Color first, Color second, bool subtract)
    {
        if (first._colorContext is null || second._colorContext is null || first._colorContext != second._colorContext)
        {
            throw new ArgumentException("Color context types mismatch.");
        }

        Color result = default;
        result._colorContext = first._colorContext;
        result._profileTransform = first._profileTransform;
        result._nativeColorValues = new float[ProfileChannelCount];
        for (var i = 0; i < ProfileChannelCount; i++)
        {
            result._nativeColorValues[i] = subtract ? first._nativeColorValues[i] - second._nativeColorValues[i] : first._nativeColorValues[i] + second._nativeColorValues[i];
        }

        result.ComputeProfileRgb();
        result._linearAlpha = ClampScChannel(subtract ? first._linearAlpha - second._linearAlpha : first._linearAlpha + second._linearAlpha);
        result._a = unchecked((byte)((result._linearAlpha * ChannelScale) + RoundingAdjustment));
        return result;
    }

    /// <summary>Multiplies the color's channels by a coefficient.</summary>
    /// <param name="color">The source color.</param>
    /// <param name="coefficient">The scale factor.</param>
    /// <returns>The scaled color.</returns>
    private static Color MultiplyColor(Color color, float coefficient)
    {
        var result = FromScRgb(color._linearAlpha * coefficient, color._linearRed * coefficient, color._linearGreen * coefficient, color._linearBlue * coefficient);
        if (color._colorContext is not null)
        {
            result._colorContext = color._colorContext;
            result._profileTransform = color._profileTransform;
            var converted = TransformProfile(result, result._r / ChannelScale, result._g / ChannelScale, result._b / ChannelScale);
            result._nativeColorValues = [converted.R, converted.G, converted.B];
        }

        return result;
    }

    /// <summary>Compares color channels using the WPF closeness tolerance.</summary>
    /// <param name="first">The first color.</param>
    /// <param name="second">The second color.</param>
    /// <returns>Whether the channels are close.</returns>
    private static bool AreProfileColorsClose(Color first, Color second)
    {
        if (!AreChannelsClose(first._linearAlpha, second._linearAlpha))
        {
            return false;
        }

        if (first._colorContext is null || second._nativeColorValues is null)
        {
            return AreChannelsClose(first._linearRed, second._linearRed) && AreChannelsClose(first._linearGreen, second._linearGreen) && AreChannelsClose(first._linearBlue, second._linearBlue);
        }

        for (var i = 0; i < second._nativeColorValues.Length; i++)
        {
            if (!AreChannelsClose(first._nativeColorValues[i], second._nativeColorValues[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares profile colors with exact IEEE channel equality.</summary>
    /// <param name="first">The first color.</param>
    /// <param name="second">The second color.</param>
    /// <returns>Whether the profile channels are equal.</returns>
    private static bool ProfileColorsEqual(Color first, Color second)
    {
        if (first._colorContext is null || second._colorContext is null || !ProfileChannelsEqual(first._linearAlpha, second._linearAlpha))
        {
            return false;
        }

        for (var i = 0; i < first._nativeColorValues.Length; i++)
        {
            if (!ProfileChannelsEqual(first._nativeColorValues[i], second._nativeColorValues[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Implements exact floating-point operator equality, including NaN behavior.</summary>
    /// <param name="first">The first channel.</param>
    /// <param name="second">The second channel.</param>
    /// <returns>Whether the two channels compare equal.</returns>
    private static bool ProfileChannelsEqual(float first, float second) => !float.IsNaN(first) && first.CompareTo(second) == 0;

    /// <summary>Updates display channels from native profile values.</summary>
    private void ComputeProfileRgb()
    {
        var converted = TransformProfile(this, _nativeColorValues[0], _nativeColorValues[1], _nativeColorValues[2]);
        _linearRed = SRgbToScRgb(unchecked((byte)((converted.R * ChannelScale) + RoundingAdjustment)));
        _linearGreen = SRgbToScRgb(unchecked((byte)((converted.G * ChannelScale) + RoundingAdjustment)));
        _linearBlue = SRgbToScRgb(unchecked((byte)((converted.B * ChannelScale) + RoundingAdjustment)));
        _r = ScRgbToSRgb(_linearRed);
        _g = ScRgbToSRgb(_linearGreen);
        _b = ScRgbToSRgb(_linearBlue);
    }

    /// <summary>Rejects direct RGB channel mutation for a profile-backed color.</summary>
    private readonly void EnsureRgbChannelWritable()
    {
        if (_colorContext is null)
        {
            return;
        }

        throw new InvalidOperationException("Color context must be sRGB or scRGB for this operation.");
    }

    /// <summary>Formats the profile URI and native channels using the supplied culture.</summary>
    /// <param name="provider">The numeric format provider.</param>
    /// <returns>The ContextColor representation.</returns>
    private readonly string FormatProfileColor(IFormatProvider provider)
    {
        var separator = NumberFormatInfo.GetInstance(provider).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';
        var builder = new StringBuilder("ContextColor ");
        _ = builder.Append(_colorContext.ProfileUri.GetComponents(UriComponents.SerializationInfoString, UriFormat.UriEscaped))
            .Append(' ')
            .Append(_linearAlpha.ToString("R", provider));
        foreach (var value in _nativeColorValues)
        {
            _ = builder.Append(separator).Append(value.ToString("R", provider));
        }

        return builder.ToString();
    }
}

#nullable restore annotations
