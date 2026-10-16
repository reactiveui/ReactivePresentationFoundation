// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml;

namespace System.Windows.Markup;

#nullable disable annotations
/// <summary>Converts date and time values to invariant serialization text.</summary>
public class DateTimeValueSerializer : ValueSerializer
{
    /// <summary>The stateless serializer used by built-in discovery.</summary>
    internal static readonly DateTimeValueSerializer Instance = new();

    /// <summary>Determines whether a non-null string can be supplied for conversion.</summary>
    /// <param name="value">The string to convert.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>True for a non-null string; conversion validates its contents.</returns>
    public override bool CanConvertFromString(string value, IValueSerializerContext context) => value is not null;

    /// <summary>Determines whether the supplied value is a date and time.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>True for a boxed date and time value.</returns>
    public override bool CanConvertToString(object value, IValueSerializerContext context) => value is DateTime;

    /// <summary>Reads invariant date and time text with roundtrip kind handling.</summary>
    /// <param name="value">The serialization text.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>The parsed date and time value.</returns>
    /// <exception cref="NotSupportedException">The value is null.</exception>
    /// <exception cref="FormatException">The text is not accepted by the XML conversion API.</exception>
    public override object ConvertFromString(string value, IValueSerializerContext context)
    {
        if (value is null)
        {
            throw new NotSupportedException("A null string cannot be converted to a date and time.");
        }

        return XmlConvert.ToDateTime(value, XmlDateTimeSerializationMode.RoundtripKind);
    }

    /// <summary>Writes invariant date and time text with roundtrip kind handling.</summary>
    /// <param name="value">The date and time value.</param>
    /// <param name="context">Optional conversion services.</param>
    /// <returns>The serialization text.</returns>
    /// <exception cref="NotSupportedException">The value is null or is not a date and time.</exception>
    public override string ConvertToString(object value, IValueSerializerContext context)
    {
        if (value is not DateTime date)
        {
            throw new NotSupportedException("Only a date and time value can be converted to date and time text.");
        }

        return XmlConvert.ToString(date, XmlDateTimeSerializationMode.RoundtripKind);
    }
}
#nullable restore annotations
