// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Serializes key gestures to and from their text form, such as Ctrl+A.</summary>
public class KeyGestureValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is KeyGesture;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null ? GestureText.ParseKeyGesture(value) : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is KeyGesture gesture
            ? GestureText.FormatKeyGesture(gesture, CultureInfo.InvariantCulture)
            : base.ConvertToString(value, context);
}

#nullable restore annotations
