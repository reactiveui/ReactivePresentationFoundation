// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media.Converters;

#nullable disable annotations

/// <summary>Serializes transforms that can be represented completely by matrix markup.</summary>
public class TransformValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is Transform transform && transform.CanSerializeToString();

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null ? Transform.Parse(value) : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is Transform transform && transform.CanSerializeToString()
            ? transform.ToString(CultureInfo.GetCultureInfo("en-US"))
            : base.ConvertToString(value, context);
}
