// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Exercises automatic registration of a plain value type that has Parse and no TypeConverter attribute.</summary>
/// <param name="Value">The parsed number.</param>
public readonly record struct ParsedValue(int Value)
{
    /// <summary>Parses the input without relying on TypeConverter attributes.</summary>
    /// <param name="text">The invariant decimal value.</param>
    /// <returns>The parsed value.</returns>
    public static ParsedValue Parse(string text) => new(int.Parse(text, CultureInfo.InvariantCulture));
}
