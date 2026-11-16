// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Ink/StrokeCollectionConverter.cs.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Ink;

namespace System.Windows;

#nullable disable annotations

/// <summary>Converts stroke collections to and from base 64 text that holds the Ink Serialized Format.</summary>
public class StrokeCollectionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        text = text.Trim();
        if (text.Length == 0)
        {
            return new StrokeCollection();
        }

        using MemoryStream stream = new(Convert.FromBase64String(text));
        return new StrokeCollection(stream);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is not StrokeCollection strokes)
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        if (destinationType == typeof(string))
        {
            using MemoryStream stream = new();
            strokes.Save(stream, true);
            return Convert.ToBase64String(stream.ToArray());
        }

        if (destinationType != typeof(InstanceDescriptor))
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        var constructor = typeof(StrokeCollection).GetConstructor([typeof(Stream)]);
        MemoryStream saved = new();
        strokes.Save(saved, true);
        saved.Position = 0;
        return new InstanceDescriptor(constructor, new object[] { saved });
    }

    /// <inheritdoc/>
    public override bool GetStandardValuesSupported(ITypeDescriptorContext context) => false;
}

#nullable restore annotations
