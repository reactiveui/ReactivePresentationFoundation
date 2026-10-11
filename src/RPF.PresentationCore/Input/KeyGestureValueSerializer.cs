// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Command/KeyGestureValueSerializer.cs.
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Serializes key gestures to and from their text form, such as Ctrl+A.</summary>
public class KeyGestureValueSerializer : ValueSerializer
{
    /// <summary>Converts the text form of a key gesture.</summary>
    private static readonly KeyGestureConverter Converter = new();

    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) =>
        value is KeyGesture gesture && ModifierKeysConverter.IsDefinedModifierKeys(gesture.Modifiers) && KeyGestureConverter.IsDefinedKey(gesture.Key);

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) => Converter.ConvertFromString(value);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) => Converter.ConvertToInvariantString(value);
}

#nullable restore annotations
