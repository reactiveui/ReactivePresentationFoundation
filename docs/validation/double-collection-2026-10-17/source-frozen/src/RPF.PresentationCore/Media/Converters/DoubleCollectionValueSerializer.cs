// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from dotnet/wpf v10.0.0, copyright (c) .NET Foundation and Contributors.
// The .NET Foundation licenses those portions under the MIT license.
// See validation/Int32CollectionConversionParityV287/Guidance/LICENSE.TXT for that license.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media.Converters;

#nullable disable annotations

/// <summary>Serializes double collections using invariant English text.</summary>
public class DoubleCollectionValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is DoubleCollection;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null ? DoubleCollection.Parse(value) : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is DoubleCollection collection
            ? collection.ConvertToString(null, CultureInfo.GetCultureInfo("en-US"))
            : base.ConvertToString(value, context);
}
