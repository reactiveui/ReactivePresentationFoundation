// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/SerializationHelper.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the type codes that tell how the value of an extended property is stored, which are the variant type codes of COM.</summary>
internal enum IsfType
{
    /// <summary>A 16-bit integer.</summary>
    Int16 = 2,

    /// <summary>A 32-bit integer.</summary>
    Int32 = 3,

    /// <summary>A single precision number.</summary>
    Single = 4,

    /// <summary>A double precision number.</summary>
    Double = 5,

    /// <summary>A date, stored as an OLE automation date.</summary>
    DateTime = 7,

    /// <summary>A string, stored as UTF-16 text.</summary>
    String = 8,

    /// <summary>A boolean value, stored as two bytes.</summary>
    Boolean = 11,

    /// <summary>The type is not supported.</summary>
    Unknown = 13,

    /// <summary>A decimal number.</summary>
    Decimal = 14,

    /// <summary>A character.</summary>
    Char = 16,

    /// <summary>A byte.</summary>
    Byte = 17,

    /// <summary>An unsigned 16-bit integer.</summary>
    UInt16 = 18,

    /// <summary>An unsigned 32-bit integer.</summary>
    UInt32 = 19,

    /// <summary>A 64-bit integer.</summary>
    Int64 = 20,

    /// <summary>An unsigned 64-bit integer.</summary>
    UInt64 = 21,

    /// <summary>An array of 16-bit integers.</summary>
    Int16Array = 8194,

    /// <summary>An array of 32-bit integers.</summary>
    Int32Array = 8195,

    /// <summary>An array of single precision numbers.</summary>
    SingleArray = 8196,

    /// <summary>An array of double precision numbers.</summary>
    DoubleArray = 8197,

    /// <summary>An array of dates.</summary>
    DateTimeArray = 8199,

    /// <summary>An array of boolean values.</summary>
    BooleanArray = 8203,

    /// <summary>An array of decimal numbers.</summary>
    DecimalArray = 8206,

    /// <summary>An array of characters.</summary>
    CharArray = 8208,

    /// <summary>An array of bytes.</summary>
    ByteArray = 8209,

    /// <summary>An array of unsigned 16-bit integers.</summary>
    UInt16Array = 8210,

    /// <summary>An array of unsigned 32-bit integers.</summary>
    UInt32Array = 8211,

    /// <summary>An array of 64-bit integers.</summary>
    Int64Array = 8212,

    /// <summary>An array of unsigned 64-bit integers.</summary>
    UInt64Array = 8213,
}
