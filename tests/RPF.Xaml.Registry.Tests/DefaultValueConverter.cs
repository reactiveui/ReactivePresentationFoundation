// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Data;

/// <summary>Exercises the registered conversion path independently of dispatcher plans.</summary>
internal static partial class DefaultValueConverter
{
    /// <summary>Converts a value to a nullable target in both binding directions.</summary>
    /// <typeparam name="T">The value type of the target.</typeparam>
    /// <param name="value">The value to convert.</param>
    /// <param name="back">Whether to use the reverse binding direction.</param>
    /// <returns>The converted value or the unset sentinel.</returns>
    internal static object? ConvertNullable<T>(object? value, bool back)
        where T : struct => back
            ? ConvertBack(value, typeof(T?), CultureInfo.InvariantCulture)
            : Convert(value, typeof(T?), CultureInfo.InvariantCulture);
}
