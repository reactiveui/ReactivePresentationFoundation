// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Shared/MS/Internal/Ink/Native.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the sizes that the Ink Serialized Format fixes independently of the platform.</summary>
internal static class IsfNative
{
    /// <summary>The number of bits in a byte.</summary>
    internal const int BitsPerByte = 8;

    /// <summary>The number of bits in a 16-bit integer.</summary>
    internal const int BitsPerShort = 16;

    /// <summary>The number of bits in a 32-bit integer.</summary>
    internal const int BitsPerInt = 32;

    /// <summary>The number of bits in a 64-bit integer.</summary>
    internal const int BitsPerLong = 64;

    /// <summary>The size of a 32-bit integer in bytes.</summary>
    internal const uint SizeOfInt = 4;

    /// <summary>The size of an unsigned 32-bit integer in bytes.</summary>
    internal const uint SizeOfUInt = 4;

    /// <summary>The size of an unsigned 16-bit integer in bytes.</summary>
    internal const uint SizeOfUShort = 2;

    /// <summary>The size of a byte.</summary>
    internal const uint SizeOfByte = 1;

    /// <summary>The size of a single precision number in bytes.</summary>
    internal const uint SizeOfFloat = 4;

    /// <summary>The size of a double precision number in bytes.</summary>
    internal const uint SizeOfDouble = 8;

    /// <summary>The size of a GUID in bytes.</summary>
    internal const uint SizeOfGuid = 16;

    /// <summary>The size of a decimal number in bytes.</summary>
    internal const uint SizeOfDecimal = 16;
}
