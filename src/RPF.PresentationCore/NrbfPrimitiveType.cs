// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Nrbf;

/// <summary>The primitive types of the .NET remoting binary format.</summary>
internal enum NrbfPrimitiveType
{
    /// <summary>No primitive.</summary>
    None = 0,

    /// <summary>A boolean.</summary>
    Boolean = 1,

    /// <summary>A byte.</summary>
    Byte = 2,

    /// <summary>A character.</summary>
    Char = 3,

    /// <summary>A decimal number, written as text.</summary>
    Decimal = 5,

    /// <summary>A 64 bit floating point number.</summary>
    Double = 6,

    /// <summary>A 16 bit integer.</summary>
    Int16 = 7,

    /// <summary>A 32 bit integer.</summary>
    Int32 = 8,

    /// <summary>A 64 bit integer.</summary>
    Int64 = 9,

    /// <summary>A signed byte.</summary>
    SByte = 10,

    /// <summary>A 32 bit floating point number.</summary>
    Single = 11,

    /// <summary>A time span, written as ticks.</summary>
    TimeSpan = 12,

    /// <summary>A date and time.</summary>
    DateTime = 13,

    /// <summary>An unsigned 16 bit integer.</summary>
    UInt16 = 14,

    /// <summary>An unsigned 32 bit integer.</summary>
    UInt32 = 15,

    /// <summary>An unsigned 64 bit integer.</summary>
    UInt64 = 16,
}
