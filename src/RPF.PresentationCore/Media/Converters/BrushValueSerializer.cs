// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media.Converters;

#nullable disable annotations

/// <summary>Serializes brushes that have a complete scalar WPF representation.</summary>
public class BrushValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) =>
        value is Brush brush && brush.CanSerializeToString();

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null
            ? new BrushConverter().ConvertFrom(context, CultureInfo.GetCultureInfo("en-US"), value)
            : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is Brush brush && brush.CanSerializeToString()
            ? brush.ConvertToString(null, CultureInfo.GetCultureInfo("en-US"))
            : base.ConvertToString(value, context);
}
