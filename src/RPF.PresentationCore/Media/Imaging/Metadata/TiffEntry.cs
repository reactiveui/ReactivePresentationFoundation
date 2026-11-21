// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>One directory entry before it is written.</summary>
/// <param name="Tag">The tag.</param>
/// <param name="Type">The field type.</param>
/// <param name="Count">The element count.</param>
/// <param name="Value">The inline value bytes or the offset of the value, read as little-endian.</param>
internal readonly record struct TiffEntry(ushort Tag, ushort Type, uint Count, uint Value);
