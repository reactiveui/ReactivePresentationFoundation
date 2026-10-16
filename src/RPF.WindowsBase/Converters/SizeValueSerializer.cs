// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Converters;

#nullable disable annotations
/// <summary>Converts sizes to and from invariant serialization text.</summary>
public class SizeValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is Size;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null ? Size.Parse(value, CultureInfo.InvariantCulture) : throw GetConvertFromException(value);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is Size size ? size.ToString(CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));
}
