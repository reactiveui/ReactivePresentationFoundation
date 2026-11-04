// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Supplies a nonprimitive conversion type whose converter and Parse method differ observably.</summary>
/// <param name="text">The converted value.</param>
[TypeConverter(typeof(ConvertedValueConverter))]
public sealed class ConvertedValue(string text)
{
    /// <summary>Gets the converted value.</summary>
    public string Text { get; } = text;

    /// <summary>Provides a public parsing method preserved by converter registration.</summary>
    /// <param name="text">The original value.</param>
    /// <returns>The parsed value.</returns>
    public static ConvertedValue Parse(string text) => new($"parse:{text}");
}
