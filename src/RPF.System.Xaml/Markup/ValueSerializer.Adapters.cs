// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;

namespace System.Xaml.Internal;

/// <summary>Adapts supported conversion without sharing user-owned serializer state.</summary>
internal static partial class ValueSerializerRuntime
{
    /// <summary>Adapts a schema-selected converter for object-reader serializer services.</summary>
    /// <param name="converter">The schema converter, or null when none is available.</param>
    /// <returns>A qualified converter adapter, or null when string round-tripping is unsupported.</returns>
    internal static ValueSerializer? GetConverterSerializer(TypeConverter? converter) => converter is null ? null : AdaptConverter(converter);

    /// <summary>Preserves string identity and null without consulting object formatting.</summary>
    private sealed class StringValueSerializer : ValueSerializer
    {
        /// <summary>The immutable stateless string serializer.</summary>
        internal static readonly StringValueSerializer Instance = new();

        /// <inheritdoc/>
#nullable disable annotations
        public override bool CanConvertFromString(string value, IValueSerializerContext context) => true;

        /// <inheritdoc/>
        public override bool CanConvertToString(object value, IValueSerializerContext context) => value is null or string;

        /// <inheritdoc/>
        public override object ConvertFromString(string value, IValueSerializerContext context) => value;

        /// <inheritdoc/>
        public override string ConvertToString(object value, IValueSerializerContext context) =>
            value is null or string ? (string)value : throw GetConvertToException(value, typeof(string));
#nullable restore annotations
    }

    /// <summary>Uses a declared converter with the caller's context and invariant serialization culture.</summary>
    /// <param name="converter">The already qualified converter.</param>
    private sealed class TypeConverterValueSerializer(TypeConverter converter) : ValueSerializer
    {
        /// <inheritdoc/>
#nullable disable annotations
        public override bool CanConvertFromString(string value, IValueSerializerContext context) => converter.CanConvertFrom(context, typeof(string));

        /// <inheritdoc/>
        public override bool CanConvertToString(object value, IValueSerializerContext context) => converter.CanConvertTo(context, typeof(string));

        /// <inheritdoc/>
        public override object ConvertFromString(string value, IValueSerializerContext context) => converter.ConvertFrom(context, CultureInfo.InvariantCulture, value);

        /// <inheritdoc/>
        public override string ConvertToString(object value, IValueSerializerContext context) =>
            (string)converter.ConvertTo(context, CultureInfo.InvariantCulture, value, typeof(string));
#nullable restore annotations
    }
}
