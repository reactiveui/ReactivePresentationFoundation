// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>One parsed 128-byte directory entry of a compound file container.</summary>
/// <param name="Name">The element name, or <see langword="null"/> for an unused slot.</param>
/// <param name="Type">The object type.</param>
/// <param name="Color">The red-black color of the entry.</param>
/// <param name="Left">The left sibling identifier.</param>
/// <param name="Right">The right sibling identifier.</param>
/// <param name="Child">The root of the child sibling tree.</param>
/// <param name="ClassId">The class identifier.</param>
/// <param name="StateBits">The state bits.</param>
/// <param name="CreationTime">The creation time as a FILETIME value.</param>
/// <param name="ModificationTime">The modification time as a FILETIME value.</param>
/// <param name="Start">The first sector of the element.</param>
/// <param name="Size">The size of the element in bytes.</param>
internal readonly record struct CompoundFileRawDirectoryEntry(
    string? Name,
    byte Type,
    byte Color,
    int Left,
    int Right,
    int Child,
    Guid ClassId,
    uint StateBits,
    long CreationTime,
    long ModificationTime,
    int Start,
    long Size);
