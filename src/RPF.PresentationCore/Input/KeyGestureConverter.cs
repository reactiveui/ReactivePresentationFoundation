// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts key gestures to and from their text form, such as Ctrl+A.</summary>
public class KeyGestureConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) =>
        value is string text ? GestureText.ParseKeyGesture(text) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        destinationType == typeof(string) && value is KeyGesture gesture
            ? GestureText.FormatKeyGesture(gesture, culture ?? CultureInfo.InvariantCulture)
            : base.ConvertTo(context, culture, value, destinationType);
}

#nullable restore annotations
