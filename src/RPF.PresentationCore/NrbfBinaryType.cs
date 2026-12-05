// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Nrbf;

/// <summary>The kinds of types of a member of a class in the .NET remoting binary format.</summary>
internal enum NrbfBinaryType
{
    /// <summary>A primitive.</summary>
    Primitive = 0,

    /// <summary>A string.</summary>
    String = 1,

    /// <summary>Any object.</summary>
    Object = 2,

    /// <summary>A class of the core library.</summary>
    SystemClass = 3,

    /// <summary>A class of a library.</summary>
    Class = 4,

    /// <summary>An array of objects.</summary>
    ObjectArray = 5,

    /// <summary>An array of strings.</summary>
    StringArray = 6,

    /// <summary>An array of primitives.</summary>
    PrimitiveArray = 7,
}
