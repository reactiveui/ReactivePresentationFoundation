// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo;

/// <content>Renders primitive script arguments without reflection or executable interpolation.</content>
public sealed partial class ServoBrowserBackend
{
    /// <summary>Creates an invocation of an exact global property name.</summary>
    /// <param name="scriptName">The function property name.</param>
    /// <param name="arguments">The primitive arguments.</param>
    /// <returns>The executable JavaScript.</returns>
    internal static string CreateInvocation(string scriptName, object[] arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scriptName);
        ArgumentNullException.ThrowIfNull(arguments);
        var source = new StringBuilder("globalThis[");
        _ = AppendString(source, scriptName);
        _ = source.Append("](");
        for (var index = 0; index < arguments.Length; ++index)
        {
            if (index > 0)
            {
                _ = source.Append(',');
            }

            _ = AppendPrimitive(source, arguments[index]);
        }

        return source.Append(')').ToString();
    }

    /// <summary>Appends text as a lossless JavaScript string literal.</summary>
    /// <param name="source">The output builder.</param>
    /// <param name="text">The UTF-16 text.</param>
    /// <returns>The builder containing the escaped string literal.</returns>
    private static StringBuilder AppendString(StringBuilder source, string text)
    {
        _ = source.Append('"');
        foreach (var character in text)
        {
            _ = source.Append("\\u").Append(((int)character).ToString("x4", System.Globalization.CultureInfo.InvariantCulture));
        }

        return source.Append('"');
    }

    /// <summary>Appends a supported primitive without reflection.</summary>
    /// <param name="source">The output builder.</param>
    /// <param name="value">The argument value.</param>
    /// <returns>The builder containing the primitive argument.</returns>
    private static StringBuilder AppendPrimitive(StringBuilder source, object? value) => value switch
    {
        null => source.Append("null"),
        string text => AppendString(source, text),
        char character => AppendString(source, character.ToString()),
        bool boolean => AppendBoolean(source, boolean),
        double number => AppendNumber(source, number),
        float number => AppendNumber(source, number),
        byte or sbyte or short or ushort or int or uint or long or ulong or decimal =>
            source.Append(((IFormattable)value).ToString(null, System.Globalization.CultureInfo.InvariantCulture)),
        _ => throw new NotSupportedException("Script arguments must be null, text, Boolean, or numeric primitives; composite and host objects require a native object bridge."),
    };

    /// <summary>Appends a Boolean literal.</summary>
    /// <param name="source">The output builder.</param>
    /// <param name="value">The Boolean value.</param>
    /// <returns>The builder containing the Boolean literal.</returns>
    private static StringBuilder AppendBoolean(StringBuilder source, bool value) => source.Append(value ? "true" : "false");

    /// <summary>Appends a number while preserving nonfinite values.</summary>
    /// <param name="source">The output builder.</param>
    /// <param name="number">The number.</param>
    /// <returns>The builder containing the numeric literal.</returns>
    private static StringBuilder AppendNumber(StringBuilder source, double number)
    {
        if (double.IsNaN(number))
        {
            return source.Append("Number.NaN");
        }

        if (double.IsPositiveInfinity(number))
        {
            return source.Append("Number.POSITIVE_INFINITY");
        }

        return source.Append(double.IsNegativeInfinity(number)
            ? "Number.NEGATIVE_INFINITY"
            : number.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
    }
}
