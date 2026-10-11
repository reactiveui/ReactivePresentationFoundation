// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;

namespace SerializerDirect;

/// <summary>Serializes distances with culture-independent roundtrip numbers.</summary>
public class DistanceSerializer : ValueSerializer
{
    /// <inheritdoc/>
    public override bool CanConvertFromString(string? value, IValueSerializerContext? context) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _);

    /// <inheritdoc/>
    public override bool CanConvertToString(object? value, IValueSerializerContext? context) => value is Distance;

    /// <inheritdoc/>
    public override object ConvertFromString(string? value, IValueSerializerContext? context) =>
        new Distance(double.Parse(value ?? throw new FormatException("A distance requires a number."), CultureInfo.InvariantCulture));

    /// <inheritdoc/>
    public override string ConvertToString(object? value, IValueSerializerContext? context) =>
        value is Distance distance ? distance.Meters.ToString("R", CultureInfo.InvariantCulture) : throw GetConvertToException(value, typeof(string));
}
