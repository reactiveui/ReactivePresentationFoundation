// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Describes one borrowed DMA-BUF plane.</summary>
/// <param name="Descriptor">The open file descriptor.</param>
/// <param name="Format">The DRM FourCC code.</param>
/// <param name="Modifier">The DRM layout modifier.</param>
/// <param name="Offset">The offset of the plane in bytes.</param>
/// <param name="Stride">The row stride in bytes.</param>
internal readonly record struct DmaBufferPlane(int Descriptor, uint Format, ulong Modifier, uint Offset, uint Stride);
