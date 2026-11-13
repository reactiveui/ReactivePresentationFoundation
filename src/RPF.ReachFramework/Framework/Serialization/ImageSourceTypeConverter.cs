// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/ImageSourceTypeConverter.cs.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media.Imaging;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Converts a <see cref="BitmapSource"/> to the URI of the image part it is written to in the package that is being serialized.</summary>
public class ImageSourceTypeConverter : ExpandableObjectConverter
{
    /// <summary>Determines whether a value of a type can be converted to a bitmap.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>True for <see cref="Uri"/>, as in WPF, although <see cref="ConvertFrom"/> refuses every value.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(Uri);

    /// <summary>Determines whether a bitmap can be converted to a type.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>True for <see cref="Uri"/>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(Uri);

    /// <summary>Refuses every value: a part URI does not hold enough to restore a bitmap.</summary>
    /// <param name="context">The context.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="value">The value to convert.</param>
    /// <returns>Nothing; the method always throws.</returns>
    /// <exception cref="NotSupportedException">Always, for a value that is not null.</exception>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        throw new NotSupportedException(XpsSerializationMessages.ConvertFromNotSupported);
    }

    /// <summary>Writes a bitmap as an image part, unless the document already holds it, relates the current page to the part and returns its URI.</summary>
    /// <param name="context">A provider of the <see cref="XpsSerializationManager"/> that is serializing.</param>
    /// <param name="culture">The culture; it is not used.</param>
    /// <param name="value">The bitmap.</param>
    /// <param name="destinationType">The type to convert to, which must be <see cref="Uri"/>.</param>
    /// <returns>The part name of the image.</returns>
    /// <exception cref="NotSupportedException">The destination type is not a URI.</exception>
    /// <exception cref="ArgumentException">The value is not a bitmap.</exception>
    /// <exception cref="XpsSerializationException">The context provides no serialization manager.</exception>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (destinationType != typeof(Uri))
        {
            throw new NotSupportedException(XpsSerializationMessages.ConvertToNotSupported);
        }

        return value is BitmapSource bitmap
            ? XpsSerializationManager.From(context).Images.GetUri(bitmap)
            : throw new ArgumentException(XpsSerializationMessages.MustBeOfType(nameof(value), nameof(BitmapSource)), nameof(value));
    }
}
