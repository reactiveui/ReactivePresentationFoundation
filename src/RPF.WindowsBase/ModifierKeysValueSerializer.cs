// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

#nullable disable annotations
/// <summary>Serializes keyboard modifiers through their registered type converter.</summary>
public class ModifierKeysValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) =>
        value is ModifierKeys modifiers && ModifierKeysConverter.IsDefinedModifierKeys(modifiers);

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        TypeDescriptor.GetConverter(typeof(ModifierKeys)).ConvertFromString(value);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        TypeDescriptor.GetConverter(typeof(ModifierKeys)).ConvertToInvariantString(value);
}
#nullable restore annotations
