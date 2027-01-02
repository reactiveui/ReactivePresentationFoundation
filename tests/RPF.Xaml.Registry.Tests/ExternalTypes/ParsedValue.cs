// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace NullableRegistration.ExternalTypes;

/// <summary>A value discoverable only through its public Parse method.</summary>
/// <param name="Value">The parsed number.</param>
public readonly record struct ParsedValue(int Value)
{
    /// <summary>Parses a value using the binding culture.</summary>
    /// <param name="text">The input value.</param>
    /// <param name="provider">The culture.</param>
    /// <returns>The parsed value.</returns>
    public static ParsedValue Parse(string text, IFormatProvider provider) => new(int.Parse(text, provider));
}
