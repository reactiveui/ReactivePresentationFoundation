// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Decides which value types a metadata block can store.</summary>
internal static class MetadataValues
{
    /// <summary>The value types of non-XMP blocks.</summary>
    private static readonly HashSet<Type> SupportedTypes =
    [
        typeof(string),
        typeof(byte),
        typeof(sbyte),
        typeof(ushort),
        typeof(short),
        typeof(uint),
        typeof(int),
        typeof(ulong),
        typeof(long),
        typeof(float),
        typeof(double),
        typeof(bool),
        typeof(byte[]),
        typeof(sbyte[]),
        typeof(ushort[]),
        typeof(short[]),
        typeof(uint[]),
        typeof(int[]),
        typeof(ulong[]),
        typeof(long[]),
        typeof(float[]),
        typeof(double[]),
        typeof(string[]),
        typeof(BitmapMetadataBlob),
    ];

    /// <summary>Determines whether a value can be stored.</summary>
    /// <param name="value">The value.</param>
    /// <param name="textOnly">Whether the block is an XMP block, which stores text only.</param>
    /// <returns>Whether the value type is supported.</returns>
    internal static bool IsSupported(object value, bool textOnly) => textOnly ? value is string : SupportedTypes.Contains(value.GetType());
}
