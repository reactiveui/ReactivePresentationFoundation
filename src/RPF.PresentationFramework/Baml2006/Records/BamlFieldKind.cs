// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Baml;

/// <summary>Identifies the wire form of one field of a BAML record.</summary>
internal enum BamlFieldKind
{
    /// <summary>A 16-bit integer.</summary>
    Short,

    /// <summary>A 32-bit integer.</summary>
    Int,

    /// <summary>A single byte.</summary>
    Byte,

    /// <summary>A single byte that is zero or one.</summary>
    Bool,

    /// <summary>A string with a 7-bit encoded length prefix.</summary>
    String,

    /// <summary>A 16-bit count followed by that many 16-bit integers.</summary>
    ShortList,
}
