// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>The allocation result of one serialization, from which the committed stream chains are rebuilt.</summary>
/// <param name="Fat">The FAT of the new container.</param>
/// <param name="MiniFat">The mini FAT of the new container.</param>
/// <param name="MiniStreamStart">The first sector of the mini stream container, or the end-of-chain marker when there is none.</param>
/// <param name="MiniStreamLength">The length of the mini stream container in bytes.</param>
/// <param name="Streams">Every stream element of the container, whose start sector is set by the serialization.</param>
internal sealed record CompoundFileLayout(
    int[] Fat,
    int[] MiniFat,
    int MiniStreamStart,
    long MiniStreamLength,
    List<CompoundFileNode> Streams);
