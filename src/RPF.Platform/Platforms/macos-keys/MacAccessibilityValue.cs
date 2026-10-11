// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;

namespace RPF.Platform.MacOS;

/// <summary>The value of an element as <c>accessibilityValue</c> answers it: nothing, a string or a number.</summary>
/// <param name="Kind">What the value holds.</param>
/// <param name="Text">The string when <paramref name="Kind"/> is <see cref="MacValueKind.Text"/>.</param>
/// <param name="Number">The number when <paramref name="Kind"/> is <see cref="MacValueKind.Number"/>.</param>
[DebuggerDisplay("MacAccessibilityValue: {Kind} {Text} {Number}")]
internal readonly record struct MacAccessibilityValue(MacValueKind Kind, string? Text, double Number)
{
    /// <summary>Gets the value of an element that has none.</summary>
    internal static MacAccessibilityValue None { get; } = new(MacValueKind.None, null, 0);

    /// <summary>Makes a string value.</summary>
    /// <param name="text">The string.</param>
    /// <returns>The value.</returns>
    internal static MacAccessibilityValue OfText(string text) => new(MacValueKind.Text, text, 0);

    /// <summary>Makes a number value.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The value.</returns>
    internal static MacAccessibilityValue OfNumber(double number) => new(MacValueKind.Number, null, number);
}
