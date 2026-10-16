// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace SerializerContext;

/// <summary>Implements the application's contextual reference representation.</summary>
/// <param name="prefix">The context's fixed reference prefix.</param>
public class ReferenceSerializer(string prefix) : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string? value, IValueSerializerContext? context) =>
        value?.StartsWith(prefix, StringComparison.Ordinal) == true && int.TryParse(value.AsSpan(prefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

    /// <inheritdoc/>
    public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is ReferenceValue;

    /// <inheritdoc/>
    public override object ConvertFromString(string? value, IValueSerializerContext? context) =>
        CanConvertFromString(value, context) ? new ReferenceValue(int.Parse(value.AsSpan(prefix.Length), CultureInfo.InvariantCulture)) : throw GetConvertFromException(value);

    /// <inheritdoc/>
    public override string ConvertToString(object? value, IValueSerializerContext? context) =>
        value is ReferenceValue reference ? prefix + reference.Id.ToString(CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));
}
