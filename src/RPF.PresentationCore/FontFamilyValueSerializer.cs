// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Windows.Markup;

namespace System.Windows.Media;

#nullable disable

/// <summary>Serializer for a FontFamily.</summary>
public class FontFamilyValueSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

    /// <inheritdoc/>
    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (string.IsNullOrEmpty(value))
        {
            throw GetConvertFromException(value);
        }

        return new FontFamily(value);
    }

    /// <inheritdoc/>
    public override bool CanConvertToString(object value, IValueSerializerContext context)
    {
        FontFamily fontFamily = value as FontFamily;
        return !string.IsNullOrEmpty(fontFamily?.Source);
    }

    /// <inheritdoc/>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        FontFamily fontFamily = value as FontFamily;
        if (fontFamily is null || fontFamily.Source is null)
        {
            throw GetConvertToException(value, typeof(string));
        }

        return fontFamily.Source;
    }
}
