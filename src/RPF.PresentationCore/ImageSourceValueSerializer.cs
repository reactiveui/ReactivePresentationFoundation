// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Serializes image URI references for markup.</summary>
public class ImageSourceValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is ImageSource source && source.CanSerializeImage();

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context) => !string.IsNullOrEmpty(value)
        ? ImageSourceConverter.LoadUri(value, context)
        : base.ConvertFromString(value, context);

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context) => value is ImageSource source
        ? source.ToString(CultureInfo.GetCultureInfo("en-US"))
        : base.ConvertToString(value, context);
}
