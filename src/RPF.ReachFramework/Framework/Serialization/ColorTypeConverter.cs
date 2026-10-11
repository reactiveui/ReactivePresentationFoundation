// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/ColorTypeConverter.cs.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Converts a <see cref="Color"/> to the text fixed page markup uses for it. A color with a color profile adds the profile to the package.</summary>
public class ColorTypeConverter : ExpandableObjectConverter
{
    /// <summary>The prefix of a color written in scRGB.</summary>
    private const string ScRgbPrefix = "sc#";

    /// <summary>Writes a color profile into the package that is being serialized and returns its URI.</summary>
    /// <param name="context">A provider of the <see cref="XpsSerializationManager"/> that is serializing; null returns the URI of the profile itself.</param>
    /// <param name="colorContext">The color profile.</param>
    /// <returns>The escaped URI of the profile part.</returns>
    /// <exception cref="XpsSerializationException">The context provides no serialization manager.</exception>
    public static string SerializeColorContext(IServiceProvider context, ColorContext colorContext)
    {
        ArgumentNullException.ThrowIfNull(colorContext);
        return XpsColorContextWriter.EscapedText(
            context is null ? colorContext.ProfileUri : XpsSerializationManager.From(context).ColorContexts.GetUri(colorContext));
    }

    /// <summary>Determines whether a value of a type can be converted to a color.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>True for <see cref="string"/>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <summary>Determines whether a color can be converted to a type.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>True for <see cref="string"/>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string);

    /// <summary>Converts markup text to a color.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="culture">The culture; color text is culture-invariant.</param>
    /// <param name="value">The text of the color.</param>
    /// <returns>The color.</returns>
    /// <exception cref="NotSupportedException">The value is not a string.</exception>
    /// <exception cref="FormatException">The text is not a color.</exception>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value is string text ? ColorConverter.ConvertFromString(text) : throw new NotSupportedException(XpsSerializationMessages.ConvertFromNotSupported);
    }

    /// <summary>Converts a color to its markup text.</summary>
    /// <param name="context">A provider of the serialization manager, which a color with a color profile writes its profile through.</param>
    /// <param name="culture">The culture of the numbers.</param>
    /// <param name="value">The color.</param>
    /// <param name="destinationType">The type to convert to, which must be <see cref="string"/>.</param>
    /// <returns><c>#AARRGGBB</c>, the <c>sc#</c> form of a color given in scRGB, or the <c>ContextColor</c> form of a color with a profile.</returns>
    /// <exception cref="NotSupportedException">The destination type is not a string.</exception>
    /// <exception cref="ArgumentException">The value is not a color.</exception>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType != typeof(string))
        {
            throw new NotSupportedException(XpsSerializationMessages.ConvertToNotSupported);
        }

        if (value is not Color color)
        {
            throw new ArgumentException(XpsSerializationMessages.MustBeOfType(nameof(value), nameof(Color)), nameof(value));
        }

        if (color.ColorContext is { } colorContext)
        {
            return XpsColorContextWriter.ContextColorText(color, SerializeColorContext(context, colorContext), culture);
        }

        var text = color.ToString(culture);

        // An scRGB value in exponent notation is not valid markup; fixed notation is.
        return text.StartsWith(ScRgbPrefix, StringComparison.Ordinal) && text.Contains('E', StringComparison.Ordinal) ? ((IFormattable)color).ToString("F", culture) : text;
    }
}
