// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D.Converters;

#nullable disable annotations

/// <summary>Serializes Vector3DCollection values using invariant English text.</summary>
public class Vector3DCollectionValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is Vector3DCollection;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) =>
        value is not null ? Vector3DCollection.Parse(value) : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) =>
        value is Vector3DCollection collection
            ? collection.ToString(CultureInfo.GetCultureInfo("en-US"))
            : base.ConvertToString(value, context);
}
