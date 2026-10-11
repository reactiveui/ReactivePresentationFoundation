// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Nrbf;

/// <summary>The kinds of records of the .NET remoting binary format.</summary>
internal enum NrbfRecordType
{
    /// <summary>The header of the stream.</summary>
    SerializedStreamHeader = 0,

    /// <summary>A class of the core library, with the types of its members.</summary>
    SystemClassWithMembersAndTypes = 4,

    /// <summary>A class of a library, with the types of its members.</summary>
    ClassWithMembersAndTypes = 5,

    /// <summary>A string.</summary>
    BinaryObjectString = 6,

    /// <summary>A primitive value with its type.</summary>
    MemberPrimitiveTyped = 8,

    /// <summary>A reference to another object.</summary>
    MemberReference = 9,

    /// <summary>A null.</summary>
    ObjectNull = 10,

    /// <summary>The end of the stream.</summary>
    MessageEnd = 11,

    /// <summary>The name of a library.</summary>
    BinaryLibrary = 12,

    /// <summary>An array of primitives.</summary>
    ArraySinglePrimitive = 15,

    /// <summary>An array of objects.</summary>
    ArraySingleObject = 16,

    /// <summary>An array of strings.</summary>
    ArraySingleString = 17,
}
