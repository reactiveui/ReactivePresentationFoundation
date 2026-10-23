// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Gpu;

/// <summary>Names the graphics API behind a <see cref="GpuContext"/>.</summary>
public enum GpuApi
{
    /// <summary>The Vulkan API.</summary>
    Vulkan,

    /// <summary>The Direct3D 12 API.</summary>
    Direct3D12,

    /// <summary>The Metal API.</summary>
    Metal,
}
