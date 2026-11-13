// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

/// <summary>Maps Print Schema keyword names to the values of an enumeration.</summary>
/// <typeparam name="T">The enumeration, whose first value stands for an unknown or unspecified keyword.</typeparam>
internal static class PrintSchemaEnum<T>
    where T : struct, Enum
{
    /// <summary>The names of the enumeration, in value order.</summary>
    private static readonly string[] Names = Enum.GetNames<T>();

    /// <summary>The values of the enumeration, in value order.</summary>
    private static readonly T[] Values = Enum.GetValues<T>();

    /// <summary>Finds the value whose name equals a keyword.</summary>
    /// <param name="keyword">The local name of the keyword.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>Whether the keyword names a value other than the first one, which never matches.</returns>
    internal static bool TryGetValue(string? keyword, out T value)
    {
        for (var i = 1; i < Names.Length; i++)
        {
            if (Names[i] == keyword)
            {
                value = Values[i];
                return true;
            }
        }

        value = default;
        return false;
    }
}
